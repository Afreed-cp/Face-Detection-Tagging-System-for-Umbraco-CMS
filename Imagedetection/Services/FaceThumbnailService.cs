using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Formats.Jpeg;
using Imagedetection.Models;
using Imagedetection.Data;
using Microsoft.EntityFrameworkCore;

namespace Imagedetection.Services;

public class FaceThumbnailService : IFaceThumbnailService
{
    private readonly FaceTaggingDbContext _context;
    private readonly ILogger<FaceThumbnailService> _logger;
    private readonly IWebHostEnvironment _environment;
    private readonly IFaceRecognitionService _faceRecognitionService;

    public FaceThumbnailService(
        FaceTaggingDbContext context, 
        ILogger<FaceThumbnailService> logger,
        IWebHostEnvironment environment,
        IFaceRecognitionService faceRecognitionService)
    {
        _context = context;
        _logger = logger;
        _environment = environment;
        _faceRecognitionService = faceRecognitionService;
    }

    public async Task<FaceThumbnail> CreateFaceThumbnailAsync(FaceTag faceTag, string originalImagePath, int personId, bool isPrimary = false)
    {
        try
        {
            // Create thumbnails directory if it doesn't exist
            var thumbnailsDir = Path.Combine(_environment.WebRootPath, "face-thumbnails");
            Directory.CreateDirectory(thumbnailsDir);

            // Generate unique filename
            var thumbnailFileName = $"face_{faceTag.Id}_{DateTime.UtcNow:yyyyMMddHHmmss}.jpg";
            var thumbnailPath = Path.Combine(thumbnailsDir, thumbnailFileName);
            var thumbnailUrl = $"/face-thumbnails/{thumbnailFileName}";

            // Load original image and crop the face
            using var originalImage = await Image.LoadAsync(originalImagePath);
            
            // Calculate crop rectangle with some padding
            var padding = Math.Min(faceTag.Width, faceTag.Height) * 0.1; // 10% padding
            var cropX = Math.Max(0, faceTag.X - (int)padding);
            var cropY = Math.Max(0, faceTag.Y - (int)padding);
            var cropWidth = Math.Min(faceTag.Width + (int)(padding * 2), originalImage.Width - cropX);
            var cropHeight = Math.Min(faceTag.Height + (int)(padding * 2), originalImage.Height - cropY);

            // Crop the face
            using var faceThumbnail = originalImage.Clone(ctx => ctx
                .Crop(new Rectangle(cropX, cropY, cropWidth, cropHeight))
                .Resize(150, 150)); // Resize to standard thumbnail size

            // Save the thumbnail
            await faceThumbnail.SaveAsync(thumbnailPath, new JpegEncoder { Quality = 90 });

            // Generate face encoding for recognition
            var faceRegion = new FaceRegion
            {
                X = faceTag.X,
                Y = faceTag.Y,
                Width = faceTag.Width,
                Height = faceTag.Height,
                Confidence = faceTag.Confidence
            };
            
            var faceEncoding = await _faceRecognitionService.GenerateFaceEncodingAsync(originalImagePath, faceRegion);

            // Create database record
            var thumbnail = new FaceThumbnail
            {
                PersonId = personId,
                FaceTagId = faceTag.Id,
                ThumbnailPath = thumbnailPath,
                ThumbnailUrl = thumbnailUrl,
                FaceEncoding = faceEncoding,
                Confidence = faceTag.Confidence,
                CreatedDate = DateTime.UtcNow,
                IsPrimary = isPrimary
            };

            _context.FaceThumbnails.Add(thumbnail);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Created face thumbnail: {ThumbnailPath}", thumbnailPath);
            return thumbnail;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating face thumbnail for FaceTag {FaceTagId}", faceTag.Id);
            throw;
        }
    }

    public async Task<string> GetThumbnailUrlAsync(int thumbnailId)
    {
        var thumbnail = await _context.FaceThumbnails.FindAsync(thumbnailId);
        return thumbnail?.ThumbnailUrl ?? string.Empty;
    }

    public async Task<byte[]> GetThumbnailBytesAsync(int thumbnailId)
    {
        var thumbnail = await _context.FaceThumbnails.FindAsync(thumbnailId);
        if (thumbnail == null || !File.Exists(thumbnail.ThumbnailPath))
        {
            return Array.Empty<byte>();
        }

        return await File.ReadAllBytesAsync(thumbnail.ThumbnailPath);
    }

    public async Task<List<FaceThumbnail>> GetPersonThumbnailsAsync(int personId)
    {
        return await _context.FaceThumbnails
            .Where(t => t.PersonId == personId)
            .OrderByDescending(t => t.IsPrimary)
            .ThenByDescending(t => t.CreatedDate)
            .ToListAsync();
    }

    public async Task<FaceThumbnail?> GetPrimaryThumbnailAsync(int personId)
    {
        return await _context.FaceThumbnails
            .FirstOrDefaultAsync(t => t.PersonId == personId && t.IsPrimary);
    }

