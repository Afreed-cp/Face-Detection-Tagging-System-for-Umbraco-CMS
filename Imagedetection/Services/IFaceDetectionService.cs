using Imagedetection.Models;

namespace Imagedetection.Services;

public interface IFaceDetectionService
{
    Task<FaceDetectionResult> DetectFacesAsync(string imagePath);
    Task<FaceDetectionResult> DetectFacesAsync(Stream imageStream, string fileName);
    Task<FaceDetectionResult?> ProcessImageAsync(string mediaId, string imageUrl, CancellationToken cancellationToken = default);
    Task<bool> ValidateImageAsync(string imagePath);
    Task<byte[]> DrawBoundingBoxesAsync(string imagePath, List<FaceRegion> faces);
    Task<byte[]> DrawBoundingBoxesAsync(Stream imageStream, List<FaceRegion> faces);
} 