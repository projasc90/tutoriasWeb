using AuraLearn.Api.HealthChecks;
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
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using System.Security.Claims;
using System.Text;

using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Modo one-shot de migraciones (lo activa el job `migrate` del CI y el
// entrypoint con APPLY_MIGRATIONS=true). Se calcula antes de la conexión
// porque cambia qué variable se prefiere: las migraciones van por la URL
// directa (sin PgBouncer), el runtime por la pooled.
var isMigrationMode = builder.Configuration["ApplyMigrations"] == "true";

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

builder.Services.AddDbContext<AuraLearnDbContext>(options =>
    options.UseNpgsql(database.Value));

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
builder.Services.AddScoped<ILandingContentRepository, LandingContentRepository>();
builder.Services.AddScoped<ICatalogsRepository, CatalogsRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();

// ── Storage de archivos (documentos + fotos) — ADR-009 ─────────────
// En Vercel Functions el filesystem es efímero, así que producción usa
// Vercel Blob (store privado) o falla explícitamente si falta el token.
// Local/dev sigue en disco fuera del repo (Storage:DocumentsRoot).
builder.Services.AddSingleton<IFileStorage>(_ => CreateFileStorage(builder.Configuration));

// La factory de DI es perezosa: sin esto, una credencial de Blob inválida no
// aparecería hasta la primera subida (403 opacos en producción). Se valida el
// par BLOB_READ_WRITE_TOKEN + BLOB_STORE_ID aquí para fallar en el arranque.
if (UsesBlobStorage(builder.Configuration))
{
    var blobCredentials = VercelBlobConfiguration.Resolve(name => builder.Configuration[name]);
    Console.WriteLine($"[auralearn] Archivos en Vercel Blob (store {blobCredentials.StoreId})");
}

// SlotGenerationService es estático; el resto de servicios van scoped
builder.Services.AddScoped<SinpeComprobanteValidator>();
builder.Services.AddScoped<ReservationService>();
builder.Services.AddScoped<SlotAvailabilityService>();
builder.Services.AddScoped<AvailabilityService>();
builder.Services.AddScoped<BookingRulesService>();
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
builder.Services.AddSingleton(new SinpeConfig(
    ReceptorPhone: builder.Configuration["Sinpe:ReceptorPhone"] ?? "88888888"));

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

// Login con Google: el ID token de Firebase se valida contra las llaves públicas
// del proyecto (Firebase__ProjectId). Se resuelve al arrancar para fallar temprano
// si falta la configuración: sin ella /api/auth/google respondería 401 siempre.
var firebaseSettings = FirebaseSettings.Resolve(name => builder.Configuration[name]);
Console.WriteLine($"[auralearn] Google Auth habilitado (Firebase {firebaseSettings.ProjectId})");
builder.Services.AddSingleton(firebaseSettings);
builder.Services.AddSingleton<IExternalIdentityVerifier, FirebaseTokenVerifier>();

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
// En Development el default es el frontend local; en producción sin variable no
// se permite ningún origen. CorsSettings valida y normaliza antes de llegar aquí.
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
if (corsSettings.IsEmpty && !builder.Environment.IsDevelopment())
{
    Console.WriteLine(
        "[auralearn] AVISO: Cors__Origins vacía fuera de Development. El navegador " +
        "bloqueará las llamadas del frontend hasta definirla (p. ej. " +
        "https://tuthoras.study;https://www.tuthoras.study).");
}
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    if (!corsSettings.IsEmpty)
        policy.WithOrigins([.. corsSettings.Origins]);
    policy.AllowAnyHeader().AllowAnyMethod();
}));

// ── API surface ────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(o =>
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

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

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");
// Predicate vacío = no ejecuta ningún check registrado.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });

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

static IFileStorage CreateFileStorage(IConfiguration configuration)
{
    if (!UsesBlobStorage(configuration))
    {
        return new LocalFileStorage(
            configuration["Storage:DocumentsRoot"]
            ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".auralearn", "uploads", "documents"));
    }

    var credentials = VercelBlobConfiguration.Resolve(name => configuration[name]);

    return new VercelBlobFileStorage(credentials.Token, credentials.StoreId, credentials.Access);
}
