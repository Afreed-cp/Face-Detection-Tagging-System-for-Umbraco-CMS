using System.Text.Json;
using System.Text.Json.Serialization;

namespace Imagedetection.Models;

public class FaceDetectionResult
{
    public int Id { get; set; }
    public string ImagePath { get; set; } = string.Empty;
    public string? ImageId { get; set; } // Umbraco Media Id (GUID)
    public List<FaceRegion> DetectedFaces { get; set; } = new();
    [JsonIgnore]
    public List<FaceTag> FaceTags { get; set; } = new();
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedDate { get; set; }
    public bool IsProcessed { get; set; }
    public string? ErrorMessage { get; set; }
}

    public class FaceRegion
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public double Confidence { get; set; }
        public int? RecognizedPersonId { get; set; }
        public string? RecognizedPersonName { get; set; }
    }

public class FaceTag
{
    public int Id { get; set; }
    public int FaceDetectionId { get; set; }
    public int? PersonId { get; set; } // Foreign key to Person
    public string PersonName { get; set; } = string.Empty;
    public string? PersonEmail { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double Confidence { get; set; }
    public string TaggedBy { get; set; } = string.Empty;
    public DateTime TaggedDate { get; set; } = DateTime.UtcNow;
    public bool IsConfirmed { get; set; }
    [JsonIgnore]
    public FaceDetectionResult? FaceDetection { get; set; }
    [JsonIgnore]
    public Person? Person { get; set; }
}

public class Person
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public int TotalTags { get; set; }
    public int? PrimaryThumbnailId { get; set; }
    public DateTime? LastSeenDate { get; set; }
    public int RecognitionCount { get; set; }
    
    // Navigation properties
    [JsonIgnore]
    public List<FaceTag> FaceTags { get; set; } = new();
    [JsonIgnore]
    public List<FaceThumbnail> FaceThumbnails { get; set; } = new();
    
    // Additional properties for UI (not mapped to database)
    [JsonIgnore]
    public FaceThumbnail? PrimaryThumbnail { get; set; }
    [JsonIgnore]
    public List<FaceThumbnail> Thumbnails { get; set; } = new();
}

// DTOs for API responses to avoid circular references
public class PersonDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateTime CreatedDate { get; set; }
    public int TotalTags { get; set; }
    public int? PrimaryThumbnailId { get; set; }
    public DateTime? LastSeenDate { get; set; }
    public int RecognitionCount { get; set; }
    public FaceThumbnailDto? PrimaryThumbnail { get; set; }
    public List<FaceThumbnailDto> Thumbnails { get; set; } = new();
}

public class FaceThumbnailDto
{
    public int Id { get; set; }
    public int PersonId { get; set; }
    public int FaceTagId { get; set; }
    public string ThumbnailPath { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public double Confidence { get; set; }
    public DateTime CreatedDate { get; set; }
    public bool IsPrimary { get; set; }
}

public class AddPersonRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
} 