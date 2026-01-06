using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Imagedetection.Services;
using Imagedetection.Models;
using Imagedetection.Data;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

namespace Imagedetection.Controllers
{
    public class FaceDetectionBackofficeController : UmbracoAuthorizedApiController
    {
        private readonly IFaceDetectionService _faceDetectionService;
        private readonly IFaceRecognitionService _faceRecognitionService;
        private readonly IFaceThumbnailService _faceThumbnailService;
    private readonly FaceTaggingDbContext _context;
        private readonly ILogger<FaceDetectionBackofficeController> _logger;

        public FaceDetectionBackofficeController(
            IFaceDetectionService faceDetectionService,
            IFaceRecognitionService faceRecognitionService,
            IFaceThumbnailService faceThumbnailService,
            FaceTaggingDbContext context,
            ILogger<FaceDetectionBackofficeController> logger)
        {
            _faceDetectionService = faceDetectionService;
            _faceRecognitionService = faceRecognitionService;
            _faceThumbnailService = faceThumbnailService;
            _context = context;
            _logger = logger;
        }

        [HttpPost]
        [Route("/umbraco/backoffice/api/FaceDetection/DetectFaces")]
        public async Task<IActionResult> DetectFaces([FromBody] DetectFacesRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.ImageUrl))
                {
                    return BadRequest("Image URL is required");
                }

                _logger.LogInformation("Detecting faces for media: {MediaId}", request.MediaId);

                // Process the image for face detection
                var result = await _faceDetectionService.ProcessImageAsync(request.MediaId, request.ImageUrl, CancellationToken.None);

                if (result == null)
                {
                    return Ok(new List<object>());
                }

                // Convert to response format
                var response = new List<object>();
                foreach (var face in result.DetectedFaces)
                {
                    string? thumbnailUrl = null;
                    
                    // Generate thumbnail for ALL faces (both recognized and unrecognized)
                    try
                    {
                        _logger.LogInformation("Processing face at ({X}, {Y}) - Recognized: {IsRecognized}", 
                            face.X, face.Y, face.RecognizedPersonId.HasValue);
                        
                        if (face.RecognizedPersonId.HasValue)
                        {
                            // For recognized faces, get existing thumbnail
                            _logger.LogInformation("Getting existing thumbnail for recognized person {PersonId}", face.RecognizedPersonId.Value);
                            thumbnailUrl = await _faceThumbnailService.GetPrimaryThumbnailUrlAsync(face.RecognizedPersonId.Value);
                            _logger.LogInformation("Got existing thumbnail URL: {ThumbnailUrl}", thumbnailUrl);
                        }
                        else
                        {
                            // For unrecognized faces, create temporary thumbnail
                            _logger.LogInformation("Creating temporary thumbnail for unrecognized face");
                            var tempFaceTag = new FaceTag
                            {
                                FaceDetectionId = result.Id,
                                PersonName = face.RecognizedPersonName ?? "Unknown",
                                PersonEmail = null,
                                X = face.X,
                                Y = face.Y,
                                Width = face.Width,
                                Height = face.Height,
                                Confidence = face.Confidence,
                                TaggedBy = "System",
                                TaggedDate = DateTime.UtcNow,
                                IsConfirmed = false
                            };
                            
                            thumbnailUrl = await _faceThumbnailService.CreateTemporaryFaceThumbnailAsync(tempFaceTag, result.Id);
                            _logger.LogInformation("Created temporary thumbnail URL: {ThumbnailUrl}", thumbnailUrl);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to create thumbnail for face at ({X}, {Y})", face.X, face.Y);
                        thumbnailUrl = null;
                    }
                    
                    response.Add(new
                {
                    x = face.X,
                    y = face.Y,
                    width = face.Width,
                    height = face.Height,
                    confidence = face.Confidence,
                    recognizedPersonId = face.RecognizedPersonId,
                    recognizedPersonName = face.RecognizedPersonName ?? "Unknown",
                    detectionId = result.Id,
                        thumbnailUrl = thumbnailUrl
                    });
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error detecting faces for media: {MediaId}", request.MediaId);
                return StatusCode(500, new { message = "An error occurred during face detection" });
            }
        }

