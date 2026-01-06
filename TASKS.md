# Face Detection & Tagging System for Umbraco CMS — Task Breakdown

## Phase 1: Core Infrastructure & Environment Setup

- [x] **Project Initialization**
  - [x] Create solution and main project structure as per requirement.
  - [x] Add `.gitignore`, `README.md`, and initial documentation.

- [x] **NuGet & NPM Packages**
  - [x] Install backend packages:
    - `OpenCvSharp4`, `OpenCvSharp4.runtime.win`
    - `SixLabors.ImageSharp` (prefer ImageSharp for .NET 6+)
    - `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Tools`, `Microsoft.EntityFrameworkCore.Design`
  - [ ] Install frontend packages (if using custom JS build):
    - `npm install` (for Umbraco extension/client)
    - `npm install -D @umbraco-cms/backoffice` (for backoffice integration)

- [x] **Database Schema**
  - [x] Design and implement tables for FaceDetections, FaceTags, People.
  - [x] Create `FaceTaggingDbContext` with proper entity configurations.
  - [x] Add DbContext and entity models using EF Core best practices.
  - [ ] Scaffold initial migrations:
    - `dotnet ef migrations add InitialCreate`
    - `dotnet ef database update`

- [x] **Configuration**
  - [x] Add face detection settings to `appsettings.json`.
  - [x] Configure connection strings and EF Core in `Program.cs`:
    ```csharp
    services.AddDbContext<FaceTaggingDbContext>(options =>
        options.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));
    ```

---

## Phase 2: Face Detection & Image Processing Services

- [x] **Face Detection Service**
  - [x] Implement `IFaceDetectionService` interface.
  - [x] Use OpenCvSharp to load Haar cascade and detect faces.
  - [x] Return bounding box coordinates and confidence scores.
  - [x] Support image formats: JPEG, PNG, GIF.
  - [x] Optimize image size for processing.
  - [x] Implement `DrawBoundingBoxesAsync` for preview generation.

- [x] **Image Processing Service**
  - [x] Implement `IImageProcessingService` interface.
  - [x] Use ImageSharp for image resizing, validation, and metadata extraction.
  - [x] Save processed images and return paths/metadata.
  - [x] Implement image format conversion and validation.

- [x] **Resource Management**
  - [x] Use `using` statements for OpenCvSharp resource cleanup.
  - [x] Implement proper disposal patterns for Mat objects.

---

## Phase 3: Web API Controllers

- [x] **FaceDetectionController**
  - [x] `POST /api/facedetection/detect` — Accept image upload, trigger detection.
  - [x] `GET /api/facedetection/status/{jobId}` — Return processing status.
  - [x] `GET /api/facedetection/results/{imageId}` — Return detection results.
  - [x] `GET /api/facedetection/preview/{id}` — Get image with bounding boxes.

- [x] **FaceTaggingController**
  - [x] `POST /api/facetagging/tag` — Add tag to detected face.
  - [x] `PUT /api/facetagging/update/{tagId}` — Update tag.
  - [x] `DELETE /api/facetagging/remove/{tagId}` — Remove tag.
  - [x] `GET /api/facetagging/suggestions` — Name suggestions.
  - [x] `GET /api/facetagging/image/{imageId}` — All tags for image.
  - [x] `GET /api/facetagging/public/{imageId}` — Public tags for frontend.

- [ ] **DisplayController**
  - [ ] `GET /api/display/tags/{imageId}` — Public face tags.
  - [ ] `GET /api/display/bulk-tags` — Batch load tags.
  - [ ] `POST /api/display/tags/batch` — Tags for array of image IDs.

- [ ] **API Security**
  - [ ] Implement authentication/authorization for sensitive endpoints.
  - [ ] Validate and sanitize all inputs.

---

## Phase 4: Frontend Implementation

- [x] **Basic Testing Interface**
  - [x] Create HTML5 Canvas interface for image display and face bounding boxes.
  - [x] Implement click-to-tag functionality with real-time preview.
  - [x] Add drag-and-drop file upload interface.
  - [x] Create basic testing page at `/face-detection.html`.

- [x] **JavaScript Components (Basic)**
  - [x] Implement AJAX calls to backend APIs.
  - [x] Add tag management functionality.
  - [x] Create face box visualization and interaction.
  - [x] Add error handling and user feedback.

