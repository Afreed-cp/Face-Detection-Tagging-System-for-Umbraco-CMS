using System.Text.Json.Serialization;

namespace Imagedetection.Models;

public class FaceThumbnail
{
    public int Id { get; set; }
    public int PersonId { get; set; }
    public int FaceTagId { get; set; }
    public string ThumbnailPath { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public byte[]? FaceEncoding { get; set; } // For future face recognition
    public double Confidence { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public bool IsPrimary { get; set; }
    
    // Navigation properties
    [JsonIgnore]
    public Person? Person { get; set; }
    [JsonIgnore]
    public FaceTag? FaceTag { get; set; }
} 