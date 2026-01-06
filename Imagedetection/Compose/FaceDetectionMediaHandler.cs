using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Models;
using Microsoft.Extensions.Logging;
using Imagedetection.Services;
using Umbraco.Cms.Core.Events;

namespace Imagedetection.Compose
{
    public class FaceDetectionMediaHandler : INotificationHandler<MediaSavedNotification>
    {
        private readonly ILogger<FaceDetectionMediaHandler> _logger;
        private readonly IMediaService _mediaService;
        private readonly IFaceDetectionService _faceDetectionService;
        private readonly IConfiguration _configuration;

        public FaceDetectionMediaHandler(
            ILogger<FaceDetectionMediaHandler> logger,
            IMediaService mediaService,
            IFaceDetectionService faceDetectionService,
            IConfiguration configuration)
        {
            _logger = logger;
            _mediaService = mediaService;
            _faceDetectionService = faceDetectionService;
            _configuration = configuration;
        }

        public void Handle(MediaSavedNotification notification)
        {
            try
            {
                // Check if auto-processing is enabled
                var enableAutoProcessing = _configuration.GetValue<bool>("FaceDetection:EnableAutoProcessing", false);
                if (!enableAutoProcessing)
                {
                    return;
                }

                foreach (var media in notification.SavedEntities)
                {
                    // Only process images
                    if (media.ContentType.Alias != "Image")
                    {
                        continue;
                    }

                    // Get the media URL - handle both string and JSON object formats
                    var mediaFileValue = media.GetValue("umbracoFile");
                    string? mediaUrl = null;
                    
                    if (mediaFileValue is string urlString)
                    {
                        mediaUrl = urlString;
                    }
                    else if (mediaFileValue != null)
                    {
                        // Try to parse as JSON object
                        try
                        {
                            var jsonString = mediaFileValue.ToString();
                            if (jsonString.Contains("\"src\""))
                            {
                                // Extract src from JSON like {"src":"/media/..."}
                                var startIndex = jsonString.IndexOf("\"src\":\"") + 7;
                                var endIndex = jsonString.IndexOf("\"", startIndex);
                                if (startIndex > 6 && endIndex > startIndex)
                                {
                                    mediaUrl = jsonString.Substring(startIndex, endIndex - startIndex);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Could not parse media URL from value: {MediaFileValue}", mediaFileValue);
                        }
                    }
                    
                    if (string.IsNullOrEmpty(mediaUrl))
                    {
                        _logger.LogWarning("No valid media URL found for media: {MediaId}", media.Id);
                        continue;
                    }

                    _logger.LogInformation("Auto-processing face detection for media: {MediaId} - {MediaName}", 
                        media.Id, media.Name);

                    // Process the image for face detection asynchronously
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await _faceDetectionService.ProcessImageAsync(media.Id.ToString(), mediaUrl, CancellationToken.None);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error in background face detection for media: {MediaId}", media.Id);
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in FaceDetectionMediaHandler");
            }
        }
    }
} 