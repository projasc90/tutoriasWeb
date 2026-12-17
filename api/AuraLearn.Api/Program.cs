using AuraLearn.Api.Errors;
using AuraLearn.Api.HealthChecks;
using AuraLearn.Api.Middleware;
using AuraLearn.Api.Security;
using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using AuraLearn.Infrastructure.Configuration;
using AuraLearn.Infrastructure.Integrations;
using AuraLearn.Infrastructure.Persistence;
using AuraLearn.Infrastructure.Security;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Modo one-shot de migraciones (lo activa el job `migrate` del CI y el
// entrypoint con APPLY_MIGRATIONS=true). Se calcula antes de la conexión
// porque cambia qué variable se prefiere: las migraciones van por la URL
// directa (sin PgBouncer), el runtime por la pooled.
var isMigrationMode = builder.Configuration["ApplyMigrations"] == "true";

// El proceso de migraciones solo abre la BD y termina: no sirve tráfico ni
// archivos, así que las validaciones de configuración de runtime (Blob, SINPE,
// CORS) se omiten para no exigir secretos que ese job no necesita.
var requiresRuntimeConfig =
    !builder.Environment.IsDevelopment() && !isMigrationMode;

// ── Logging estructurado ───────────────────────────────────────────
// El log de consola por defecto es texto plano sin propiedades: correlacionar
// una petición con su error exigía buscar a mano. En producción se emite JSON
// con scopes (una propiedad por campo) y en Development se mantiene el formato
// legible con el scope visible en cada línea.
builder.Logging.ClearProviders();
if (builder.Environment.IsDevelopment())
{
    builder.Logging.AddSimpleConsole(options =>
    {
        options.IncludeScopes = true;
        options.SingleLine = false;
    });
}
else
{
    builder.Logging.AddJsonConsole(options =>
    {
        options.IncludeScopes = true;
        options.UseUtcTimestamp = true;
        options.JsonWriterOptions = new JsonWriterOptions { Indented = false };
    });
}

// ── Persistence (EF Core + PostgreSQL) ─────────────────────────────
// La cadena sale de la primera fuente disponible: ConnectionStrings__Default
// (override de dev/compose/CI) o las variables que inyecta la integración
// Neon ↔ Vercel (DATABASE_URL, POSTGRES_URL, PG*). Ver DatabaseConnectionString.
var database = DatabaseConnectionString.Resolve(
    builder.Configuration.GetConnectionString("Default"),
    preferUnpooled: isMigrationMode,
    read: name => builder.Configuration[name]);

// Solo el origen (nombre de la variable) y host/base: nunca usuario ni contraseña.
// El host/base es lo que evita diagnosticar a ciegas "¿contra qué base hablo?"
// cuando /health responde Healthy pero las consultas fallan con 42P01.
var databaseBuilder = new NpgsqlConnectionStringBuilder(database.Value);
Console.WriteLine(
    $"[auralearn] Conexión a PostgreSQL desde {database.Source} " +
    $"({databaseBuilder.Host}/{databaseBuilder.Database})");

// Las migraciones hacen DDL: a través de PgBouncer (host con "-pooler") el lock
// de __EFMigrationsHistory puede fallar o quedarse colgado. El resolver prefiere
// la URL directa, pero ConnectionStrings__Default (lo que inyecta el job de CI)
// tiene prioridad y no se puede corregir por debajo: se avisa en su lugar.
if (isMigrationMode
    && databaseBuilder.Host?.Contains("-pooler.", StringComparison.OrdinalIgnoreCase) == true)
{
    Console.WriteLine(
        "[auralearn] AVISO: modo migraciones contra el pooler de PgBouncer. " +
        "Usa la URL directa (DATABASE_URL_UNPOOLED, sin '-pooler' en el host).");
}

// Resiliencia obligatoria con Neon: la BD se auto-suspende y la primera consulta
// tras el cold start puede fallar de forma transitoria. Sin reintentos, ese
// fallo llega al usuario como 500. El timeout explícito acota las esperas en
// lugar de heredar el default de 30 s indefinidos por comando.
builder.Services.AddDbContext<AuraLearnDbContext>(options =>
    options.UseNpgsql(
        database.Value,
        npgsql => npgsql
            .EnableRetryOnFailure(maxRetryCount: 3)
            .CommandTimeout(30)));

// ── Application (servicios + validadores) ──────────────────────────
builder.Services.AddScoped<ITutorRepository, TutorRepository>();
builder.Services.AddScoped<ISlotRepository, SlotRepository>();
builder.Services.AddScoped<IReservationRepository, ReservationRepository>();
builder.Services.AddScoped<IWalletRepository, WalletRepository>();
builder.Services.AddScoped<ITutorPayoutRepository, TutorPayoutRepository>();
builder.Services.AddScoped<ITutorAvailabilityRepository, TutorAvailabilityRepository>();
builder.Services.AddScoped<ITutorAvailabilityExceptionRepository, TutorAvailabilityExceptionRepository>();
builder.Services.AddScoped<ITutorDocumentRepository, TutorDocumentRepository>();
builder.Services.AddScoped<IBookingRulesRepository, BookingRulesRepository>();
builder.Services.AddScoped<IPlatformRevenueRepository, PlatformRevenueRepository>();
builder.Services.AddScoped<ISinpeAccountRepository, SinpeAccountRepository>();
builder.Services.AddScoped<ILandingContentRepository, LandingContentRepository>();
builder.Services.AddScoped<ICatalogsRepository, CatalogsRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();

// ── Storage de archivos (documentos + fotos) — ADR-009 ─────────────
// En Vercel Functions el filesystem es efímero, así que producción usa
// Vercel Blob (store privado). Local/dev sigue en disco fuera del repo
// (Storage:DocumentsRoot).
var allowLocalStorage = !requiresRuntimeConfig;
builder.Services.AddSingleton<IFileStorage>(_ =>
    CreateFileStorage(builder.Configuration, allowLocalStorage));

// La factory de DI es perezosa: sin esto, una credencial de Blob inválida no
// aparecería hasta la primera subida (403 opacos en producción). Se valida el
// par BLOB_READ_WRITE_TOKEN + BLOB_STORE_ID aquí para fallar en el arranque.
if (UsesBlobStorage(builder.Configuration))
{
    var blobCredentials = VercelBlobConfiguration.Resolve(name => builder.Configuration[name]);
    Console.WriteLine($"[auralearn] Archivos en Vercel Blob (store {blobCredentials.StoreId})");
}
else if (requiresRuntimeConfig)
{
    // Antes esto degradaba en silencio a LocalFileStorage: la API arrancaba,
    // aceptaba comprobantes y documentos, y los escribía en el filesystem
    // efímero del contenedor. Al reciclar la instancia desaparecían y nadie
    // sabía por qué. Un despliegue sin Blob es un error de configuración, no un
    // modo de operación válido (ADR-009).
    throw new InvalidOperationException(
        "Faltan las credenciales de Vercel Blob en un entorno distinto de Development " +
        "(BLOB_READ_WRITE_TOKEN y BLOB_STORE_ID). Sin ellas los documentos, fotos y " +
        "comprobantes se escriben en disco efímero y se pierden al reciclar la instancia. " +
        "Conecta el Blob store al proyecto de Vercel o define Storage__Provider=Local " +
        "solo si hay un volumen persistente.");
}

// SlotGenerationService es estático; el resto de servicios van scoped
builder.Services.AddScoped<SinpeComprobanteValidator>();
builder.Services.AddScoped<ReservationService>();
builder.Services.AddScoped<SlotAvailabilityService>();
builder.Services.AddScoped<AvailabilityService>();
builder.Services.AddScoped<BookingRulesService>();
builder.Services.AddScoped<PlatformRevenueService>();
builder.Services.AddScoped<SinpeAccountService>();
builder.Services.AddScoped<LandingContentService>();
builder.Services.AddScoped<CatalogsService>();
builder.Services.AddScoped<LandingImageService>();

builder.Services.AddScoped<TutorService>();
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<TutorProfileService>();
builder.Services.AddScoped<TutorDocumentService>();
builder.Services.AddScoped<TutorPhotoService>();
builder.Services.AddScoped<AdminUserService>();
builder.Services.AddScoped<AdminUserSearchCriteriaValidator>();
builder.Services.AddScoped<AdminTutorService>();
builder.Services.AddScoped<TutorPayoutService>();
builder.Services.AddScoped<IAccountStatusInvalidator, MemoryAccountStatusInvalidator>();
builder.Services.AddValidatorsFromAssemblyContaining<TutorSearchCriteriaValidator>();

// ── Configuración SINPE (número receptor, sin secretos en prod) ──
// Sin Sinpe__ReceptorPhone fuera de Development el arranque falla: el default
// anterior (88888888) hacía que la API publicara un número de prueba a los
// estudiantes y sus comprobantes nunca cuadraran.
var sinpeSettings = SinpeSettings.Resolve(
    name => builder.Configuration[name],
    isDevelopment: !requiresRuntimeConfig);
Console.WriteLine($"[auralearn] SINPE receptor {sinpeSettings.ReceptorPhone}");
builder.Services.AddSingleton(new SinpeConfig(ReceptorPhone: sinpeSettings.ReceptorPhone));

// ── Auth (JWT bearer; endpoints en AuthController) ──
// Una sola resolución alimenta emisión y validación. Con el patrón anterior
// ("?? AuraLearn.Api") una variable de entorno vacía (Jwt__Issuer="") se colaba:
// ?? solo cubre null y el emisor recibía "", de modo que los tokens salían sin
// iss/aud y el API los rechazaba con `The audience 'empty' is invalid`.
var jwtSettings = JwtSettings.Resolve(name => builder.Configuration[name]);
Console.WriteLine($"[auralearn] JWT issuer {jwtSettings.Issuer}");

// Jwt__Issuer definida pero vacía es una configuración rota silenciosa: gana
// sobre appsettings.json y, sin este aviso, solo se detecta cuando el primer
// login devuelve un token que el propio API rechaza (401 en todas las rutas
// autenticadas). Se normaliza arriba; aquí solo se hace visible el origen.
var rawJwtIssuer = builder.Configuration["Jwt:Issuer"];
if (rawJwtIssuer is not null && string.IsNullOrWhiteSpace(rawJwtIssuer))
{
    Console.WriteLine(
        "[auralearn] AVISO: Jwt__Issuer está definida pero vacía. " +
        $"Se usa '{jwtSettings.Issuer}'. Bórrala o dale un valor real.");
}

// ── Servicios de autenticación ──────────────────────────────────
builder.Services.AddSingleton(jwtSettings);
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<RegisterRequestValidator>();
builder.Services.AddScoped<GoogleLoginRequestValidator>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UpdateMyProfileValidator>();
builder.Services.AddScoped<UserProfileService>();

// Login con Google: el ID token de Firebase se valida contra las llaves públicas
// del proyecto (Firebase__ProjectId). Se resuelve al arrancar para fallar temprano
// si falta la configuración: sin ella /api/auth/google respondería 401 siempre.
var firebaseSettings = FirebaseSettings.Resolve(name => builder.Configuration[name]);
Console.WriteLine($"[auralearn] Google Auth habilitado (Firebase {firebaseSettings.ProjectId})");
builder.Services.AddSingleton(firebaseSettings);
builder.Services.AddSingleton<IExternalIdentityVerifier, FirebaseTokenVerifier>();

// ── Pizarra colaborativa (add-on de Google Meet) — ADR-026/027 ──────
// El API no retransmite trazos: escribe el permiso de la sala en el transporte
// realtime (Firebase RTDB) y persiste el log al cerrar.
//
// A diferencia de SINPE o Blob, aquí NO se aborta el arranque si falta la
// service account: la pizarra es una función nueva y aditiva, y tumbar toda la
// API por no tener su secreto dejaría sin servicio a reservas y pagos. Sin
// credenciales el endpoint responde 503 (WHITEBOARD_STORE_UNAVAILABLE) y el
// resto del producto funciona igual.
var whiteboardSettings = FirebaseRealtimeDatabaseSettings.Resolve(name => builder.Configuration[name]);
Console.WriteLine(whiteboardSettings is null
    ? "[auralearn] Pizarra sin transporte realtime (sin Firebase__ServiceAccountJson)."
    : $"[auralearn] Pizarra realtime en {whiteboardSettings.DatabaseUrl} " +
      $"(proyecto {whiteboardSettings.ProjectId})");

builder.Services.AddSingleton<IWhiteboardRoomStore>(sp =>
    new FirebaseRealtimeDatabaseClient(
        whiteboardSettings,
        // Logger opcional: sin él, un fallo del transporte se ve como
        // WHITEBOARD_STORE_UNAVAILABLE sin causa en el log del contenedor.
        logger: sp.GetService<ILoggerFactory>()?.CreateLogger<FirebaseRealtimeDatabaseClient>()));
builder.Services.AddScoped<IWhiteboardSessionRepository, WhiteboardSessionRepository>();
builder.Services.AddScoped<WhiteboardRoomService>();

// Canal de sesión (ADR-017): Google Calendar/Meet con una cuenta de plataforma.
// Opcional: sin las tres variables la integración queda apagada y el arranque
// sigue; con configuración parcial GoogleCalendarSettings lanza aquí mismo.
var googleCalendarSettings = GoogleCalendarSettings.Resolve(name => builder.Configuration[name]);
if (googleCalendarSettings is null)
{
    Console.WriteLine(
        "[auralearn] Google Meet deshabilitado (sin GoogleCalendar__ClientId/" +
        "__ClientSecret/__RefreshToken). Las reservas se confirman sin enlace.");
    builder.Services.AddSingleton<IMeetingScheduler, DisabledMeetingScheduler>();
}
else
{
    Console.WriteLine(
        $"[auralearn] Google Meet habilitado (calendario {googleCalendarSettings.CalendarId}, " +
        $"zona {googleCalendarSettings.TimeZoneId})");
    builder.Services.AddSingleton<IMeetingScheduler>(_ =>
        new GoogleCalendarMeetingScheduler(googleCalendarSettings));
}

builder.Services.AddScoped<ReservationMeetCoordinator>();
builder.Services.AddScoped<TutorApplicationService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

// Caché en memoria del estado de la cuenta: la validación del JWT consulta la
// BD para revocar sesiones de cuentas desactivadas, pero 30 s de caché evitan
// una consulta por request. Es por proceso: con varias instancias el peor caso
// sigue siendo el TTL, no la vida del token (8 h).
builder.Services.AddMemoryCache();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = jwtSettings.CreateValidationParameters();

        // Revocación de sesiones (ADR-020): un JWT sigue siendo
        // criptográficamente válido tras desactivar la cuenta, así que además de
        // la firma se comprueba que el usuario siga activo. Sin esto, «desactivar»
        // solo impediría el siguiente login y la sesión vigente duraría 8 h.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var rawId = context.Principal?.FindFirstValue("sub")
                         ?? context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!Guid.TryParse(rawId, out var userId))
                {
                    context.Fail("Token sin identificador de usuario.");
                    return;
                }

                var cache = context.HttpContext.RequestServices
                    .GetRequiredService<IMemoryCache>();
                var users = context.HttpContext.RequestServices
                    .GetRequiredService<IUserRepository>();

                var cacheKey = AccountStatusCache.KeyFor(userId);
                if (!cache.TryGetValue<bool>(cacheKey, out var isActive))
                {
                    var user = await users.GetByIdAsync(userId, context.HttpContext.RequestAborted);
                    isActive = user?.IsActive == true;
                    cache.Set(cacheKey, isActive, AccountStatusCache.Ttl);
                }

                if (!isActive)
                    context.Fail("ACCOUNT_DISABLED");
            },
        };
    });
