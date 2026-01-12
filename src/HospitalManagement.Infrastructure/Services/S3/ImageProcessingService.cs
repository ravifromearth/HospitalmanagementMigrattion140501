using Microsoft.Extensions.Logging;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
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
    /// Whether to convert to WebP format
    /// </summary>
    public bool ConvertToWebP { get; set; } = true;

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
        ConvertToWebP = true,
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
        ConvertToWebP = true,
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
    private readonly ILogger<ImageProcessingService> _logger;

    private static readonly string[] SupportedFormats = { "image/jpeg", "image/jpg", "image/png", "image/gif", "image/webp", "image/bmp" };

    public ImageProcessingService(ILogger<ImageProcessingService> logger)
    {
        _logger = logger;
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

            // Load the image
            using var image = await Image.LoadAsync(inputStream);

            _logger.LogInformation(
                "Processing image: Original size {OriginalWidth}x{OriginalHeight}, {OriginalBytes} bytes",
                image.Width, image.Height, result.OriginalSize);

            // Crop to square if needed (for profile pictures)
            if (options.CropToSquare && image.Width != image.Height)
            {
                var size = Math.Min(image.Width, image.Height);
                var x = (image.Width - size) / 2;
                var y = (image.Height - size) / 2;

                image.Mutate(ctx => ctx.Crop(new Rectangle(x, y, size, size)));
                _logger.LogDebug("Cropped image to {Size}x{Size}", size, size);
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
                _logger.LogDebug("Resized image to {Width}x{Height}", image.Width, image.Height);
            }

            result.Width = image.Width;
            result.Height = image.Height;

            // Create output stream
            var outputStream = new MemoryStream();

            if (options.ConvertToWebP)
            {
                // Encode as WebP with compression
                var encoder = new WebpEncoder
                {
                    Quality = options.Quality,
                    FileFormat = WebpFileFormatType.Lossy,
                    Method = WebpEncodingMethod.Default
                };

                await image.SaveAsync(outputStream, encoder);
                result.ContentType = "image/webp";
                result.FileExtension = ".webp";
            }
            else
            {
                // Keep original format but still compress
                await image.SaveAsJpegAsync(outputStream);
                result.ContentType = "image/jpeg";
                result.FileExtension = ".jpg";
            }

            outputStream.Position = 0;
            result.ProcessedStream = outputStream;
            result.ProcessedSize = outputStream.Length;
            result.Success = true;

            var compressionRatio = (1 - (double)result.ProcessedSize / result.OriginalSize) * 100;
            _logger.LogInformation(
                "Image processed: {Width}x{Height}, {ProcessedBytes} bytes ({Compression:F1}% compression)",
                result.Width, result.Height, result.ProcessedSize, compressionRatio);

            return result;
        }
        catch (UnknownImageFormatException ex)
        {
            _logger.LogWarning(ex, "Unknown image format");
            result.ErrorMessage = "Unknown or unsupported image format. Supported: JPEG, PNG, GIF, WebP, BMP";
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing image");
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
            var info = await Image.IdentifyAsync(inputStream);
            inputStream.Position = 0;
            return info != null;
        }
        catch
        {
            return false;
        }
    }
}
