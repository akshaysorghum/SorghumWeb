using SkiaSharp;

namespace Sorghum.Api;

public interface IImageStorage
{
    Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken);
}

public sealed class LocalImageStorage(IWebHostEnvironment environment) : IImageStorage
{
    private const long MaximumBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp"
    };

    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length is <= 0 or > MaximumBytes)
            throw new InvalidDataException("Choose an image smaller than 5 MB.");
        if (!AllowedTypes.Contains(file.ContentType))
            throw new InvalidDataException("Choose a JPG, PNG, or WebP image.");

        await using var input = file.OpenReadStream();
        using var codec = SKCodec.Create(input);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp) ||
            codec.Info.Width <= 0 || codec.Info.Height <= 0 ||
            (long)codec.Info.Width * codec.Info.Height > 40_000_000)
            throw new InvalidDataException("The image is invalid or its dimensions are too large.");

        var scale = Math.Min(1d, 1920d / Math.Max(codec.Info.Width, codec.Info.Height));
        var width = Math.Max(1, (int)Math.Round(codec.Info.Width * scale));
        var height = Math.Max(1, (int)Math.Round(codec.Info.Height * scale));
        using var bitmap = SKBitmap.Decode(codec, new SKImageInfo(width, height));
        if (bitmap is null) throw new InvalidDataException("The image could not be decoded.");
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Webp, 82);
        if (encoded is null) throw new InvalidOperationException("The image encoder could not create a WebP image.");

        var directory = Path.Combine(environment.ContentRootPath, "uploads");
        Directory.CreateDirectory(directory);
        var fileName = $"{Guid.NewGuid():N}.webp";
        await using var output = File.Create(Path.Combine(directory, fileName));
        await encoded.AsStream().CopyToAsync(output, cancellationToken);
        return $"/uploads/{fileName}";
    }
}
