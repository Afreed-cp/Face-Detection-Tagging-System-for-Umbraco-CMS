using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;
using Imagedetection.Services;

namespace Imagedetection.Services;

public class ImageProcessingService : IImageProcessingService
{
    private readonly ILogger<ImageProcessingService> _logger;
    private readonly IWebHostEnvironment _environment;

    public ImageProcessingService(ILogger<ImageProcessingService> logger, IWebHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async Task<string> SaveProcessedImageAsync(byte[] imageData, string originalPath)
    {
        try
        {
            var fileName = Path.GetFileNameWithoutExtension(originalPath);
            var extension = Path.GetExtension(originalPath);
            var processedFileName = $"{fileName}_processed_{DateTime.UtcNow:yyyyMMddHHmmss}{extension}";
            
            var processedImagesPath = Path.Combine(_environment.WebRootPath, "processed-images");
            if (!Directory.Exists(processedImagesPath))
            {
                Directory.CreateDirectory(processedImagesPath);
            }
            
            var fullPath = Path.Combine(processedImagesPath, processedFileName);
            await File.WriteAllBytesAsync(fullPath, imageData);
            
            return $"/processed-images/{processedFileName}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving processed image");
            throw;
        }
    }

    public async Task<byte[]> ResizeImageAsync(byte[] imageData, int maxWidth, int maxHeight)
    {
        try
        {
            using var image = Image.Load(imageData);
            
            // Calculate new dimensions while maintaining aspect ratio
            var ratioX = (double)maxWidth / image.Width;
            var ratioY = (double)maxHeight / image.Height;
            var ratio = Math.Min(ratioX, ratioY);
            
            var newWidth = (int)(image.Width * ratio);
            var newHeight = (int)(image.Height * ratio);
            
            image.Mutate(x => x.Resize(newWidth, newHeight));
            
            using var outputStream = new MemoryStream();
            await image.SaveAsync(outputStream, new JpegEncoder { Quality = 90 });
            return outputStream.ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resizing image");
            throw;
        }
    }

    public async Task<bool> IsValidImageAsync(byte[] imageData)
    {
        try
        {
            using var image = Image.Load(imageData);
            return image.Width > 0 && image.Height > 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task<ImageMetadata> GetImageMetadataAsync(string imagePath)
    {
        try
        {
            if (!File.Exists(imagePath))
                throw new FileNotFoundException("Image file not found", imagePath);
            
            var fileInfo = new FileInfo(imagePath);
            using var image = Image.Load(imagePath);
            
            return new ImageMetadata
            {
                Width = image.Width,
                Height = image.Height,
                Format = image.Metadata.DecodedImageFormat?.Name ?? "Unknown",
                FileSize = fileInfo.Length,
                CreatedDate = fileInfo.CreationTime
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting image metadata for {ImagePath}", imagePath);
            throw;
        }
    }

    public async Task<byte[]> ConvertToJpegAsync(byte[] imageData, int quality = 90)
    {
        try
        {
            using var image = Image.Load(imageData);
            using var outputStream = new MemoryStream();
            
            await image.SaveAsync(outputStream, new JpegEncoder { Quality = quality });
            return outputStream.ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error converting image to JPEG");
            throw;
        }
    }
} 