builder.Services.AddAuthorization();

// ── CORS (frontend local + dominios de prod por variable de entorno) ──
// Cors__Origins = orígenes separados por ';'
// (p. ej. https://tuthoras.study;https://www.tuthoras.study;https://tutorias-web.vercel.app).
// En Development el default es el frontend local. Fuera de Development sin
// variable el arranque falla: antes solo se imprimía un AVISO y la API
// arrancaba "sana" mientras el navegador bloqueaba todo, un síntoma confuso de
// diagnosticar. CorsSettings valida y normaliza antes de llegar aquí.
// OJO: en Vercel el preflight (OPTIONS) lo responde el edge con api/vercel.json,
// así que este middleware solo aplica con el contenedor expuesto directamente.
var corsSettings = CorsSettings.Resolve(
    name => builder.Configuration[name],
    builder.Environment.IsDevelopment());
Console.WriteLine(
    corsSettings.IsEmpty
        ? "[auralearn] CORS sin orígenes permitidos (Cors__Origins no configurada)."
        : $"[auralearn] CORS {corsSettings.Origins.Count} origen(es): " +
          string.Join(", ", corsSettings.Origins));
if (corsSettings.IsEmpty && requiresRuntimeConfig)
{
    throw new InvalidOperationException(
        "Cors__Origins vacía fuera de Development. Define la variable con los orígenes " +
        "del frontend separados por ';' (p. ej. " +
        "https://tuthoras.study;https://www.tuthoras.study); sin ella el navegador " +
        "bloquea todas las llamadas al API.");
}
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    if (!corsSettings.IsEmpty)
        policy.WithOrigins([.. corsSettings.Origins]);
    policy.AllowAnyHeader().AllowAnyMethod();
}));

