namespace Imagedetection.Services;

public interface IImageProcessingService
{
    Task<string> SaveProcessedImageAsync(byte[] imageData, string originalPath);
    Task<byte[]> ResizeImageAsync(byte[] imageData, int maxWidth, int maxHeight);
    Task<bool> IsValidImageAsync(byte[] imageData);
    Task<ImageMetadata> GetImageMetadataAsync(string imagePath);
    Task<byte[]> ConvertToJpegAsync(byte[] imageData, int quality = 90);
}

public class ImageMetadata
{
    public int Width { get; set; }
    public int Height { get; set; }
    public string Format { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public DateTime? CreatedDate { get; set; }
} 