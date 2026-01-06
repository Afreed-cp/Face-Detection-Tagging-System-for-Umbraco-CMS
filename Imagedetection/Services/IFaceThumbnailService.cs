using Imagedetection.Models;

namespace Imagedetection.Services;

public interface IFaceThumbnailService
{
    Task<FaceThumbnail> CreateFaceThumbnailAsync(FaceTag faceTag, string originalImagePath, int personId, bool isPrimary = false);
    Task<FaceThumbnail> CreateFaceThumbnailAsync(int personId, FaceTag faceTag, int faceDetectionId, bool isPrimary = false);
    Task<string> CreateTemporaryFaceThumbnailAsync(FaceTag faceTag, int faceDetectionId);
    Task<string> GetThumbnailUrlAsync(int thumbnailId);
    Task<string?> GetPrimaryThumbnailUrlAsync(int personId);
    Task<byte[]> GetThumbnailBytesAsync(int thumbnailId);
    Task<List<FaceThumbnail>> GetPersonThumbnailsAsync(int personId);
    Task<FaceThumbnail?> GetPrimaryThumbnailAsync(int personId);
    Task SetPrimaryThumbnailAsync(int personId, int thumbnailId);
} 