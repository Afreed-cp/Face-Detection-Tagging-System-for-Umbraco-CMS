using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Imagedetection.Models;
using Imagedetection.Data;
using Imagedetection.Services;

namespace Imagedetection.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FaceTaggingController : ControllerBase
{
    private readonly FaceTaggingDbContext _context;
    private readonly IFaceThumbnailService _thumbnailService;
    private readonly ILogger<FaceTaggingController> _logger;

    public FaceTaggingController(
        FaceTaggingDbContext context, 
        IFaceThumbnailService thumbnailService,
        ILogger<FaceTaggingController> logger)
    {
        _context = context;
        _thumbnailService = thumbnailService;
        _logger = logger;
    }

    [HttpPost("tag")]
    public async Task<IActionResult> AddTag([FromBody] AddTagRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            // Find or create person
            var person = await _context.People
                .FirstOrDefaultAsync(p => p.Name.ToLower() == request.PersonName.ToLower());

            if (person == null)
            {
                person = new Person
                {
                    Name = request.PersonName,
                    Email = request.PersonEmail,
                    CreatedDate = DateTime.UtcNow
                };
                _context.People.Add(person);
            }

            // Create face tag
            var faceTag = new FaceTag
            {
                FaceDetectionId = request.FaceDetectionId,
                PersonName = request.PersonName,
                PersonEmail = request.PersonEmail,
                X = request.X,
                Y = request.Y,
                Width = request.Width,
                Height = request.Height,
                Confidence = request.Confidence,
                TaggedBy = request.TaggedBy ?? "Anonymous",
                TaggedDate = DateTime.UtcNow,
                IsConfirmed = true
            };

            _context.FaceTags.Add(faceTag);
            await _context.SaveChangesAsync(); // Save to get the faceTag.Id
            
            // Update person's tag count and last seen date
            person.TotalTags++;
            person.LastSeenDate = DateTime.UtcNow;
            person.RecognitionCount++;
            
            // Get the original image path to create thumbnail
            var detection = await _context.FaceDetections.FindAsync(request.FaceDetectionId);
            if (detection != null && !string.IsNullOrEmpty(detection.ImagePath))
            {
                try
                {
                    // Check if this is the first thumbnail for this person
                    var existingThumbnails = await _context.FaceThumbnails
                        .Where(t => t.PersonId == person.Id)
                        .ToListAsync();
                    
                    var isPrimary = !existingThumbnails.Any();
                    
                    // Create face thumbnail
                    var thumbnail = await _thumbnailService.CreateFaceThumbnailAsync(faceTag, detection.ImagePath, person.Id, isPrimary);
                    
                    // Update person's primary thumbnail reference if this is the first one
                    if (isPrimary)
                    {
                        person.PrimaryThumbnailId = thumbnail.Id;
                        await _context.SaveChangesAsync();
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating thumbnail for face tag {FaceTagId}", faceTag.Id);
                    // Continue without thumbnail - don't fail the entire operation
                }
            }
            
            await _context.SaveChangesAsync();

            return Ok(new
            {
                Id = faceTag.Id,
                PersonId = person.Id,
                Message = "Tag added successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding face tag");
            return StatusCode(500, "Error adding tag");
        }
    }

    [HttpPut("update/{id}")]
    public async Task<IActionResult> UpdateTag(int id, [FromBody] UpdateTagRequest request)
    {
        var tag = await _context.FaceTags.FindAsync(id);
        if (tag == null)
        {
            return NotFound();
        }

        try
        {
            tag.PersonName = request.PersonName;
            tag.PersonEmail = request.PersonEmail;
            tag.X = request.X;
            tag.Y = request.Y;
            tag.Width = request.Width;
            tag.Height = request.Height;
            tag.Confidence = request.Confidence;
            tag.IsConfirmed = request.IsConfirmed;

            await _context.SaveChangesAsync();

            return Ok(new { Message = "Tag updated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating tag {Id}", id);
            return StatusCode(500, "Error updating tag");
        }
    }

    [HttpDelete("remove/{id}")]
    public async Task<IActionResult> RemoveTag(int id)
    {
        var tag = await _context.FaceTags.FindAsync(id);
        if (tag == null)
        {
            return NotFound();
        }

        try
        {
            _context.FaceTags.Remove(tag);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Tag removed successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing tag {Id}", id);
            return StatusCode(500, "Error removing tag");
        }
    }

    [HttpGet("test")]
    public IActionResult Test()
    {
        return Ok(new { message = "FaceTagging API is working!", timestamp = DateTime.UtcNow });
    }

    [HttpGet("suggestions")]
    public async Task<IActionResult> GetNameSuggestions([FromQuery] string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Ok(new List<string>());
        }

        var suggestions = await _context.People
            .Where(p => p.Name.ToLower().Contains(query.ToLower()))
            .OrderBy(p => p.Name)
            .Take(10)
            .Select(p => p.Name)
            .ToListAsync();

        return Ok(suggestions);
    }

    [HttpGet("image/{imageId}")]
    public async Task<IActionResult> GetImageTags(string imageId)
    {
        var detection = await _context.FaceDetections
            .Include(d => d.FaceTags)
            .FirstOrDefaultAsync(d => d.ImageId == imageId);

        if (detection == null)
        {
            return NotFound();
        }

        return Ok(detection);
    }

    [HttpGet("public/{imageId}")]
    public async Task<IActionResult> GetPublicImageTags(string imageId)
    {
        var detection = await _context.FaceDetections
            .Include(d => d.FaceTags)
            .FirstOrDefaultAsync(d => d.ImageId == imageId);

        if (detection == null)
        {
            return NotFound();
        }

        // Return only confirmed tags for public display
        var publicFaces = detection.FaceTags
            .Where(t => t.IsConfirmed)
            .Select(t => new
            {
                X = t.X,
                Y = t.Y,
                Width = t.Width,
                Height = t.Height,
                Tags = new[]
                {
                    new
                    {
                        PersonName = t.PersonName,
                        Confidence = t.Confidence
                    }
                }
            });

        return Ok(publicFaces);
    }

    [HttpGet("public/media/{mediaUdi}")]
    public async Task<IActionResult> GetPublicImageTagsByMediaUdi(string mediaUdi)
    {
        try
        {
            _logger.LogInformation("Looking for face detection data for media UDI: {MediaUdi}", mediaUdi);
            
            // Try multiple UDI formats to handle different storage patterns
            var udiVariations = new List<string>
            {
                mediaUdi, // Original format (with hyphens)
                mediaUdi.Replace("-", ""), // Without hyphens
                $"umb://media/{mediaUdi}", // Full UDI format with hyphens
                $"umb://media/{mediaUdi.Replace("-", "")}" // Full UDI format without hyphens
            };

            // Find ALL detections for this UDI (not just the first one)
            var allDetections = new List<FaceDetectionResult>();
            
            foreach (var udi in udiVariations)
            {
                var detections = await _context.FaceDetections
                    .Include(d => d.FaceTags)
                    .Where(d => d.ImagePath.Contains(udi))
                    .ToListAsync();
                
                allDetections.AddRange(detections);
            }

            if (!allDetections.Any())
            {
                // Log all available detections for debugging
                var allAvailableDetections = await _context.FaceDetections
                    .Select(d => new { d.Id, d.ImagePath, d.CreatedDate })
                    .ToListAsync();
                
                _logger.LogWarning("No face detection found for media UDI: {MediaUdi}. Available detections: {Detections}", 
                    mediaUdi, string.Join(", ", allAvailableDetections.Select(d => $"ID:{d.Id}, Path:{d.ImagePath}")));
                
                // Return empty array instead of 404 to avoid breaking the frontend
                return Ok(new object[] { });
            }

            _logger.LogInformation("Found {DetectionCount} detections for media UDI {MediaUdi}", 
                allDetections.Count, mediaUdi);

            // Collect all face tags from all detections
            var allFaceTags = allDetections.SelectMany(d => d.FaceTags).ToList();
            
            _logger.LogInformation("Found {TagCount} total face tags across {DetectionCount} detections for media UDI {MediaUdi}", 
                allFaceTags.Count, allDetections.Count, mediaUdi);



            // Return all tags for public display (both confirmed and unconfirmed)
            var publicFaces = allFaceTags
                .Select(t => new
                {
                    X = t.X,
                    Y = t.Y,
                    Width = t.Width,
                    Height = t.Height,
                    Tags = new[]
                    {
                        new
                        {
                            PersonName = t.PersonName,
                            Confidence = t.Confidence
                        }
                    }
                });

            _logger.LogInformation("Returning {FaceCount} confirmed faces for media UDI {MediaUdi}", 
                publicFaces.Count(), mediaUdi);

            return Ok(publicFaces);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting face tags for media UDI: {MediaUdi}", mediaUdi);
            return StatusCode(500, "Internal server error");
        }
    }

    [HttpGet("people")]
    public async Task<IActionResult> GetAllPeople()
    {
        try
        {
            var people = await _context.People
                .OrderBy(p => p.Name)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Email,
                    p.TotalTags,
                    p.RecognitionCount,
                    p.LastSeenDate
                })
                .ToListAsync();

            return Ok(people);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all people");
            return StatusCode(500, "Internal server error");
        }
    }

    [HttpGet("debug/detections")]
    public async Task<IActionResult> GetDebugDetections()
    {
        try
        {
            var detections = await _context.FaceDetections
                .Include(d => d.FaceTags)
                .Select(d => new
                {
                    d.Id,
                    d.ImagePath,
                    d.CreatedDate,
                    d.IsProcessed,
                    FaceTagsCount = d.FaceTags.Count,
                    ConfirmedTagsCount = d.FaceTags.Count(t => t.IsConfirmed),
                    FaceTags = d.FaceTags.Select(t => new
                    {
                        t.Id,
                        t.PersonName,
                        t.IsConfirmed,
                        t.X,
                        t.Y,
                        t.Width,
                        t.Height
                    }).ToList()
                })
                .ToListAsync();

            return Ok(new
            {
                TotalDetections = detections.Count,
                Detections = detections
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting debug detections");
            return StatusCode(500, "Internal server error");
        }
    }

    [HttpGet("debug/media/{mediaUdi}")]
    public async Task<IActionResult> GetDebugMediaInfo(string mediaUdi)
    {
        try
        {
            // Try multiple UDI formats to handle different storage patterns
            var udiVariations = new List<string>
            {
                mediaUdi, // Original format (with hyphens)
                mediaUdi.Replace("-", ""), // Without hyphens
                $"umb://media/{mediaUdi}", // Full UDI format with hyphens
                $"umb://media/{mediaUdi.Replace("-", "")}" // Full UDI format without hyphens
            };
            
            var detections = await _context.FaceDetections
                .Include(d => d.FaceTags)
                .Where(d => udiVariations.Any(udi => d.ImagePath.Contains(udi)))
                .Select(d => new
                {
                    d.Id,
                    d.ImagePath,
                    d.CreatedDate,
                    d.IsProcessed,
                    FaceTagsCount = d.FaceTags.Count,
                    ConfirmedTagsCount = d.FaceTags.Count(t => t.IsConfirmed),
                    FaceTags = d.FaceTags.Select(t => new
                    {
                        t.Id,
                        t.PersonName,
                        t.IsConfirmed,
                        t.X,
                        t.Y,
                        t.Width,
                        t.Height
                    }).ToList()
                })
                .ToListAsync();

            return Ok(new
            {
                MediaUdi = mediaUdi,
                FullUdi = $"umb://media/{mediaUdi}",
                FoundDetections = detections.Count,
                Detections = detections
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting debug media info for UDI: {MediaUdi}", mediaUdi);
            return StatusCode(500, "Internal server error");
        }
    }
}

public class AddTagRequest
{
    public int FaceDetectionId { get; set; }
    public string PersonName { get; set; } = string.Empty;
    public string? PersonEmail { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double Confidence { get; set; }
    public string? TaggedBy { get; set; }
}

public class UpdateTagRequest
{
    public string PersonName { get; set; } = string.Empty;
    public string? PersonEmail { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double Confidence { get; set; }
    public bool IsConfirmed { get; set; }
} 