using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;

namespace AuraLearn.Application.Services;

/// <summary>
/// Imagen del recuadro del hero de la portada.
///
/// <para>
/// La imagen vive en el storage compartido (Blob en producción, disco en dev)
/// bajo la categoría <c>landing</c> y cuelga del id del Admin que la subió. El
/// documento guarda solo la ruta relativa; el sitio público la pide al endpoint
/// anónimo <c>GET /api/landing/hero-image</c>, que resuelve la ruta vigente —
/// así el Admin puede cambiar la imagen sin tocar la URL que consume el navegador.
/// </para>
///
/// <para>
/// Si el Admin pega una URL externa (<c>https://…</c>), no se guarda nada en el
/// storage: el hero la usa directamente y este servicio no interviene.
/// </para>
/// </summary>
public class LandingImageService(IFileStorage storage, ILandingContentRepository repository)
{
    /// <summary>Tope de la imagen del hero: 5 MB (igual que la foto del tutor).</summary>
    public const long MaxSizeBytes = 5 * 1024 * 1024;

    /// <summary>Carpeta de la categoría dentro del storage.</summary>
    public const string Category = "landing";

    private static readonly Dictionary<string, string[]> AllowedContentTypes = new()
    {
        ["image/jpeg"] = [".jpg", ".jpeg"],
        ["image/png"] = [".png"],
        ["image/webp"] = [".webp"],
    };

    /// <summary>
    /// Guarda la imagen subida por multipart (dev local sin Blob, o fallback si
    /// la subida directa no está disponible). Devuelve la ruta de storage.
    /// </summary>
    public async Task<LandingImageResult> UploadAsync(
        Guid adminUserId, string fileName, string contentType, long sizeBytes,
        Stream content, CancellationToken ct)
    {
        if (!IsValid(fileName, contentType, sizeBytes))
            return LandingImageResult.Invalid();

        var storagePath = await storage.SaveLandingImageAsync(adminUserId, fileName, content, ct);
        return LandingImageResult.Uploaded(storagePath);
    }

    /// <summary>
    /// Confirma una subida directa desde el navegador (ADR-009): el archivo ya
    /// está en el store y aquí solo se valida que exista de verdad, con el
    /// tamaño y tipo reales.
    ///
    /// Sin esta comprobación se persistía una ruta que podía no existir (store
    /// privado, token sin permiso o subida interrumpida) y el recuadro del hero
    /// fallaba al servirla, sin ningún error visible al guardar.
    /// </summary>
    public async Task<LandingImageResult> ConfirmAsync(
        Guid adminUserId, string storagePath, long sizeBytes, string contentType, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(storagePath)) return LandingImageResult.Invalid();
        if (!OwnsPath(adminUserId, storagePath)) return LandingImageResult.Invalid();
        if (sizeBytes <= 0 || sizeBytes > MaxSizeBytes) return LandingImageResult.Invalid();

        var info = await storage.GetInfoAsync(storagePath, ct);
        if (info is null || info.SizeBytes != sizeBytes || !IsImageContentType(info.ContentType))
            return LandingImageResult.Invalid();

        return LandingImageResult.Uploaded(storagePath);
    }

    /// <summary>Ruta relativa que cuelga del Admin que la subió (o URL externa).</summary>
    public static bool OwnsPath(Guid adminUserId, string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath)) return false;
        if (IsExternalUrl(imagePath)) return false;

        return imagePath.StartsWith($"{adminUserId:N}/{Category}/", StringComparison.Ordinal);
    }

    private static bool IsImageContentType(string contentType) =>
        contentType is "image/jpeg" or "image/png" or "image/webp";

    /// <summary>
    /// Imagen vigente del recuadro. Devuelve <c>null</c> cuando el documento no
    /// tiene imagen, cuando apunta a una URL externa (la sirve el origen remoto)
    /// o cuando el archivo ya no está en el storage.
    /// </summary>
    public async Task<LandingImageFile?> GetHeroImageAsync(CancellationToken ct)
    {
        var row = await repository.GetAsync(ct);
        if (row is null) return null;

        var content = LandingContentJson.TryDeserialize(row.Content);
        var imagePath = content?.Hero?.Showcase?.ImagePath;
        if (string.IsNullOrWhiteSpace(imagePath))
            return null;

        // Una URL absoluta no pasa por el storage: el hero la carga directamente.
        if (IsExternalUrl(imagePath))
            return null;

        // Defensa en profundidad: este endpoint es ANÓNIMO, así que solo sirve
        // archivos de la categoría `landing`. Sin este filtro, un documento con
        // la ruta de un comprobante o de un documento de verificación lo haría
        // público (el validador ya lo rechaza, pero el JSON en BD podría venir
        // de una escritura directa).
        if (!IsLandingImagePath(imagePath))
            return null;

        var stream = await storage.OpenAsync(imagePath, ct);
        if (stream is null) return null;

        return new LandingImageFile(ContentTypeFor(imagePath), stream);
    }

    /// <summary>Ruta con el formato <c>{ownerId:N}/landing/{archivo}</c>.</summary>
    private static bool IsLandingImagePath(string imagePath)
    {
        var segments = imagePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length == 3 && segments[1] == Category;
    }

    private static bool IsExternalUrl(string value) =>
        value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("http://", StringComparison.OrdinalIgnoreCase);

    private static bool IsValid(string fileName, string contentType, long sizeBytes)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 255)
            return false;

        if (sizeBytes <= 0 || sizeBytes > MaxSizeBytes)
            return false;

        if (!AllowedContentTypes.TryGetValue(contentType, out var extensions))
            return false;

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extensions.Contains(extension);
    }

    private static string ContentTypeFor(string storagePath) =>
        Path.GetExtension(storagePath).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg",
        };
}

/// <summary>Resultado tipado de la subida de la imagen del hero.</summary>
public record LandingImageResult(bool IsInvalid, string? StoragePath = null)
{
    public static LandingImageResult Uploaded(string storagePath) => new(false, storagePath);

    public static LandingImageResult Invalid() => new(true);
}

/// <summary>Contenido de la imagen vigente del hero, listo para servir.</summary>
public record LandingImageFile(string ContentType, Stream Content);