        [HttpPost]
        [Route("/umbraco/backoffice/api/FaceDetection/TagPerson")]
        public async Task<IActionResult> TagPerson([FromBody] TagPersonRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.PersonName))
                {
                    return BadRequest("Person name is required");
                }

                _logger.LogInformation("Tagging person: {PersonName} for detection: {DetectionId}", 
                    request.PersonName, request.FaceDetectionId);

                // Create or find the person
                var person = await _faceRecognitionService.CreateOrFindPersonAsync(request.PersonName, request.PersonEmail);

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
                    TaggedBy = "Backoffice User",
                    TaggedDate = DateTime.UtcNow,
                    IsConfirmed = true
                };

                // Save the face tag to database first
                _context.FaceTags.Add(faceTag);
                await _context.SaveChangesAsync();

                // Check if this person already has any thumbnails
                var existingThumbnails = await _faceThumbnailService.GetPersonThumbnailsAsync(person.Id);
                var isFirstThumbnail = !existingThumbnails.Any();

                // Now create thumbnail with the saved face tag
                // Set as primary if this is the first thumbnail for this person
                await _faceThumbnailService.CreateFaceThumbnailAsync(person.Id, faceTag, request.FaceDetectionId, isFirstThumbnail);

                return Ok(new { message = "Person tagged successfully", personId = person.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error tagging person: {PersonName}", request.PersonName);
                return StatusCode(500, new { message = "An error occurred while tagging the person" });
            }
        }

                    [HttpPut]
        [Route("/umbraco/backoffice/api/FaceDetection/UpdatePerson")]
        public async Task<IActionResult> UpdatePerson([FromBody] BackofficeUpdatePersonRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.PersonName))
                {
                    return BadRequest("Person name is required");
                }

                _logger.LogInformation("Updating person: {PersonId} to name: {PersonName}", 
                    request.PersonId, request.PersonName);

                // Update the person
                await _faceRecognitionService.UpdatePersonAsync(request.PersonId, request.PersonName, request.PersonEmail);

                return Ok(new { message = "Person updated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating person: {PersonId}", request.PersonId);
                return StatusCode(500, new { message = "An error occurred while updating the person" });
            }
        }

        [HttpGet]
        [Route("/umbraco/backoffice/api/FaceDetection/GetPeople")]
        public async Task<IActionResult> GetPeople([FromQuery] string? search = null)
        {
            try
            {
                var people = await _faceRecognitionService.GetAllPeopleAsync();
                
                // Apply search filter if provided
                if (!string.IsNullOrEmpty(search))
                {
                    people = people.Where(p => p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || 
                                              (p.Email != null && p.Email.Contains(search, StringComparison.OrdinalIgnoreCase)))
                                  .ToList();
                }
                
                return Ok(people);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting people list");
                return StatusCode(500, new { message = "An error occurred while retrieving people" });
            }
        }

        [HttpPost]
        [Route("/umbraco/backoffice/api/FaceDetection/AddPerson")]
        public async Task<IActionResult> AddPerson([FromBody] AddPersonRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.Name))
                {
                    return BadRequest("Name is required");
                }

                var person = await _faceRecognitionService.CreateOrFindPersonAsync(request.Name, request.Email);
                return Ok(person);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding person");
                return StatusCode(500, "An error occurred while adding person");
            }
        }

        [HttpGet]
        [Route("/umbraco/backoffice/api/FaceDetection/GetPerson/{personId}")]
        public async Task<IActionResult> GetPerson(int personId)
        {
            try
            {
                var person = await _faceRecognitionService.GetPersonByIdAsync(personId);
                if (person == null)
                {
                    return NotFound("Person not found");
                }

                return Ok(person);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting person {PersonId}", personId);
                return StatusCode(500, "An error occurred while getting person");
            }
        }

        [HttpGet]
        [Route("/umbraco/backoffice/api/FaceDetection/GetPersonImages/{personId}")]
        public async Task<IActionResult> GetPersonImages(int personId)
        {
            try
            {
                // Get all face tags for this person
                var faceTags = await _context.FaceTags
                    .Where(ft => ft.PersonId == personId)
                    .Include(ft => ft.FaceDetection)
                    .ToListAsync();

                var images = faceTags
                    .GroupBy(ft => ft.FaceDetection.ImagePath)
                    .Select(g => new
                    {
                        ImageUrl = g.First().FaceDetection.ImagePath,
                        TagCount = g.Count(),
                        LastTaggedDate = g.Max(ft => ft.TaggedDate),
                        DetectionId = g.First().FaceDetectionId
                    })
                    .ToList();

                return Ok(images);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting person images {PersonId}", personId);
                return StatusCode(500, "An error occurred while getting person images");
            }
        }

        [HttpPost]
        [Route("/umbraco/backoffice/api/FaceDetection/SetPrimaryThumbnail/{personId}/{thumbnailId}")]
        public async Task<IActionResult> SetPrimaryThumbnail(int personId, int thumbnailId)
        {
            try
            {
                await _faceThumbnailService.SetPrimaryThumbnailAsync(personId, thumbnailId);
                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting primary thumbnail {PersonId}/{ThumbnailId}", personId, thumbnailId);
                return StatusCode(500, "An error occurred while setting primary thumbnail");
            }
        }

        [HttpDelete]
        [Route("/umbraco/backoffice/api/FaceDetection/DeletePerson/{personId}")]
        public async Task<IActionResult> DeletePerson(int personId)
        {
            try
            {
                // Delete all face tags for this person
                var faceTags = await _context.FaceTags.Where(ft => ft.PersonId == personId).ToListAsync();
                _context.FaceTags.RemoveRange(faceTags);

                // Delete all thumbnails for this person
                var thumbnails = await _context.FaceThumbnails.Where(ft => ft.PersonId == personId).ToListAsync();
                _context.FaceThumbnails.RemoveRange(thumbnails);

                // Delete the person
                var person = await _context.People.FindAsync(personId);
                if (person != null)
                {
                    _context.People.Remove(person);
                }

                await _context.SaveChangesAsync();
                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting person {PersonId}", personId);
                return StatusCode(500, "An error occurred while deleting person");
            }
        }

        [HttpGet]
        [Route("/umbraco/backoffice/api/FaceDetection/Test")]
        public IActionResult Test()
        {
            return Ok(new { message = "FaceDetection controller is working!", timestamp = DateTime.UtcNow });
        }

        [HttpPost]
        [Route("/umbraco/backoffice/api/FaceDetection/ClearDatabase")]
        public async Task<IActionResult> ClearDatabase()
        {
            try
            {
                _logger.LogInformation("Clearing all face detection data from database");

                // Clear tables in the correct order (respecting foreign key constraints)
                _context.FaceThumbnails.RemoveRange(_context.FaceThumbnails);
                _context.FaceTags.RemoveRange(_context.FaceTags);
                _context.FaceDetections.RemoveRange(_context.FaceDetections);
                _context.People.RemoveRange(_context.People);

                await _context.SaveChangesAsync();

                _logger.LogInformation("Database cleared successfully");
                return Ok(new { message = "Database cleared successfully", timestamp = DateTime.UtcNow });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing database");
                return StatusCode(500, new { message = "An error occurred while clearing the database" });
            }
        }

        [HttpPost]
        [Route("/umbraco/backoffice/api/FaceDetection/TestImagePath")]
        public IActionResult TestImagePath([FromBody] DetectFacesRequest request)
        {
            try
            {
                var relativePath = request.ImageUrl.TrimStart('/');
                
                // Try multiple possible paths for development
                var possiblePaths = new List<string>
                {
                    // Build output directory (production/runtime)
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", relativePath),
                    // Source directory (development)
                    Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", relativePath),
                    // Parent directory (in case we're in a subdirectory)
                    Path.Combine(Directory.GetCurrentDirectory(), "..", "wwwroot", relativePath),
                    // Absolute path from project root
                    Path.Combine(Path.GetDirectoryName(AppDomain.CurrentDomain.BaseDirectory) ?? "", "..", "..", "..", "wwwroot", relativePath)
                };

                var results = new List<object>();
                var foundPath = "";
                var fileExists = false;

                foreach (var path in possiblePaths)
                {
                    var normalizedPath = Path.GetFullPath(path);
                    var exists = System.IO.File.Exists(normalizedPath);
                    results.Add(new { path = normalizedPath, exists = exists });
                    
                    if (exists && string.IsNullOrEmpty(foundPath))
                    {
                        foundPath = normalizedPath;
                        fileExists = true;
                    }
                }
                
                return Ok(new { 
                    originalUrl = request.ImageUrl,
                    possiblePaths = results,
                    foundPath = foundPath,
                    fileExists = fileExists,
                    baseDirectory = AppDomain.CurrentDomain.BaseDirectory,
                    currentDirectory = Directory.GetCurrentDirectory()
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }

    public class DetectFacesRequest
    {
        public string MediaId { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
    }

    public class TagPersonRequest
    {
        public int FaceDetectionId { get; set; }
        public string PersonName { get; set; } = string.Empty;
        public string? PersonEmail { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public double Confidence { get; set; }
    }

    public class BackofficeUpdatePersonRequest
    {
        public int PersonId { get; set; }
        public string PersonName { get; set; } = string.Empty;
        public string? PersonEmail { get; set; }
    }

    public class AddPersonRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Email { get; set; }
    }
} 