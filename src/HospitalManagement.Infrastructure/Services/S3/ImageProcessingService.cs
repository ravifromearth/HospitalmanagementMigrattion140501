using System.Linq;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Processing;

namespace HospitalManagement.Infrastructure.Services.S3;

/// <summary>
/// Result of image processing operation
/// </summary>
public class ProcessedImageResult
{
    public bool Success { get; set; }
    public Stream? ProcessedStream { get; set; }
    public string ContentType { get; set; } = "image/webp";
    public string FileExtension { get; set; } = ".webp";
    public long OriginalSize { get; set; }
    public long ProcessedSize { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Image processing options
/// </summary>
public class ImageProcessingOptions
{
    /// <summary>
    /// Maximum width for resizing (maintains aspect ratio)
    /// </summary>
    public int MaxWidth { get; set; } = 800;

    /// <summary>
    /// Maximum height for resizing (maintains aspect ratio)
    /// </summary>
    public int MaxHeight { get; set; } = 800;

    /// <summary>
    /// WebP quality (1-100). Lower = smaller file, lower quality
    /// </summary>
    public int Quality { get; set; } = 75;

    /// <summary>
    /// Crop to square for profile pictures
    /// </summary>
    public bool CropToSquare { get; set; } = true;

    /// <summary>
    /// Profile picture preset
    /// </summary>
    public static ImageProcessingOptions ProfilePicture => new()
    {
        MaxWidth = 400,
        MaxHeight = 400,
        Quality = 80,
        CropToSquare = true
    };

    /// <summary>
    /// Thumbnail preset
    /// </summary>
    public static ImageProcessingOptions Thumbnail => new()
    {
        MaxWidth = 150,
        MaxHeight = 150,
        Quality = 70,
        CropToSquare = true
    };
}

/// <summary>
/// Interface for image processing operations
/// </summary>
public interface IImageProcessingService
{
    /// <summary>
    /// Processes an image: resize, compress, and convert to WebP
    /// </summary>
    Task<ProcessedImageResult> ProcessImageAsync(Stream inputStream, ImageProcessingOptions? options = null);

    /// <summary>
    /// Validates if the input is a valid image
    /// </summary>
    Task<bool> IsValidImageAsync(Stream inputStream);
}

/// <summary>
/// Service for processing images: resize, compress, convert to WebP
/// Uses ImageSharp library for cross-platform image manipulation
/// </summary>
public class ImageProcessingService : IImageProcessingService
{
    private static readonly string[] SupportedFormats = { "JPEG", "PNG" };

    public ImageProcessingService()
    {
    }

    /// <inheritdoc />
    public async Task<ProcessedImageResult> ProcessImageAsync(Stream inputStream, ImageProcessingOptions? options = null)
    {
        options ??= ImageProcessingOptions.ProfilePicture;
        var result = new ProcessedImageResult();

        try
        {
            // Record original size
            result.OriginalSize = inputStream.Length;
            inputStream.Position = 0;

            // Detect format before loading (stream will be reset)
            var format = Image.DetectFormat(inputStream);
            inputStream.Position = 0;
            if (format == null)
            {
                result.ErrorMessage = "Unknown or unsupported image format. Supported: JPG, PNG";
                return result;
            }

            // Load the image
            using var image = await Image.LoadAsync(inputStream);

            if (!IsSupportedFormat(format))
            {
                result.ErrorMessage = "Unsupported image format. Allowed: JPG, PNG";
                return result;
            }

            // Crop to square if needed (for profile pictures)
            if (options.CropToSquare && image.Width != image.Height)
            {
                var size = Math.Min(image.Width, image.Height);
                var x = (image.Width - size) / 2;
                var y = (image.Height - size) / 2;

                image.Mutate(ctx => ctx.Crop(new Rectangle(x, y, size, size)));
            }

            // Resize if larger than max dimensions
            if (image.Width > options.MaxWidth || image.Height > options.MaxHeight)
            {
                var resizeOptions = new ResizeOptions
                {
                    Size = new Size(options.MaxWidth, options.MaxHeight),
                    Mode = ResizeMode.Max, // Maintain aspect ratio
                    Sampler = KnownResamplers.Lanczos3 // High quality resampling
                };

                image.Mutate(ctx => ctx.Resize(resizeOptions));
            }

            result.Width = image.Width;
            result.Height = image.Height;

            // Create output stream
            var outputStream = new MemoryStream();

            if (format.Name.Equals("PNG", StringComparison.OrdinalIgnoreCase))
            {
                var encoder = new PngEncoder
                {
                    CompressionLevel = PngCompressionLevel.DefaultCompression
                };

                await image.SaveAsync(outputStream, encoder);
                result.ContentType = "image/png";
                result.FileExtension = ".png";
            }
            else
            {
                var encoder = new JpegEncoder
                {
                    Quality = options.Quality
                };

                await image.SaveAsync(outputStream, encoder);
                result.ContentType = "image/jpeg";
                result.FileExtension = ".jpg";
            }

            outputStream.Position = 0;
            result.ProcessedStream = outputStream;
            result.ProcessedSize = outputStream.Length;
            result.Success = true;

            return result;
        }
        catch (UnknownImageFormatException)
        {
            result.ErrorMessage = "Unknown or unsupported image format. Supported: JPG, PNG";
            return result;
        }
        catch (Exception ex)
        {
            result.ErrorMessage = $"Error processing image: {ex.Message}";
            return result;
        }
    }

    /// <inheritdoc />
    public async Task<bool> IsValidImageAsync(Stream inputStream)
    {
        try
        {
            inputStream.Position = 0;
            var format = Image.DetectFormat(inputStream);
            inputStream.Position = 0;
            await Task.CompletedTask;
            return format != null && IsSupportedFormat(format);
        }
        catch
        {
            return false;
        }
    }

    private static bool IsSupportedFormat(IImageFormat format)
    {
        return SupportedFormats.Any(f => f.Equals(format.Name, StringComparison.OrdinalIgnoreCase));
    }
}
