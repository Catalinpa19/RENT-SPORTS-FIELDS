using SkiaSharp;

namespace SportBook.Api.Services;

public static class ImageFilter
{
    public const long MaxBytes = 12 * 1024 * 1024;

    public static byte[]? Clean(Stream input, string extension)
    {
        var expected = extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => SKEncodedImageFormat.Jpeg,
            ".png" => SKEncodedImageFormat.Png,
            _ => (SKEncodedImageFormat?)null
        };
        if (expected is null) return null;
        using var codec = SKCodec.Create(input);
        if (codec == null || codec.EncodedFormat != expected) return null;
        var info = codec.Info;
        if (info.Width is <= 0 or > 8192 || info.Height is <= 0 or > 8192 ||
            (long)info.Width * info.Height > 12_000_000) return null;

        // Only decoded pixels survive. Flatten transparency, discard metadata,
        // extra frames and appended data, then recompress to disrupt low-bit payloads.
        using var pixels = new SKBitmap(info.Width, info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        if (codec.GetPixels(pixels.Info, pixels.GetPixels()) != SKCodecResult.Success) return null;
        using var output = new SKBitmap(info.Width, info.Height, SKColorType.Bgra8888, SKAlphaType.Opaque);
        using var canvas = new SKCanvas(output);
        canvas.Clear(SKColors.White);
        canvas.DrawBitmap(pixels, 0, 0);
        using var encoded = output.Encode(SKEncodedImageFormat.Jpeg, 85);
        return encoded != null && encoded.Size <= MaxBytes ? encoded.ToArray() : null;
    }
}
