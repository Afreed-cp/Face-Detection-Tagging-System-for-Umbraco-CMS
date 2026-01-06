using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Imagedetection.Models;
using Imagedetection.Data;
using Imagedetection.Services;

namespace Imagedetection.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PeopleController : ControllerBase
{
    private readonly FaceTaggingDbContext _context;
    private readonly IFaceThumbnailService _thumbnailService;
    private readonly ILogger<PeopleController> _logger;

    public PeopleController(
        FaceTaggingDbContext context, 
        IFaceThumbnailService thumbnailService,
        ILogger<PeopleController> logger)
    {
        _context = context;
        _thumbnailService = thumbnailService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetPeople()
    {
        var people = await _context.People
            .Include(p => p.FaceThumbnails.Where(t => t.IsPrimary))
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Email,
                p.CreatedDate,
                p.LastSeenDate,
                p.TotalTags,
                p.RecognitionCount,
                PrimaryThumbnail = p.FaceThumbnails.FirstOrDefault(t => t.IsPrimary) != null ? 
                    new { ThumbnailUrl = p.FaceThumbnails.FirstOrDefault(t => t.IsPrimary)!.ThumbnailUrl } : null
            })
            .ToListAsync();

        return Ok(people);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetPerson(int id)
    {
        var person = await _context.People
            .Include(p => p.FaceThumbnails)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (person == null)
        {
            return NotFound();
        }

        // Get recent tags separately to avoid Include issues
        var recentTags = await _context.FaceTags
            .Where(t => t.PersonName == person.Name)
            .OrderByDescending(t => t.TaggedDate)
            .Take(10)
            .Select(t => new
            {
                t.Id,
                t.PersonName,
                t.TaggedDate,
                t.IsConfirmed
            })
            .ToListAsync();

        return Ok(new
        {
            person.Id,
            person.Name,
            person.Email,
            person.CreatedDate,
            person.LastSeenDate,
            person.TotalTags,
            person.RecognitionCount,
            Thumbnails = person.FaceThumbnails
                .OrderByDescending(t => t.IsPrimary)
                .ThenByDescending(t => t.CreatedDate)
                .Select(t => new
                {
                    t.Id,
                    t.ThumbnailUrl,
                    t.Confidence,
                    t.CreatedDate,
                    t.IsPrimary
                }),
            RecentTags = recentTags
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreatePerson([FromBody] CreatePersonRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var person = new Person
        {
            Name = request.Name,
            Email = request.Email,
            CreatedDate = DateTime.UtcNow,
            RecognitionCount = 0
        };

        _context.People.Add(person);
        await _context.SaveChangesAsync();

        return Ok(new { person.Id, person.Name, Message = "Person created successfully" });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdatePerson(int id, [FromBody] UpdatePersonRequest request)
    {
        var person = await _context.People.FindAsync(id);
        if (person == null)
        {
            return NotFound();
        }

        person.Name = request.Name;
        person.Email = request.Email;

        await _context.SaveChangesAsync();

        return Ok(new { Message = "Person updated successfully" });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeletePerson(int id)
    {
        var person = await _context.People.FindAsync(id);
        if (person == null)
        {
            return NotFound();
        }

        _context.People.Remove(person);
        await _context.SaveChangesAsync();

        return Ok(new { Message = "Person deleted successfully" });
    }

    [HttpPost("{id}/thumbnails/{thumbnailId}/set-primary")]
    public async Task<IActionResult> SetPrimaryThumbnail(int id, int thumbnailId)
    {
        await _thumbnailService.SetPrimaryThumbnailAsync(id, thumbnailId);
        return Ok(new { Message = "Primary thumbnail set successfully" });
    }

    [HttpGet("{id}/thumbnails")]
    public async Task<IActionResult> GetPersonThumbnails(int id)
    {
        var thumbnails = await _thumbnailService.GetPersonThumbnailsAsync(id);
        return Ok(thumbnails);
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchPeople([FromQuery] string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Ok(new List<object>());
        }

        var people = await _context.People
            .Where(p => p.Name.ToLower().Contains(query.ToLower()))
            .Include(p => p.FaceThumbnails.Where(t => t.IsPrimary))
            .Take(10)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Email,
                PrimaryThumbnail = p.FaceThumbnails.FirstOrDefault(t => t.IsPrimary) != null ? 
                    new { ThumbnailUrl = p.FaceThumbnails.FirstOrDefault(t => t.IsPrimary)!.ThumbnailUrl } : null
            })
            .ToListAsync();

        return Ok(people);
    }

    [HttpGet("{id}/images")]
    public async Task<IActionResult> GetPersonImages(int id)
    {
        try
        {
            var person = await _context.People
                .FirstOrDefaultAsync(p => p.Id == id);

            if (person == null)
            {
                _logger.LogWarning("Person with ID {PersonId} not found", id);
                return NotFound();
            }

            _logger.LogInformation("Getting images for person: {PersonName} (ID: {PersonId})", person.Name, id);

            // Get images separately to avoid Include issues
            var faceTagsWithDetections = await _context.FaceTags
                .Where(t => t.PersonName == person.Name)
                .Join(_context.FaceDetections,
                      tag => tag.FaceDetectionId,
                      detection => detection.Id,
                      (tag, detection) => new { tag, detection })
                .ToListAsync();

            _logger.LogInformation("Found {TagCount} face tags for person {PersonName}", faceTagsWithDetections.Count, person.Name);

                    // Group by detection ID to show each unique upload/detection
        var images = faceTagsWithDetections
            .GroupBy(x => x.detection.Id) // Group by detection ID to show each upload
            .Select(g => new
            {
                ImagePath = g.First().detection.ImagePath,
                ImageUrl = $"/uploads/{Path.GetFileName(g.First().detection.ImagePath)}",
                DetectionId = g.First().detection.Id,
                TagCount = g.Count(),
                FirstTaggedDate = g.Min(x => x.tag.TaggedDate),
                LastTaggedDate = g.Max(x => x.tag.TaggedDate)
            })
            .OrderByDescending(img => img.LastTaggedDate)
            .ToList();

            _logger.LogInformation("Returning {ImageCount} unique images for person {PersonName}", images.Count, person.Name);

            return Ok(images);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting images for person ID {PersonId}", id);
            return StatusCode(500, "Internal server error");
        }
    }
}

public class CreatePersonRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
}

public class UpdatePersonRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
} 