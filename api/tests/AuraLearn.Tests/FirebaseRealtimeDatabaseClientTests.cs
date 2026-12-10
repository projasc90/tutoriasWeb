using System.Net;
using System.Security.Cryptography;
using System.Text;
using AuraLearn.Application.Interfaces;
using AuraLearn.Infrastructure.Configuration;
using AuraLearn.Infrastructure.Integrations;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Cliente de Firebase Realtime Database. Se prueba sin red y sin credenciales
/// reales:
/// <list type="bullet">
///   <item>La resolución de configuración (apagada / parcial / inválida).</item>
///   <item>Que sin configuración no se hace ninguna petición (no-op silencioso).</item>
///   <item>Que con configuración se firma el JWT y se hace `PUT` al path correcto.</item>
///   <item>Que un fallo del canje OAuth devuelve false en vez de lanzar.</item>
/// </list>
/// </summary>
public class FirebaseRealtimeDatabaseClientTests
{
    /// <summary>Handler falso: registra las peticiones y responde con una cola.</summary>
    private sealed class RecordingHandler(params HttpStatusCode[] statuses) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];
        public List<string> Bodies { get; } = [];
        private int _index;

        /// <summary>
        /// Cuerpo de respuesta por path (contiene). Sin él las respuestas van vacías,
        /// que es lo correcto para `PUT`/`DELETE` pero no para un `GET` que se
        /// deserializa.
        /// </summary>
        public Dictionary<string, string> JsonByPath { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request);
            Bodies.Add(request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(ct));

            var status = _index < statuses.Length ? statuses[_index] : HttpStatusCode.OK;
            _index++;

            // El canje OAuth espera un JSON con access_token.
            if (request.RequestUri!.AbsoluteUri.Contains("oauth2.googleapis.com", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(status)
                {
                    Content = new StringContent(
                        """{"access_token":"token-de-prueba","expires_in":3600}""",
                        Encoding.UTF8, "application/json"),
                };
            }

            var match = JsonByPath.FirstOrDefault(entry =>
                request.RequestUri.AbsoluteUri.Contains(entry.Key, StringComparison.Ordinal));

            return match.Value is null
                ? new HttpResponseMessage(status)
                : new HttpResponseMessage(status)
                {
                    Content = new StringContent(match.Value, Encoding.UTF8, "application/json"),
                };
        }
    }

    /// <summary>Genera un par RSA real: la firma del JWT tiene que ser válida de verdad.</summary>
    private static (string Pem, RSA Rsa) CreateKeyPair()
    {
        var rsa = RSA.Create(2048);
        return (rsa.ExportPkcs8PrivateKeyPem(), rsa);
    }

    private static string ServiceAccountJson(string privateKeyPem) => $$"""
        {
          "type": "service_account",
          "project_id": "tuthoras",
          "client_email": "pizarra@tuthoras.iam.gserviceaccount.com",
          "private_key": {{System.Text.Json.JsonSerializer.Serialize(privateKeyPem)}},
          "token_uri": "https://oauth2.googleapis.com/token"
        }
        """;

    // ── Resolución de configuración ───────────────────────────────────

    [Fact]
    public void Sin_service_account_la_integracion_queda_apagada()
    {
        var settings = FirebaseRealtimeDatabaseSettings.Resolve(_ => null);

        Assert.Null(settings);
    }

    [Fact]
    public void Service_account_valida_deriva_la_url_por_defecto()
    {
        var (pem, rsa) = CreateKeyPair();
        using (rsa)
        {
            var settings = FirebaseRealtimeDatabaseSettings.Resolve(
                name => name == FirebaseRealtimeDatabaseSettings.ServiceAccountVariable
                    ? ServiceAccountJson(pem)
                    : null);

            Assert.NotNull(settings);
            Assert.Equal("tuthoras", settings!.ProjectId);
            Assert.Equal("https://tuthoras-default-rtdb.firebaseio.com", settings.DatabaseUrl);
            Assert.Equal("pizarra@tuthoras.iam.gserviceaccount.com", settings.ClientEmail);
        }
    }

    [Fact]
    public void DatabaseUrl_explicita_gana_y_pierde_la_barra_final()
    {
        var (pem, rsa) = CreateKeyPair();
        using (rsa)
        {
            var settings = FirebaseRealtimeDatabaseSettings.Resolve(name => name switch
            {
                FirebaseRealtimeDatabaseSettings.ServiceAccountVariable => ServiceAccountJson(pem),
                FirebaseRealtimeDatabaseSettings.DatabaseUrlVariable => "https://otra.firebaseio.com/",
                _ => null,
            });

            Assert.Equal("https://otra.firebaseio.com", settings!.DatabaseUrl);
        }
    }

    [Fact]
    public void Json_invalido_lanza()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            FirebaseRealtimeDatabaseSettings.Resolve(name =>
                name == FirebaseRealtimeDatabaseSettings.ServiceAccountVariable ? "{no es json" : null));

        Assert.Contains("no es un JSON válido", ex.Message);
    }

    [Fact]
    public void Service_account_sin_clave_privada_lanza()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            FirebaseRealtimeDatabaseSettings.Resolve(name =>
                name == FirebaseRealtimeDatabaseSettings.ServiceAccountVariable
                    ? """{"project_id":"tuthoras","client_email":"a@b.c","private_key":"nope"}"""
                    : null));

        Assert.Contains("BEGIN PRIVATE KEY", ex.Message);
    }

    [Fact]
    public void DatabaseUrl_no_https_lanza()
    {
        var (pem, rsa) = CreateKeyPair();
        using (rsa)
        {
            var ex = Assert.Throws<InvalidOperationException>(() =>
                FirebaseRealtimeDatabaseSettings.Resolve(name => name switch
                {
                    FirebaseRealtimeDatabaseSettings.ServiceAccountVariable => ServiceAccountJson(pem),
                    FirebaseRealtimeDatabaseSettings.DatabaseUrlVariable => "http://insegura.firebaseio.com",
                    _ => null,
                }));

            Assert.Contains("https", ex.Message);
        }
    }

    /// <summary>
    /// Regresión del 503 en producción (2026-12-09): al pegar el JSON en una variable
    /// de entorno es fácil que los saltos de línea queden **doblemente escapados**
    /// (`\\n` literales). `RSA.ImportFromPem` lo rechaza y el síntoma es
    /// `WHITEBOARD_STORE_UNAVAILABLE` sin pistas. El resolver debe repararlo.
    /// </summary>
    [Fact]
    public void Clave_con_saltos_doblemente_escapados_se_normaliza_y_firma()
    {
        var (pem, rsa) = CreateKeyPair();
        using (rsa)
        {
            // Así llega el valor cuando se pegó el JSON ya escapado una segunda vez:
            // saltos de línea literales (barra invertida + n) dentro del PEM.
            var overEscaped = pem.Replace("\r\n", "\\n").Replace("\n", "\\n");

            var json = $$"""
                {
                  "type": "service_account",
                  "project_id": "tuthoras",
                  "client_email": "pizarra@tuthoras.iam.gserviceaccount.com",
                  "private_key": {{System.Text.Json.JsonSerializer.Serialize(overEscaped)}},
                  "token_uri": "https://oauth2.googleapis.com/token"
                }
                """;

            var settings = FirebaseRealtimeDatabaseSettings.Resolve(
                name => name == FirebaseRealtimeDatabaseSettings.ServiceAccountVariable ? json : null);

            // La clave resuelta debe tener saltos reales, no literales.
            Assert.NotNull(settings);
            Assert.DoesNotContain("\\n", settings!.PrivateKeyPem, StringComparison.Ordinal);
            Assert.Contains("-----BEGIN PRIVATE KEY-----\n", settings.PrivateKeyPem, StringComparison.Ordinal);
        }
    }

    // ── Comportamiento del cliente ────────────────────────────────────

    [Fact]
    public async Task Sin_configuracion_no_hace_ninguna_peticion()
    {
        var handler = new RecordingHandler();
        using var client = new FirebaseRealtimeDatabaseClient(null, new HttpClient(handler));

        var saved = await client.SaveGrantAsync(
            new WhiteboardRoomGrant("room", Guid.NewGuid(), ["uid"], "tutor", DateTime.UtcNow.AddHours(1), "open"),
            CancellationToken.None);

        Assert.False(saved);
        Assert.False(client.IsConfigured);
        Assert.Null(client.DatabaseUrl);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Con_configuracion_firma_el_jwt_y_escribe_el_grant()
    {
        var (pem, rsa) = CreateKeyPair();
        using (rsa)
        {
            var settings = FirebaseRealtimeDatabaseSettings.Resolve(
                name => name == FirebaseRealtimeDatabaseSettings.ServiceAccountVariable
                    ? ServiceAccountJson(pem)
                    : null)!;

            var handler = new RecordingHandler(HttpStatusCode.OK, HttpStatusCode.OK);
            using var client = new FirebaseRealtimeDatabaseClient(settings, new HttpClient(handler));

            var reservationId = Guid.NewGuid();
            var saved = await client.SaveGrantAsync(
                new WhiteboardRoomGrant(
                    "abc123", reservationId, ["uid-alumno", "uid-tutor"], "uid-tutor",
                    DateTime.UtcNow.AddHours(1), WhiteboardRoomGrant.OpenStatus),
                CancellationToken.None);

            Assert.True(saved);
            Assert.Equal(2, handler.Requests.Count);

            // 1) canje del JWT de service account
            Assert.Contains("oauth2.googleapis.com", handler.Requests[0].RequestUri!.AbsoluteUri);
            Assert.Contains("grant_type=urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Ajwt-bearer", handler.Bodies[0]);
            Assert.Contains("assertion=", handler.Bodies[0]);

            // 2) PUT al path que leen las rules
            var put = handler.Requests[1];
            Assert.Equal(HttpMethod.Put, put.Method);
            Assert.Equal("https://tuthoras-default-rtdb.firebaseio.com/whiteboard_rooms/abc123.json", put.RequestUri!.AbsoluteUri);
            Assert.Equal("Bearer", put.Headers.Authorization!.Scheme);
            Assert.Equal("token-de-prueba", put.Headers.Authorization.Parameter);

            Assert.Contains("uid-alumno", handler.Bodies[1]);
            Assert.Contains(reservationId.ToString(), handler.Bodies[1]);
            Assert.Contains("\"status\":\"open\"", handler.Bodies[1]);
            // El TTL viaja en milisegundos: es lo que comparan las *rules*.
            Assert.Contains("\"expiresAt\":", handler.Bodies[1]);
            // `participants` es un mapa uid→true para que las reglas comprueben
            // membresía con una sola expresión.
            Assert.Contains("\"uid-alumno\":true", handler.Bodies[1]);
        }
    }

    [Fact]
    public async Task Marcar_cerrada_escribe_solo_el_status()
    {
        var (pem, rsa) = CreateKeyPair();
        using (rsa)
        {
            var settings = FirebaseRealtimeDatabaseSettings.Resolve(
                name => name == FirebaseRealtimeDatabaseSettings.ServiceAccountVariable
                    ? ServiceAccountJson(pem)
                    : null)!;

            var handler = new RecordingHandler(HttpStatusCode.OK, HttpStatusCode.OK);
            using var client = new FirebaseRealtimeDatabaseClient(settings, new HttpClient(handler));

            await client.MarkClosedAsync("abc123", CancellationToken.None);

            var put = handler.Requests[1];
            Assert.Equal(
                "https://tuthoras-default-rtdb.firebaseio.com/whiteboard_rooms/abc123/status.json",
                put.RequestUri!.AbsoluteUri);
            Assert.Equal("\"closed\"", handler.Bodies[1]);
        }
    }

    [Fact]
    public async Task Si_el_canje_oauth_falla_devuelve_false_sin_lanzar()
    {
        var (pem, rsa) = CreateKeyPair();
        using (rsa)
        {
            var settings = FirebaseRealtimeDatabaseSettings.Resolve(
                name => name == FirebaseRealtimeDatabaseSettings.ServiceAccountVariable
                    ? ServiceAccountJson(pem)
                    : null)!;

            var handler = new RecordingHandler(HttpStatusCode.Unauthorized);
            using var client = new FirebaseRealtimeDatabaseClient(settings, new HttpClient(handler));

            var saved = await client.SaveGrantAsync(
                new WhiteboardRoomGrant("abc", Guid.NewGuid(), ["uid"], "t", DateTime.UtcNow.AddHours(1), "open"),
                CancellationToken.None);

            Assert.False(saved);
            Assert.Single(handler.Requests);
        }
    }

    [Fact]
    public async Task El_access_token_se_cachea_entre_llamadas()
    {
        var (pem, rsa) = CreateKeyPair();
        using (rsa)
        {
            var settings = FirebaseRealtimeDatabaseSettings.Resolve(
                name => name == FirebaseRealtimeDatabaseSettings.ServiceAccountVariable
                    ? ServiceAccountJson(pem)
                    : null)!;

            var handler = new RecordingHandler(HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK);
            using var client = new FirebaseRealtimeDatabaseClient(settings, new HttpClient(handler));

            await client.SaveGrantAsync(
                new WhiteboardRoomGrant("a", Guid.NewGuid(), ["u"], "t", DateTime.UtcNow.AddHours(1), "open"),
                CancellationToken.None);
            await client.SaveGrantAsync(
                new WhiteboardRoomGrant("b", Guid.NewGuid(), ["u"], "t", DateTime.UtcNow.AddHours(1), "open"),
                CancellationToken.None);

            // 3 peticiones, no 4: el segundo grant reutiliza el token.
            Assert.Equal(3, handler.Requests.Count);
            Assert.Single(handler.Requests, r =>
                r.RequestUri!.AbsoluteUri.Contains("oauth2", StringComparison.Ordinal));
        }
    }

    // ── Purga de salas vencidas ───────────────────────────────────────

    /// <summary>Crea un cliente con un handler cuyas respuestas ya están preparadas.</summary>
    private static FirebaseRealtimeDatabaseClient CreateClient(RecordingHandler handler, out RSA rsa)
    {
        var (pem, key) = CreateKeyPair();
        rsa = key;

        var settings = FirebaseRealtimeDatabaseSettings.Resolve(
            name => name == FirebaseRealtimeDatabaseSettings.ServiceAccountVariable
                ? ServiceAccountJson(pem)
                : null)!;

        return new FirebaseRealtimeDatabaseClient(settings, new HttpClient(handler));
    }

    [Fact]
    public async Task Purga_borra_solo_las_salas_vencidas()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var handler = new RecordingHandler();
        handler.JsonByPath["whiteboard_rooms.json"] = $$"""
            {
              "vencida":   { "reservationId": "{{Guid.NewGuid()}}", "expiresAt": {{now - 60_000}}, "status": "closed" },
              "vigente":   { "reservationId": "{{Guid.NewGuid()}}", "expiresAt": {{now + 3_600_000}}, "status": "open" },
              "sin-fecha": { "reservationId": "{{Guid.NewGuid()}}", "status": "open" },
              "incompleta": { "expiresAt": {{now - 60_000}} }
            }
            """;

        using var client = CreateClient(handler, out var rsa);
        using (rsa)
        {
            var purged = await client.PurgeExpiredAsync(CancellationToken.None);

            Assert.Equal(1, purged);

            var deletes = handler.Requests.Where(r => r.Method == HttpMethod.Delete).ToList();
            // Una sala vencida = 2 borrados (grant + contenido), en ese orden.
            Assert.Equal(2, deletes.Count);
            Assert.EndsWith("/whiteboard_rooms/vencida.json", deletes[0].RequestUri!.AbsoluteUri, StringComparison.Ordinal);
            Assert.EndsWith("/whiteboard/vencida.json", deletes[1].RequestUri!.AbsoluteUri, StringComparison.Ordinal);

            // La sala sin `expiresAt` y el grant a medio escribir se conservan: ante la
            // duda, basura antes que borrar algo vivo.
            Assert.DoesNotContain(handler.Requests, r =>
                r.Method == HttpMethod.Delete && r.RequestUri!.AbsoluteUri.Contains("sin-fecha", StringComparison.Ordinal));
            Assert.DoesNotContain(handler.Requests, r =>
                r.Method == HttpMethod.Delete && r.RequestUri!.AbsoluteUri.Contains("incompleta", StringComparison.Ordinal));
            Assert.DoesNotContain(handler.Requests, r =>
                r.Method == HttpMethod.Delete && r.RequestUri!.AbsoluteUri.Contains("vigente", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task Purga_sin_salas_no_borra_nada()
    {
        var handler = new RecordingHandler();
        handler.JsonByPath["whiteboard_rooms.json"] = "null";

        using var client = CreateClient(handler, out var rsa);
        using (rsa)
        {
            Assert.Equal(0, await client.PurgeExpiredAsync(CancellationToken.None));
            Assert.DoesNotContain(handler.Requests, r => r.Method == HttpMethod.Delete);
        }
    }

    [Fact]
    public async Task Purga_sin_configuracion_es_no_op()
    {
        var handler = new RecordingHandler();
        using var client = new FirebaseRealtimeDatabaseClient(null, new HttpClient(handler));

        Assert.Equal(0, await client.PurgeExpiredAsync(CancellationToken.None));
        Assert.Empty(handler.Requests);
    }
}
