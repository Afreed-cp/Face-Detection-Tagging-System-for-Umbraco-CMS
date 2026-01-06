# Face Detection & Tagging System for Umbraco CMS

A comprehensive face detection and tagging system built for Umbraco CMS using .NET 8, OpenCV, and Entity Framework Core.

## Features

- **Face Detection**: Automatic face detection using OpenCV Haar Cascade Classifier
- **Image Processing**: Image validation, resizing, and format conversion using ImageSharp
- **Face Tagging**: Interactive tagging system with person management
- **API Endpoints**: RESTful API for face detection and tagging operations
- **Database Storage**: Entity Framework Core with SQL Server
- **Web Interface**: Simple HTML/JavaScript interface for testing

## Prerequisites

- .NET 8 SDK
- SQL Server (LocalDB, SQL Server Express, or SQL Server)
- Visual Studio 2022 or VS Code

## Setup Instructions

### 1. Clone and Build

```bash
git clone <repository-url>
cd Imagedetection
dotnet restore
dotnet build
```

### 2. Database Setup

1. **Update Connection String**: Modify the connection string in `appsettings.json`:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=Imagedetection;Trusted_Connection=true;MultipleActiveResultSets=true"
   }
   ```

2. **Create Database and Run Migrations**:
   ```bash
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```

### 3. OpenCV Setup

1. **Download Haar Cascade File**: Download the Haar cascade classifier file:
   ```bash
   # Create the file in the project root
   curl -o haarcascade_frontalface_alt.xml https://raw.githubusercontent.com/opencv/opencv/master/data/haarcascades/haarcascade_frontalface_alt.xml
   ```

2. **Copy to Output Directory**: Ensure the file is copied to the output directory by adding to your `.csproj`:
   ```xml
   <ItemGroup>
     <None Include="haarcascade_frontalface_alt.xml">
       <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
     </None>
   </ItemGroup>
   ```

### 4. Run the Application

```bash
dotnet run
```

The application will be available at:
- **Umbraco Backoffice**: `https://localhost:5001/umbraco`
- **Face Detection Test Page**: `https://localhost:5001/face-detection.html`

## API Endpoints

### Face Detection

- `POST /api/facedetection/detect` - Upload image for face detection
- `GET /api/facedetection/status/{id}` - Get detection status
- `GET /api/facedetection/results/{id}` - Get detection results
- `GET /api/facedetection/preview/{id}` - Get image with bounding boxes

### Face Tagging

- `POST /api/facetagging/tag` - Add tag to detected face
- `PUT /api/facetagging/update/{id}` - Update existing tag
- `DELETE /api/facetagging/remove/{id}` - Remove tag
- `GET /api/facetagging/suggestions` - Get name suggestions
- `GET /api/facetagging/image/{imageId}` - Get all tags for image
- `GET /api/facetagging/public/{imageId}` - Get public tags for frontend

## Configuration

The face detection settings can be configured in `appsettings.json`:

```json
"FaceDetection": {
  "MinFaceSize": 30,
  "MaxFaceSize": 300,
  "ScaleFactor": 1.1,
  "MinNeighbors": 3,
  "ProcessingTimeout": 30000,
  "SupportedFormats": ["jpg", "jpeg", "png", "gif"],
  "MaxImageSize": 5242880,
  "EnableAutoProcessing": true
}
```

## Project Structure

```
Imagedetection/
├── Controllers/
│   ├── FaceDetectionController.cs
│   └── FaceTaggingController.cs
├── Data/
│   └── FaceTaggingDbContext.cs
├── Models/
│   └── FaceDetectionResult.cs
├── Services/
│   ├── IFaceDetectionService.cs
│   ├── FaceDetectionService.cs
│   ├── IImageProcessingService.cs
│   └── ImageProcessingService.cs
├── wwwroot/
│   └── face-detection.html
└── Program.cs
```

## Testing

1. **Start the application**
2. **Navigate to** `https://localhost:5001/face-detection.html`
3. **Upload an image** with faces
4. **Wait for detection** to complete
5. **Click on detected faces** to add tags

## Troubleshooting

### Common Issues

1. **OpenCV Runtime Error**: Ensure OpenCV runtime packages are installed:
   ```bash
   dotnet add package OpenCvSharp4.runtime.win
   ```

2. **Haar Cascade File Missing**: Download the cascade file and ensure it's in the output directory.

3. **Database Connection**: Verify your connection string and ensure SQL Server is running.

4. **Image Processing Errors**: Check that ImageSharp packages are properly installed.

### Logs

Check the application logs for detailed error information. The system uses structured logging with Serilog.

## Development

### Adding New Features

1. **Face Recognition**: Integrate with ML.NET or external APIs for face recognition
2. **Batch Processing**: Add background job processing for multiple images
3. **Advanced UI**: Create a more sophisticated frontend with React/Angular
4. **Umbraco Integration**: Add property editors and backoffice dashboards

### Code Style

- Follow C# coding conventions
- Use async/await for all I/O operations
- Implement proper error handling and logging
- Write unit tests for business logic

## License

This project is licensed under the MIT License.

## Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests
5. Submit a pull request

## Support

For issues and questions:
1. Check the troubleshooting section
2. Review the logs
3. Create an issue in the repository 