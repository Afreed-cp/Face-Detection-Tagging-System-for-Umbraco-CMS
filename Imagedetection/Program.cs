using Microsoft.EntityFrameworkCore;
using Imagedetection.Data;
using Imagedetection.Services;
using System.Text.Json;
using System.Text.Json.Serialization;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Configure JSON serialization to handle circular references
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    options.SerializerOptions.MaxDepth = 64;
});

// Add Entity Framework and DbContext
builder.Services.AddDbContext<Imagedetection.Data.FaceTaggingDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("umbracoDbDSN")));

// Add Face Detection Services
builder.Services.AddScoped<Imagedetection.Services.IFaceDetectionService, Imagedetection.Services.FaceDetectionService>();
builder.Services.AddScoped<Imagedetection.Services.IImageProcessingService, Imagedetection.Services.ImageProcessingService>();
builder.Services.AddScoped<Imagedetection.Services.IFaceThumbnailService, Imagedetection.Services.FaceThumbnailService>();
builder.Services.AddScoped<Imagedetection.Services.IFaceRecognitionService, Imagedetection.Services.FaceRecognitionService>();

builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddDeliveryApi()
    .AddComposers()
    .Build();

WebApplication app = builder.Build();

await app.BootUmbracoAsync();

app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
        u.UseWebsite();
    })
    .WithEndpoints(u =>
    {
        u.UseInstallerEndpoints();
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });

await app.RunAsync();