// ── Rate limiting (protege login/registro/Google de fuerza bruta) ──
// Postura por defecto (ADR-024): los endpoints de autenticación son anónimos y
// sin límite se pueden automatizar intentos de contraseña o crear cuentas en
// masa. Partición por IP (necesita UseForwardedHeaders para leer la IP real
// detrás del edge de Vercel). Ventana fija: barata y suficiente aquí.
const string AuthRateLimitPolicy = "auth";
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Respuesta consistente con el contrato de error del resto del API.
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { error = "RATE_LIMITED", message = "Demasiadas peticiones. Intenta de nuevo en un minuto." },
            cancellationToken);
    };

    options.AddPolicy(AuthRateLimitPolicy, httpContext =>
    {
        // Los que ya están autenticados no compiten con los anónimos por el cupo.
        var partitionKey = httpContext.User.Identity?.IsAuthenticated == true
            ? $"user:{httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)}"
            : $"ip:{httpContext.Connection.RemoteIpAddress}";

        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        });
    });
});

// ── API surface ────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(o =>
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// [ApiController] responde 400 con ProblemDetails ANTES de entrar al action, y ese
// formato no es el contrato del repo: `web/lib/api.ts` y la app Flutter leen
// `{ error }`. Además, un 400 de enlace no dice qué campo falló, así que la UI solo
// puede mostrar «no se pudo». Se reemplaza por el mismo contrato con detalle por
// campo: dos formas de fallar, un solo formato de error.
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var details = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .Select(entry => new
            {
                field = entry.Key,
                messages = entry.Value!.Errors.Select(error =>
                    string.IsNullOrWhiteSpace(error.ErrorMessage)
                        ? "valor ausente o con formato inválido"
                        : error.ErrorMessage),
            });

        return new BadRequestObjectResult(new { error = "INVALID_REQUEST", details });
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ── Manejo global de errores ───────────────────────────────────────
// Sin esto, una excepción no controlada devolvía 500 con body vacío y sin
// forma de correlacionarla con el log. El handler mantiene el contrato
// { error, traceId } que ya consumen web/ y la app Flutter.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

