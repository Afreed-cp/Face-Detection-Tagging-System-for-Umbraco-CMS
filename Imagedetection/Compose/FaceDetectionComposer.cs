using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Notifications;
using Imagedetection.Compose;
using Imagedetection.Services;
using Imagedetection.Controllers;
using Imagedetection.Trees;

namespace Imagedetection.Compose
{
    public class FaceDetectionComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            // Register the component
            builder.Components().Append<FaceDetectionComponent>();
            
            // Register notification handlers for media events
            builder.AddNotificationHandler<MediaSavedNotification, FaceDetectionMediaHandler>();
            
            // Register services
            builder.Services.AddScoped<IFaceDetectionService, FaceDetectionService>();
            builder.Services.AddScoped<IFaceRecognitionService, FaceRecognitionService>();
            builder.Services.AddScoped<IFaceThumbnailService, FaceThumbnailService>();
            builder.Services.AddScoped<IImageProcessingService, ImageProcessingService>();
            
            // Register controllers
            builder.Services.AddControllers().AddApplicationPart(typeof(FaceDetectionBackofficeController).Assembly);
            
            // Ensure controller is discovered
            builder.Services.AddMvc().AddApplicationPart(typeof(FaceDetectionBackofficeController).Assembly);
            
            // Register tree controllers
            builder.Services.AddControllers().AddApplicationPart(typeof(PeopleTreeController).Assembly);
        }
    }
} 