    public async Task SetPrimaryThumbnailAsync(int personId, int thumbnailId)
    {
        // Remove primary flag from all thumbnails for this person
        var personThumbnails = await _context.FaceThumbnails
            .Where(t => t.PersonId == personId)
            .ToListAsync();

        foreach (var thumbnail in personThumbnails)
        {
            thumbnail.IsPrimary = thumbnail.Id == thumbnailId;
        }

        // Update person's primary thumbnail reference
        var person = await _context.People.FindAsync(personId);
        if (person != null)
        {
            person.PrimaryThumbnailId = thumbnailId;
        }

        await _context.SaveChangesAsync();
    }

    public async Task<FaceThumbnail> CreateFaceThumbnailAsync(int personId, FaceTag faceTag, int faceDetectionId, bool isPrimary = false)
    {
        try
        {
            // Get the original image path from the face detection
            var faceDetection = await _context.FaceDetections.FindAsync(faceDetectionId);
            if (faceDetection == null)
            {
                throw new ArgumentException($"Face detection with ID {faceDetectionId} not found");
            }

            // Extract the actual image path (before the | separator)
            var imagePathParts = faceDetection.ImagePath.Split('|');
            var actualImagePath = imagePathParts[0];
            var originalImagePath = Path.Combine(_environment.WebRootPath, actualImagePath.TrimStart('/'));
            
            return await CreateFaceThumbnailAsync(faceTag, originalImagePath, personId, isPrimary);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating face thumbnail for person {PersonId}, detection {DetectionId}", personId, faceDetectionId);
            throw;
        }
    }

    public async Task<string?> GetPrimaryThumbnailUrlAsync(int personId)
    {
        try
        {
            var primaryThumbnail = await GetPrimaryThumbnailAsync(personId);
            return primaryThumbnail?.ThumbnailUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting primary thumbnail URL for person {PersonId}", personId);
            return null;
        }
    }

    public async Task<string> CreateTemporaryFaceThumbnailAsync(FaceTag faceTag, int faceDetectionId)
    {
        try
        {
            _logger.LogInformation("Creating temporary thumbnail for face detection {DetectionId}", faceDetectionId);
            
            // Get the original image path from the face detection
            var faceDetection = await _context.FaceDetections.FindAsync(faceDetectionId);
            if (faceDetection == null)
            {
                throw new ArgumentException($"Face detection with ID {faceDetectionId} not found");
            }

            _logger.LogInformation("Found face detection with image path: {ImagePath}", faceDetection.ImagePath);
            
            // Extract the actual image path (before the | separator)
            var imagePathParts = faceDetection.ImagePath.Split('|');
            var actualImagePath = imagePathParts[0];
            var originalImagePath = Path.Combine(_environment.WebRootPath, actualImagePath.TrimStart('/'));
            _logger.LogInformation("Full image path: {FullPath}", originalImagePath);
            _logger.LogInformation("File exists: {FileExists}", File.Exists(originalImagePath));
            
            // Create thumbnails directory if it doesn't exist
            var thumbnailsDir = Path.Combine(_environment.WebRootPath, "face-thumbnails");
            Directory.CreateDirectory(thumbnailsDir);

            // Generate unique filename for temporary thumbnail
            var thumbnailFileName = $"temp_face_{faceDetectionId}_{faceTag.X}_{faceTag.Y}_{DateTime.UtcNow:yyyyMMddHHmmss}.jpg";
            var thumbnailPath = Path.Combine(thumbnailsDir, thumbnailFileName);
            var thumbnailUrl = $"/face-thumbnails/{thumbnailFileName}";

            // Load original image and crop the face
            using var originalImage = await Image.LoadAsync(originalImagePath);
            
            // Calculate crop rectangle with some padding
            var padding = Math.Min(faceTag.Width, faceTag.Height) * 0.1; // 10% padding
            var cropX = Math.Max(0, faceTag.X - (int)padding);
            var cropY = Math.Max(0, faceTag.Y - (int)padding);
            var cropWidth = Math.Min(faceTag.Width + (int)(padding * 2), originalImage.Width - cropX);
            var cropHeight = Math.Min(faceTag.Height + (int)(padding * 2), originalImage.Height - cropY);

            // Crop the face
            using var faceThumbnail = originalImage.Clone(ctx => ctx
                .Crop(new Rectangle(cropX, cropY, cropWidth, cropHeight))
                .Resize(150, 150)); // Resize to standard thumbnail size

            // Save the thumbnail
            await faceThumbnail.SaveAsync(thumbnailPath, new JpegEncoder { Quality = 90 });

            _logger.LogInformation("Created temporary face thumbnail: {ThumbnailPath}", thumbnailPath);
            _logger.LogInformation("Thumbnail file exists: {FileExists}", File.Exists(thumbnailPath));
            _logger.LogInformation("Returning thumbnail URL: {ThumbnailUrl}", thumbnailUrl);
            return thumbnailUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating temporary face thumbnail for detection {DetectionId}", faceDetectionId);
            throw;
        }
    }
} 