// Health checks divididos por intención:
//  /health       → readiness: proceso vivo + PostgreSQL accesible (lo que importa
//                  para decidir si la instancia sirve tráfico).
//  /health/live  → liveness: solo el proceso responde, sin tocar la BD.
// Así un monitor que solo vigila el proceso no despierta Neon en cada ping.
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>(
        "database",
        failureStatus: HealthStatus.Unhealthy,
        tags: ["ready"],
        timeout: TimeSpan.FromSeconds(5));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ── Orden del pipeline (importa) ──────────
// 1. Forwarded headers: detrás del edge de Vercel el esquema y la IP llegan del
//    proxy. Sin esto, rate limiting particiona por la IP del proxy (todos
//    comparten cupo) y cualquier futura comprobación de https falla.
// 2. RequestContext: asigna X-Request-Id antes de que nada pueda fallar.
// 3. Exception handler: captura lo que ocurra en el resto del pipeline.
// 4. CORS → auth → rate limit → endpoints.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
});

app.UseMiddleware<RequestContextMiddleware>();
app.UseExceptionHandler();

// Cabeceras mínimas: el API solo sirve JSON (o archivos con Content-Type
// explícito), nunca HTML, así que basta con evitar el sniffing de tipos y
// no filtrar el referrer.
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next();
});

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();

