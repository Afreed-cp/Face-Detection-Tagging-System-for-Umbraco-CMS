using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Notifications;
using Microsoft.Extensions.Logging;

namespace Imagedetection.Compose
{
    public class FaceDetectionComponent : IComponent
    {
        private readonly ILogger<FaceDetectionComponent> _logger;

        public FaceDetectionComponent(ILogger<FaceDetectionComponent> logger)
        {
            _logger = logger;
        }

        public void Initialize()
        {
            _logger.LogInformation("Face Detection Component initialized");
        }

        public void Terminate()
        {
            _logger.LogInformation("Face Detection Component terminated");
        }
    }
} 