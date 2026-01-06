using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Imagedetection.Models;
using Imagedetection.Services;
using Imagedetection.Data;

namespace Imagedetection.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FaceDetectionController : ControllerBase
{
    private readonly IFaceDetectionService _faceDetectionService;
    private readonly IImageProcessingService _imageProcessingService;
    private readonly FaceTaggingDbContext _context;
    private readonly ILogger<FaceDetectionController> _logger;

    public FaceDetectionController(
        IFaceDetectionService faceDetectionService,
        IImageProcessingService imageProcessingService,
        FaceTaggingDbContext context,
        ILogger<FaceDetectionController> logger)
    {
        _faceDetectionService = faceDetectionService;
        _imageProcessingService = imageProcessingService;
        _context = context;
        _logger = logger;
    }

    [HttpPost("detect")]
    public async Task<IActionResult> DetectFaces(IFormFile image)
    {
        if (image == null || image.Length == 0)
        {
            return BadRequest("No image file provided");
        }

        try
        {
            // Validate image
            using var imageStream = image.OpenReadStream();
            var imageBytes = new byte[image.Length];
            await imageStream.ReadAsync(imageBytes, 0, (int)image.Length);
            
            if (!await _imageProcessingService.IsValidImageAsync(imageBytes))
            {
                return BadRequest("Invalid image file");
            }

            // Save image to disk
            var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            Directory.CreateDirectory(uploadsDir);
            
            var fileName = $"{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid()}_{image.FileName}";
            var filePath = Path.Combine(uploadsDir, fileName);
            
            await System.IO.File.WriteAllBytesAsync(filePath, imageBytes);

            // Process image for face detection
            using var processStream = new MemoryStream(imageBytes);
            var detectionResult = await _faceDetectionService.DetectFacesAsync(processStream, filePath);
            
            // Save to database
            _context.FaceDetections.Add(detectionResult);
            await _context.SaveChangesAsync();

            // Create initial FaceTags for detected faces (for preview purposes)
            foreach (var face in detectionResult.DetectedFaces)
            {
                var faceTag = new FaceTag
                {
                    FaceDetectionId = detectionResult.Id,
                    PersonName = face.RecognizedPersonName ?? "Unknown", // Auto-tag recognized faces
                    X = face.X,
                    Y = face.Y,
                    Width = face.Width,
                    Height = face.Height,
                    Confidence = face.Confidence,
                    TaggedBy = face.RecognizedPersonName != null ? "Auto-Recognition" : "System",
                    TaggedDate = DateTime.UtcNow,
                    IsConfirmed = face.RecognizedPersonName != null // Auto-confirm recognized faces
                };
                _context.FaceTags.Add(faceTag);
                
                // If face was recognized, create thumbnail and update person stats
                if (face.RecognizedPersonId.HasValue && face.RecognizedPersonName != null)
                {
                    var person = await _context.People.FindAsync(face.RecognizedPersonId.Value);
                    if (person != null)
                    {
                        person.TotalTags++;
                        person.LastSeenDate = DateTime.UtcNow;
                        person.RecognitionCount++;
                    }
                }
            }
            await _context.SaveChangesAsync();

            return Ok(new
            {
                Id = detectionResult.Id,
                DetectedFaces = detectionResult.DetectedFaces.Count,
                IsProcessed = detectionResult.IsProcessed,
                ErrorMessage = detectionResult.ErrorMessage
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing face detection for image {FileName}", image.FileName);
            return StatusCode(500, "Error processing image");
        }
    }

    [HttpGet("status/{id}")]
    public async Task<IActionResult> GetDetectionStatus(int id)
    {
        var detection = await _context.FaceDetections.FindAsync(id);
        if (detection == null)
        {
            return NotFound();
        }

        return Ok(new
        {
            Id = detection.Id,
            IsProcessed = detection.IsProcessed,
            DetectedFaces = detection.DetectedFaces.Count,
            ProcessedDate = detection.ProcessedDate,
            ErrorMessage = detection.ErrorMessage
        });
    }

    [HttpGet("results/{id}")]
    public async Task<IActionResult> GetDetectionResults(int id)
    {
        var detection = await _context.FaceDetections
            .Include(d => d.FaceTags)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (detection == null)
        {
            return NotFound();
        }

        // Return a clean response with face data
        return Ok(new
        {
            Id = detection.Id,
            ImagePath = detection.ImagePath,
            ImageId = detection.ImageId,
            CreatedDate = detection.CreatedDate,
            ProcessedDate = detection.ProcessedDate,
            IsProcessed = detection.IsProcessed,
            ErrorMessage = detection.ErrorMessage,
                                FaceTags = detection.FaceTags.Select(tag => new
                    {
                        Id = tag.Id,
                        X = tag.X,
                        Y = tag.Y,
                        Width = tag.Width,
                        Height = tag.Height,
                        Confidence = tag.Confidence,
                        PersonName = tag.PersonName,
                        IsConfirmed = tag.IsConfirmed,
                        RecognizedPersonName = tag.PersonName, // Use PersonName for recognized faces
                        RecognitionConfidence = tag.Confidence // Use confidence as recognition percentage
                    }).ToList()
        });
    }

    [HttpGet("image/{fileName}")]
    public IActionResult GetImage(string fileName)
    {
        var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        var filePath = Path.Combine(uploadsDir, fileName);
        
        if (!System.IO.File.Exists(filePath))
        {
            return NotFound();
        }
        
        var fileBytes = System.IO.File.ReadAllBytes(filePath);
        var contentType = GetContentType(fileName);
        
        return new FileContentResult(fileBytes, contentType);
    }

    private string GetContentType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            _ => "application/octet-stream"
        };
    }

    [HttpGet("test")]
    public async Task<IActionResult> TestFaceDetection()
    {
        try
        {
            var cascadePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "haarcascade_frontalface_alt.xml");
            var cascadeExists = System.IO.File.Exists(cascadePath); // Corrected usage of File.Exists

            return Ok(new
            {
                CascadeFileExists = cascadeExists,
                CascadePath = cascadePath,
                CurrentDirectory = AppDomain.CurrentDomain.BaseDirectory,
                FilesInDirectory = Directory.GetFiles(AppDomain.CurrentDomain.BaseDirectory, "*.xml").ToList()
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Error = ex.Message });
        }
    }

    [HttpGet("preview/{id}")]
    public async Task<IActionResult> GetDetectionPreview(int id)
    {
        var detection = await _context.FaceDetections
            .Include(d => d.FaceTags)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (detection == null)
        {
            return NotFound();
        }

        if (!System.IO.File.Exists(detection.ImagePath))
        {
            return NotFound("Original image not found");
        }

        try
        {
            // Convert FaceTags to FaceRegions for the preview
            var faceRegions = detection.FaceTags.Select(tag => new FaceRegion
            {
                X = tag.X,
                Y = tag.Y,
                Width = tag.Width,
                Height = tag.Height,
                Confidence = tag.Confidence
            }).ToList();

            var imageBytes = await _faceDetectionService.DrawBoundingBoxesAsync(detection.ImagePath, faceRegions);
            return File(imageBytes, "image/jpeg");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating preview for detection {Id}", id);
            return StatusCode(500, "Error generating preview");
        }
    }
} 