// /health responde JSON ({ status, checks }) para que un monitor pueda leer el
// estado de cada check sin parsear texto. /health/live no toca la BD.
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = WriteHealthResponse,
});
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    // Predicate vacío = no ejecuta ningún check registrado.
    Predicate = _ => false,
    ResponseWriter = WriteHealthResponse,
});

// ── Migraciones al desplegar (opt-in explícito) ────────────────────
// APPLY_MIGRATIONS=true en el arranque del contenedor aplica las migraciones
// pendientes y termina (modo one-shot para el deploy). En local se usa
// `dotnet ef database update` (ver .ai/PROTOCOLS.md); nunca automático silencioso.
if (isMigrationMode)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AuraLearnDbContext>();
    db.Database.Migrate();
    Console.WriteLine("[auralearn] Migraciones aplicadas.");
    return;
}

// ── Aviso de esquema desactualizado ────────────────────────────────
// /health solo hace SELECT 1: con la BD vacía responde Healthy y las consultas
// fallan con 42P01 "relation ... does not exist". Ese fue el síntoma real al
// apuntar a una base sin esquema, así que el arranque lo dice explícitamente.
// Es warn-only: si la BD no responde se calla y /health sigue informando.
using (var scope = app.Services.CreateScope())
{
    var startupDb = scope.ServiceProvider.GetRequiredService<AuraLearnDbContext>();
    try
    {
        var pendingMigrations = startupDb.Database.GetPendingMigrations().Count();
        Console.WriteLine(pendingMigrations == 0
            ? "[auralearn] Esquema al día."
            : $"[auralearn] AVISO: {pendingMigrations} migraciones pendientes " +
              "(/health responderá Healthy pero las consultas fallarán). Ejecuta el job `migrate`.");
    }
    catch (Exception ex)
    {
        Console.WriteLine(
            $"[auralearn] AVISO: no se pudo comprobar el esquema ({ex.GetType().Name}).");
    }
}