- [x] **UI/UX (Basic)**
  - [x] Upload interface (drag-and-drop/file picker).
  - [x] Processing indicator and status updates.
  - [x] Basic tag input and management.
  - [x] Responsive design for testing interface.

- [ ] **Advanced Frontend Features**
  - [ ] `face-tagging.js`: Advanced canvas interaction, autocomplete.
  - [ ] `canvas-handler.js`: Drawing, coordinate calculations, zoom/pan, touch support.
  - [ ] `face-display.js`: Load/display tagged images, hover zones, tooltips.
  - [ ] `tooltip-manager.js`: Smart positioning, fade animations, ARIA support.
  - [ ] Advanced accessibility features.

---


## Phase 6: Configuration, Security & Settings

- [x] **App Configuration**
  - [x] Add and document all relevant settings in `appsettings.json` (face detection, timeouts, formats, etc).
  - [x] Configure database connection strings.
  - [x] Add face detection parameters and supported formats.
  - [ ] Expose configuration via Umbraco dashboard if needed.

- [ ] **Security**
  - [ ] Restrict file uploads by type/size.
  - [ ] Enforce user permissions for tagging and management.
  - [ ] Implement privacy and GDPR compliance options.

---

## Phase 7: Testing & Quality Assurance

- [ ] **Unit Tests**
  - [ ] Test face detection accuracy and error handling.
  - [ ] Validate image processing and API endpoints.
  - [ ] Test database operations and migrations.

- [ ] **Integration & E2E Tests**
  - [ ] Test full tagging workflow and Umbraco integration.
  - [ ] Use Playwright or similar for frontend E2E tests.

- [ ] **Performance & Load Testing**
  - [ ] Test large image processing and concurrent users.
  - [ ] Monitor memory usage and optimize queries.

---

## Phase 8: Deployment, Monitoring & Optimization

- [ ] **Deployment**
  - [ ] Prepare production build and deployment scripts.
  - [ ] Configure CDN for processed images if needed.

- [ ] **Monitoring**
  - [ ] Add logging for detection, errors, and user actions.
  - [ ] Track performance metrics and success rates.

- [ ] **Optimization**
  - [ ] Implement caching for frequent queries and images.
  - [ ] Optimize image processing pipeline and background jobs.

---

## References & Best Practices

- **OpenCvSharp**: Use `ResourcesTracker` for resource management, see [OpenCvSharp Docs](https://github.com/shimat/opencvsharp)
- **Entity Framework Core**: Use migrations, DI, and best practices for DbContext, see [EF Core Docs](https://learn.microsoft.com/en-us/ef/core/)
- **ImageSharp**: Prefer for modern .NET image processing, see [ImageSharp Docs](https://docs.sixlabors.com/)
- **Umbraco CMS**: For backoffice and dashboard integration, see [Umbraco Docs](https://docs.umbraco.com/)

---

## Onboarding Checklist

- [x] Clone repo and install all dependencies (NuGet, NPM)
- [x] Set up local SQL Server and configure connection string
- [x] Download Haar cascade file: `haarcascade_frontalface_alt.xml`
- [x] Run initial migrations and seed data:
  - [x] Created tables manually in existing Umbraco database
  - [x] FaceDetections, People, and FaceTags tables created successfully
- [x] Start backend and frontend (Umbraco) servers
- [x] Test basic functionality at `/face-detection.html`
- [ ] Review code style and contribution guidelines

## Implementation Status Summary

### ✅ Completed (Phases 1-3 + Basic Phase 4)
- **Core Infrastructure**: Project setup, dependencies, database schema
- **Face Detection Services**: OpenCV integration, image processing
- **API Controllers**: Complete REST API for detection and tagging
- **Basic Frontend**: Testing interface with drag-drop upload and tagging
- **Configuration**: Database and face detection settings

### 🔄 Next Steps (Phases 4-8)
- **Advanced Frontend**: Enhanced UI components and accessibility
- **Umbraco Integration**: Media event handlers and backoffice dashboards
- **Security & Testing**: Authentication, validation, and comprehensive testing
- **Deployment**: Production optimization and monitoring

---

*This file is auto-generated from requirements and latest documentation. Update as the project evolves.* 