using OpenCvSharp;
using Imagedetection.Models;
using Imagedetection.Services;
using Imagedetection.Data;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using OpenCvSharpSize = OpenCvSharp.Size;
using OpenCvSharpPoint = OpenCvSharp.Point;

namespace Imagedetection.Services;

public class FaceDetectionService : IFaceDetectionService
{
    private readonly CascadeClassifier _faceCascade;
    private readonly ILogger<FaceDetectionService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IFaceRecognitionService _faceRecognitionService;
    private readonly FaceTaggingDbContext _context;

    public FaceDetectionService(ILogger<FaceDetectionService> logger, IConfiguration configuration, IFaceRecognitionService faceRecognitionService, FaceTaggingDbContext context)
    {
        _logger = logger;
        _configuration = configuration;
        _faceRecognitionService = faceRecognitionService;
        _context = context;
        
        // Load the Haar cascade classifier for face detection
        var cascadePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "haarcascade_frontalface_alt.xml");
        if (!File.Exists(cascadePath))
        {
            // If the cascade file doesn't exist, we'll need to download it or use a different approach
            _logger.LogWarning("Haar cascade file not found at {CascadePath}", cascadePath);
            throw new FileNotFoundException("Haar cascade file not found", cascadePath);
        }
        
        _faceCascade = new CascadeClassifier(cascadePath);
    }

    public async Task<FaceDetectionResult> DetectFacesAsync(string imagePath)
    {
        if (!File.Exists(imagePath))
        {
            throw new FileNotFoundException("Image file not found", imagePath);
        }

        using var image = Cv2.ImRead(imagePath);
        return await DetectFacesInMatAsync(image, imagePath);
    }

    public async Task<FaceDetectionResult> DetectFacesAsync(Stream imageStream, string fileName)
    {
        var imageBytes = new byte[imageStream.Length];
        await imageStream.ReadAsync(imageBytes, 0, (int)imageStream.Length);
        
        using var mat = Cv2.ImDecode(imageBytes, ImreadModes.Color);
        return await DetectFacesInMatAsync(mat, fileName);
    }

    private async Task<FaceDetectionResult> DetectFacesInMatAsync(Mat image, string imagePath)
    {
        var result = new FaceDetectionResult
        {
            ImagePath = imagePath,
            CreatedDate = DateTime.UtcNow
        };

        try
        {
            _logger.LogInformation("Processing image: {ImagePath}, Size: {Width}x{Height}", 
                imagePath, image.Width, image.Height);

            // Convert to grayscale for face detection
            using var gray = new Mat();
            Cv2.CvtColor(image, gray, ColorConversionCodes.BGR2GRAY);
            
            _logger.LogInformation("Converted to grayscale, size: {Width}x{Height}", gray.Width, gray.Height);

            // Get configuration values with defaults
            var scaleFactor = _configuration.GetValue<double>("FaceDetection:ScaleFactor", 1.1);
            var minNeighbors = _configuration.GetValue<int>("FaceDetection:MinNeighbors", 3);
            var minFaceSize = _configuration.GetValue<int>("FaceDetection:MinFaceSize", 30);
            var maxFaceSize = _configuration.GetValue<int>("FaceDetection:MaxFaceSize", 300);

            _logger.LogInformation("Face detection parameters: scaleFactor={ScaleFactor}, minNeighbors={MinNeighbors}, minSize={MinSize}, maxSize={MaxSize}", 
                scaleFactor, minNeighbors, minFaceSize, maxFaceSize);

            // Detect faces with more lenient parameters
            var faces = _faceCascade.DetectMultiScale(
                gray,
                scaleFactor: scaleFactor,
                minNeighbors: minNeighbors,
                flags: HaarDetectionTypes.DoCannyPruning,
                minSize: new OpenCvSharpSize(minFaceSize, minFaceSize),
                maxSize: new OpenCvSharpSize(maxFaceSize, maxFaceSize)
            );

            _logger.LogInformation("Raw face detection result: {FaceCount} faces detected", faces.Length);

            // Convert detected faces to our model and try to recognize them
            foreach (var face in faces)
            {
                var faceRegion = new FaceRegion
                {
                    X = face.X,
                    Y = face.Y,
                    Width = face.Width,
                    Height = face.Height,
                    Confidence = 0.8 // Default confidence for Haar cascade
                };
                
                // Try to recognize the face
                var faceEncoding = await _faceRecognitionService.GenerateFaceEncodingAsync(imagePath, faceRegion);
                var recognizedPerson = await _faceRecognitionService.RecognizeFaceAsync(faceEncoding);
                
                if (recognizedPerson != null)
                {
                    faceRegion.RecognizedPersonId = recognizedPerson.Id;
                    faceRegion.RecognizedPersonName = recognizedPerson.Name;
                    
                    // Get the actual recognition confidence
                    var bestSimilarity = await _faceRecognitionService.GetBestSimilarityAsync(faceEncoding);
                    faceRegion.Confidence = bestSimilarity; // Store the recognition confidence
                    
                    _logger.LogInformation("Auto-recognized person {PersonName} in face at ({X}, {Y}) with confidence {Confidence}", 
                        recognizedPerson.Name, face.X, face.Y, bestSimilarity);
                }
                
                result.DetectedFaces.Add(faceRegion);
            }

            result.IsProcessed = true;
            result.ProcessedDate = DateTime.UtcNow;
            
            _logger.LogInformation("Detected {FaceCount} faces in image {ImagePath}", 
                result.DetectedFaces.Count, imagePath);
        }
        catch (Exception ex)
        {
            result.ErrorMessage = ex.Message;
            result.IsProcessed = false;
            _logger.LogError(ex, "Error detecting faces in image {ImagePath}", imagePath);
        }

        return result;
    }

    public async Task<bool> ValidateImageAsync(string imagePath)
    {
        try
        {
            if (!File.Exists(imagePath))
                return false;

            using var image = Cv2.ImRead(imagePath);
            return !image.Empty();
        }
        catch
        {
            return false;
        }
    }

    public async Task<byte[]> DrawBoundingBoxesAsync(string imagePath, List<FaceRegion> faces)
    {
        using var image = Cv2.ImRead(imagePath);
        return await DrawBoundingBoxesAsync(image, faces);
    }

    public async Task<byte[]> DrawBoundingBoxesAsync(Stream imageStream, List<FaceRegion> faces)
    {
        var imageBytes = new byte[imageStream.Length];
        await imageStream.ReadAsync(imageBytes, 0, (int)imageStream.Length);
        
        using var mat = Cv2.ImDecode(imageBytes, ImreadModes.Color);
        return await DrawBoundingBoxesAsync(mat, faces);
    }

    private async Task<byte[]> DrawBoundingBoxesAsync(Mat image, List<FaceRegion> faces)
    {
        var result = image.Clone();
        
        foreach (var face in faces)
        {
            var rect = new Rect(face.X, face.Y, face.Width, face.Height);
            Cv2.Rectangle(result, rect, Scalar.Red, 2);
            
            // Add confidence text
            var text = $"Face ({face.Confidence:P0})";
            var textSize = Cv2.GetTextSize(text, HersheyFonts.HersheySimplex, 0.5, 1, out var baseline);
            Cv2.PutText(result, text, new OpenCvSharpPoint(face.X, face.Y - 5), 
                HersheyFonts.HersheySimplex, 0.5, Scalar.Red, 1);
        }

        return result.ToBytes();
    }

    public async Task<FaceDetectionResult?> ProcessImageAsync(string mediaId, string imageUrl, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Processing image for media: {MediaId}, URL: {ImageUrl}", mediaId, imageUrl);

            // Convert Umbraco media URL to file path
            var imagePath = ConvertMediaUrlToPath(imageUrl);
            if (!File.Exists(imagePath))
            {
                _logger.LogWarning("Image file not found: {ImagePath}", imagePath);
                return null;
            }

            // Detect faces in the image
            var result = await DetectFacesAsync(imagePath);
            
            // Store the result in the database
            await StoreDetectionResultAsync(result, mediaId, imagePath);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing image for media: {MediaId}", mediaId);
            return null;
        }
    }

    private string ConvertMediaUrlToPath(string mediaUrl)
    {
        try
        {
            // Remove leading slash and convert to full path
            var relativePath = mediaUrl.TrimStart('/');
            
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

            foreach (var path in possiblePaths)
            {
                var normalizedPath = Path.GetFullPath(path);
                _logger.LogInformation("Trying path: {Path}", normalizedPath);
                
                if (File.Exists(normalizedPath))
                {
                    _logger.LogInformation("Found file at: {Path}", normalizedPath);
                    return normalizedPath;
                }
            }
            
            // If no file found, return the first path (build output) for error reporting
            var defaultPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", relativePath);
            _logger.LogWarning("Image file not found in any of the attempted paths. Media URL: {MediaUrl}", mediaUrl);
            return defaultPath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error converting media URL to path: {MediaUrl}", mediaUrl);
            return string.Empty;
        }
    }

    private async Task StoreDetectionResultAsync(FaceDetectionResult result, string mediaId, string imagePath)
    {
        try
        {
            // Set the media ID (extract the GUID part)
            // For now, we'll store it in ImagePath to avoid the database schema issue
            result.ImagePath = $"{imagePath}|{mediaId.Replace("umb://media/", "")}";
            result.ImageId = null; // Set to null to avoid the int conversion issue
            
            // Save to database
            _context.FaceDetections.Add(result);
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Stored detection result for media {MediaId}: {FaceCount} faces detected, ID: {DetectionId}", 
                mediaId, result.DetectedFaces.Count, result.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error storing detection result for media: {MediaId}", mediaId);
            throw;
        }
    }

    public void Dispose()
    {
        _faceCascade?.Dispose();
    }
} 