// ── Puerto dinámico (Vercel/Railway/contenedores inyectan PORT) ────
// Fuente de verdad: entrypoint.sh exporta ASPNETCORE_URLS=http://0.0.0.0:$PORT.
// Este bloque es solo fallback para arrancar el binario sin ese script; si se
// ejecutan ambas fuentes Kestrel registra el binding dos veces.
// En local sigue funcionando con launchSettings (5037).
var aspnetUrls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS");
var port = Environment.GetEnvironmentVariable("PORT");
if (string.IsNullOrWhiteSpace(aspnetUrls)
    && !string.IsNullOrWhiteSpace(port)
    && !app.Environment.IsDevelopment())
{
    app.Urls.Add($"http://0.0.0.0:{port}");
}

app.Run();

// ── Selección del storage según configuración ──────────────────────
// Prioridad: Storage:Provider explícito > credenciales de Blob presentes
// (BLOB_READ_WRITE_TOKEN y/o BLOB_STORE_ID, los nombres que inyecta Vercel).
// En producción faltar el token es un error de despliegue, no algo que deba
// degradar silenciosamente a disco (el filesystem no persiste).
static bool UsesBlobStorage(IConfiguration configuration)
{
    var provider = configuration["Storage:Provider"];

    if (provider?.Equals("VercelBlob", StringComparison.OrdinalIgnoreCase) == true)
        return true;

    if (provider is not null)
        return false;

    return !string.IsNullOrWhiteSpace(configuration[VercelBlobConfiguration.TokenVariable])
        || !string.IsNullOrWhiteSpace(configuration["Storage:VercelBlobToken"])
        || !string.IsNullOrWhiteSpace(configuration[VercelBlobConfiguration.StoreIdVariable]);
}

static IFileStorage CreateFileStorage(IConfiguration configuration, bool allowLocalStorage)
{
    if (!UsesBlobStorage(configuration))
    {
        // Solo se llega aquí en Development o en el job de migraciones. Fuera de
        // esos casos el arranque ya abortó por falta de credenciales, así que
        // este fallback no puede ejecutarse con datos reales de producción.
        if (!allowLocalStorage)
        {
            throw new InvalidOperationException(
                "Storage:Provider=Local no está permitido fuera de Development: el " +
                "filesystem del contenedor es efímero y los archivos se perderían.");
        }

        return new LocalFileStorage(
            configuration["Storage:DocumentsRoot"]
            ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".auralearn", "uploads", "documents"));
    }

    var credentials = VercelBlobConfiguration.Resolve(name => configuration[name]);

    return new VercelBlobFileStorage(credentials.Token, credentials.StoreId, credentials.Access);
}

// Escribe el reporte de health como JSON: estado global + un objeto por check con
// su descripción. Recibe el requestId para poder cruzar con el log.
static Task WriteHealthResponse(HttpContext context, HealthReport report)
{
    context.Response.ContentType = "application/json";

    var payload = new
    {
        status = report.Status.ToString(),
        requestId = context.GetRequestId(),
        totalDurationMs = (long)report.TotalDuration.TotalMilliseconds,
        checks = report.Entries.Select(entry => new
        {
            name = entry.Key,
            status = entry.Value.Status.ToString(),
            durationMs = (long)entry.Value.Duration.TotalMilliseconds,
            description = entry.Value.Description,
            error = entry.Value.Exception?.GetType().Name,
        }),
    };

    return context.Response.WriteAsJsonAsync(payload);
}
