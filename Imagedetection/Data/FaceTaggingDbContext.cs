using Microsoft.EntityFrameworkCore;
using Imagedetection.Models;

namespace Imagedetection.Data;

public class FaceTaggingDbContext : DbContext
{
    public FaceTaggingDbContext(DbContextOptions<FaceTaggingDbContext> options) : base(options)
    {
    }

    public DbSet<FaceDetectionResult> FaceDetections { get; set; }
    public DbSet<FaceTag> FaceTags { get; set; }
    public DbSet<Person> People { get; set; }
    public DbSet<FaceThumbnail> FaceThumbnails { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // FaceDetectionResult configuration
        modelBuilder.Entity<FaceDetectionResult>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ImagePath).IsRequired().HasMaxLength(500);
            entity.Property(e => e.CreatedDate).IsRequired();
            entity.HasIndex(e => e.ImageId);
            entity.HasIndex(e => e.CreatedDate);
            
            // Ignore DetectedFaces as it's not a database entity
            entity.Ignore(e => e.DetectedFaces);
        });

        // FaceTag configuration
        modelBuilder.Entity<FaceTag>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PersonName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.PersonEmail).HasMaxLength(255);
            entity.Property(e => e.TaggedBy).IsRequired().HasMaxLength(100);
            entity.Property(e => e.TaggedDate).IsRequired();
            
            entity.HasOne(e => e.FaceDetection)
                .WithMany(e => e.FaceTags)
                .HasForeignKey(e => e.FaceDetectionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Person configuration
        modelBuilder.Entity<Person>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.CreatedDate).IsRequired();
            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.Email);
            
            // Ignore UI-only properties that are not mapped to database
            entity.Ignore(e => e.FaceTags);
            entity.Ignore(e => e.FaceThumbnails);
            entity.Ignore(e => e.PrimaryThumbnail);
            entity.Ignore(e => e.Thumbnails);
        });

        // FaceThumbnail configuration
        modelBuilder.Entity<FaceThumbnail>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ThumbnailPath).IsRequired().HasMaxLength(500);
            entity.Property(e => e.ThumbnailUrl).HasMaxLength(500);
            entity.Property(e => e.CreatedDate).IsRequired();
            
            entity.HasOne(e => e.Person)
                .WithMany(e => e.FaceThumbnails)
                .HasForeignKey(e => e.PersonId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(e => e.FaceTag)
                .WithMany()
                .HasForeignKey(e => e.FaceTagId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
} 