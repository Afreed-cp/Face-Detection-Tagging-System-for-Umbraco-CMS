# Face Detection & Tagging System for Umbraco CMS - Implementation Plan

## Project Overview
Build a face detection and tagging system similar to Facebook's photo tagging feature for Umbraco CMS using OpenCV.NET for face detection and a custom web interface for tagging.

## Technology Stack
- **Backend**: .NET 6/7/8 (compatible with Umbraco 10+)
- **Face Detection**: OpenCvSharp4 (OpenCV for .NET)
- **Frontend**: HTML5 Canvas, JavaScript, Bootstrap
- **Database**: SQL Server (Umbraco's default)
- **Image Processing**: System.Drawing.Common or ImageSharp

## Project Structure
```
FaceDetectionSystem/
├── Controllers/
│   ├── FaceDetectionController.cs
│   └── FaceTaggingController.cs
├── Services/
│   ├── IFaceDetectionService.cs
│   ├── FaceDetectionService.cs
│   ├── IImageProcessingService.cs
│   └── ImageProcessingService.cs
├── Models/
│   ├── FaceDetectionResult.cs
│   ├── FaceTag.cs
│   └── TaggedImage.cs
├── Data/
│   ├── Migrations/
│   └── FaceTaggingDbContext.cs
├── wwwroot/
│   ├── js/
│   │   ├── face-tagging.js
│   │   ├── canvas-handler.js
│   │   ├── face-display.js
│   │   └── tooltip-manager.js
│   ├── css/
│   │   ├── face-tagging.css
│   │   └── face-display.css
│   └── images/
└── Views/
    ├── FaceTagging/
    │   ├── Index.cshtml
    │   └── TagImage.cshtml
    └── Partials/
        └── FaceTaggingWidget.cshtml
```

## Phase 1: Core Infrastructure Setup

### 1.1 NuGet Packages Installation
```xml
<PackageReference Include="OpenCvSharp4" Version="4.8.0.20230708" />
<PackageReference Include="OpenCvSharp4.runtime.win" Version="4.8.0.20230708" />
<PackageReference Include="System.Drawing.Common" Version="7.0.0" />
<PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="7.0.0" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="7.0.0" />
```

### 1.2 Database Schema Design
Create tables for storing face detection and tagging data:

**FaceDetections Table:**
- Id (Primary Key)
- ImagePath (string)
- ImageId (Umbraco Media Id)
- DetectionData (JSON - coordinates, confidence)
- CreatedDate
- ProcessedDate

**FaceTags Table:**
- Id (Primary Key)
- FaceDetectionId (Foreign Key)
- PersonName (string)
- BoundingBox (JSON - x, y, width, height)
- Confidence (decimal)
- TaggedBy (User Id)
- TaggedDate
- IsConfirmed (boolean)

**People Table:**
- Id (Primary Key)
- Name (string)
- Email (optional)
- CreatedDate
- TotalTags (int)

## Phase 2: Face Detection Service Implementation

### 2.1 Face Detection Service Interface
```csharp
public interface IFaceDetectionService
{
    Task<FaceDetectionResult> DetectFacesAsync(string imagePath);
    Task<FaceDetectionResult> DetectFacesAsync(Stream imageStream);
    Task<bool> ValidateImageAsync(string imagePath);
    Task<byte[]> DrawBoundingBoxesAsync(string imagePath, List<FaceRegion> faces);
}
```

### 2.2 Face Detection Service Implementation
Key methods to implement:
- Load OpenCV cascade classifier (haarcascade_frontalface_alt.xml)
- Process image for face detection
- Return bounding box coordinates and confidence scores
- Handle different image formats (JPEG, PNG, GIF)
- Resize images for optimal processing performance

### 2.3 Image Processing Service
```csharp
public interface IImageProcessingService
{
    Task<string> SaveProcessedImageAsync(byte[] imageData, string originalPath);
    Task<byte[]> ResizeImageAsync(byte[] imageData, int maxWidth, int maxHeight);
    Task<bool> IsValidImageAsync(byte[] imageData);
    Task<ImageMetadata> GetImageMetadataAsync(string imagePath);
}
```

## Phase 3: Web API Controllers

### 3.1 Face Detection Controller
**Endpoints:**
- `POST /api/facedetection/detect` - Process uploaded image
- `GET /api/facedetection/status/{jobId}` - Check processing status
- `GET /api/facedetection/results/{imageId}` - Get detection results

### 3.2 Face Tagging Controller
**Endpoints:**
- `POST /api/facetagging/tag` - Add person tag to detected face
- `PUT /api/facetagging/update/{tagId}` - Update existing tag
- `DELETE /api/facetagging/remove/{tagId}` - Remove tag
- `GET /api/facetagging/suggestions` - Get name suggestions
- `GET /api/facetagging/image/{imageId}` - Get all tags for image
- `GET /api/facetagging/public/{imageId}` - Get public tags for frontend display

### 3.3 Public Display Controller
**Endpoints:**
- `GET /api/display/tags/{imageId}` - Get face tags for public display
- `GET /api/display/bulk-tags` - Get tags for multiple images (batch load)
- `POST /api/display/tags/batch` - Get tags for array of image IDs

## Phase 4: Frontend Implementation

### 4.1 Image Canvas Interface
Create interactive canvas for:
- Displaying uploaded images
- Showing detected face bounding boxes
- Click-to-tag functionality
- Drag to adjust bounding box size
- Real-time tag preview

### 4.2 JavaScript Components
**face-tagging.js:**
- Canvas interaction handlers
- AJAX calls to backend APIs
- Tag management (add, edit, delete)
- Auto-complete for person names
- Keyboard shortcuts (ESC to cancel, Enter to save)
- Hover detection for tagged faces
- Name tooltip display system
- Click-to-edit existing tags

**canvas-handler.js:**
- Canvas drawing operations
- Coordinate calculations
- Zoom and pan functionality
- Touch support for mobile devices
- Mouse position tracking for hover detection
- Tooltip positioning and display

**face-display.js:** (New component)
- Load and display tagged images on page load
- Render invisible clickable areas over detected faces
- Handle mouse enter/leave events for tooltips
- Smooth tooltip animations and positioning
- Support for multiple images on same page

### 4.3 UI Components & Frontend Display System
- **Upload Interface**: Drag-and-drop or file picker
- **Processing Indicator**: Progress bar during face detection
- **Tagging Interface**: Click on faces to add tags
- **Tag Management Panel**: List of all tags with edit/delete options
- **People Directory**: Manage tagged people and their photos
- **Hover Name Display System**: Show tagged names on image hover
- **Public Image Display**: Load tagged images with invisible hover zones

### 4.4 Frontend Name Display Implementation

**HTML Structure for Public Display:**
```html
<div class="tagged-image-container" data-image-id="123">
  <img src="image.jpg" alt="Tagged Photo" class="tagged-image" />
  <div class="face-overlay-container">
    <!-- Dynamically generated hover zones -->
  </div>
  <div class="name-tooltip" style="display: none;"></div>
</div>
```

**JavaScript Hover System:**
- Load face tag data via AJAX on page load
- Create invisible div overlays positioned over each detected face
- Attach mouseenter/mouseleave events to show/hide name tooltips
- Position tooltips dynamically based on face location
- Handle multiple faces per image
- Responsive positioning for different screen sizes

**CSS for Hover Effects:**
```css
.face-overlay {
  position: absolute;
  cursor: pointer;
  transition: background-color 0.2s;
}
.face-overlay:hover {
  background-color: rgba(255, 255, 255, 0.1);
  border: 2px solid #007bff;
}
.name-tooltip {
  background: rgba(0, 0, 0, 0.8);
  color: white;
  padding: 5px 10px;
  border-radius: 4px;
  font-size: 14px;
  z-index: 1000;
}
```

## Phase 5: Umbraco Integration

### 5.1 Media Event Handlers
```csharp
public class MediaEventHandler : INotificationHandler<MediaSavedNotification>
{
    // Auto-trigger face detection when images are uploaded
    // Store results in custom database tables
    // Update Umbraco media with face detection metadata
}
```

### 5.2 Custom Property Editor (Future Plugin)
Create Umbraco property editor for:
- Face tagging interface in content/media section
- Display tagged images in content
- Search functionality for tagged people

### 5.3 Backoffice Dashboard
- View all processed images
- Bulk tag management
- Face detection statistics
- People directory management

## Phase 6: Configuration & Settings

### 6.1 Configuration Options
```json
{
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
}
```

### 6.2 Security Settings
- File upload restrictions
- User permissions for tagging
- Privacy settings for tagged people
- GDPR compliance options

## Phase 7: Testing Strategy

### 7.1 Unit Tests
- Face detection accuracy tests
- Image processing validation
- API endpoint testing
- Database operations testing

### 7.2 Integration Tests
- End-to-end tagging workflow
- Umbraco media integration
- File upload and processing
- Multi-user tagging scenarios

### 7.3 Performance Tests
- Large image processing
- Concurrent user testing
- Database query optimization
- Memory usage monitoring

## Phase 8: Deployment & Optimization

### 9.1 Public Image Display Implementation

**Core Requirements:**
- Load tagged images with face data on page load
- Create invisible hover zones over detected faces  
- Show name tooltips on hover with smooth animations
- Support multiple images per page
- Responsive design for different screen sizes
- Fast loading with minimal API calls

**Implementation Steps:**

1. **Page Load Integration:**
```javascript
// Auto-initialize on DOM ready
document.addEventListener('DOMContentLoaded', function() {
    const taggedImages = document.querySelectorAll('.tagged-image-container');
    taggedImages.forEach(container => {
        const imageId = container.dataset.imageId;
        loadFaceTagsForDisplay(imageId, container);
    });
});
```

2. **Face Tag Loading:**
```javascript
async function loadFaceTagsForDisplay(imageId, container) {
    try {
        const response = await fetch(`/api/display/tags/${imageId}`);
        const faceData = await response.json();
        createHoverZones(container, faceData);
    } catch (error) {
        console.error('Failed to load face tags:', error);
    }
}
```

3. **Hover Zone Creation:**
```javascript
function createHoverZones(container, faces) {
    const overlayContainer = container.querySelector('.face-overlay-container');
    const tooltip = container.querySelector('.name-tooltip');
    
    faces.forEach(face => {
        const overlay = createFaceOverlay(face);
        overlay.addEventListener('mouseenter', (e) => showTooltip(e, face.personName, tooltip));
        overlay.addEventListener('mouseleave', () => hideTooltip(tooltip));
        overlayContainer.appendChild(overlay);
    });
}
```

### 9.2 Tooltip Management System

**Features:**
- Smart positioning (avoid edge overflow)
- Fade in/out animations
- Multiple tooltip support
- Touch device compatibility
- Keyboard accessibility

**Tooltip Positioning Logic:**
```javascript
function positionTooltip(event, tooltip, faceBounds) {
    const rect = event.target.getBoundingClientRect();
    const tooltipRect = tooltip.getBoundingClientRect();
    
    // Default position above the face
    let top = rect.top - tooltipRect.height - 10;
    let left = rect.left + (rect.width / 2) - (tooltipRect.width / 2);
    
    // Adjust if tooltip goes off screen
    if (top < 0) top = rect.bottom + 10; // Show below instead
    if (left < 0) left = 10; // Move right
    if (left + tooltipRect.width > window.innerWidth) {
        left = window.innerWidth - tooltipRect.width - 10; // Move left
    }
    
    tooltip.style.top = top + 'px';
    tooltip.style.left = left + 'px';
}
```

### 9.3 Performance Optimizations

**Batch Loading:**
- Load multiple image tags in single API call
- Cache loaded data in sessionStorage
- Lazy load for images not in viewport
- Debounce hover events

**Memory Management:**
- Remove event listeners on page unload
- Reuse tooltip elements
- Throttle mousemove events
- Clean up overlay elements when not needed

### 9.4 Accessibility Features

**Keyboard Support:**
- Tab navigation through tagged faces
- Space/Enter to show tooltip
- Escape to hide tooltip
- Screen reader friendly alt text

**ARIA Labels:**
```html
<div class="face-overlay" 
     role="button" 
     tabindex="0"
     aria-label="Tagged person: John Doe"
     data-person-name="John Doe">
</div>
```

### 8.1 Performance Optimizations
- Image preprocessing pipeline
- Async processing with background jobs
- Caching for frequently accessed images
- CDN integration for processed images

### 8.2 Monitoring & Logging
- Face detection success rates
- Processing time metrics
- Error tracking and alerting
- User activity logging

## Implementation Timeline

### Week 1-2: Foundation
- Set up project structure
- Install and configure OpenCV
- Create database schema
- Implement basic face detection service

### Week 3-4: Core Features
- Build API controllers
- Implement image processing
- Create basic frontend interface
- Database integration

### Week 5-6: UI/UX & Display System
- Advanced canvas interactions
- Tag management interface
- Auto-complete functionality
- **Frontend hover name display system**
- **Public image display with tooltips**
- Mobile responsiveness

### Week 7-8: Integration & Polish
- Umbraco media event handlers
- Backoffice integration
- **Tooltip positioning and animations**
- Testing and bug fixes
- Performance optimization

## Technical Considerations

### Face Detection Accuracy
- Use multiple cascade classifiers for better detection
- Implement face recognition for automatic tagging suggestions
- Consider ML.NET integration for advanced features

### Scalability
- Background job processing for large images
- Queue system for batch processing
- Image thumbnail generation
- Database indexing strategy

### Browser Compatibility
- HTML5 Canvas support requirements
- Progressive enhancement approach
- Fallback for older browsers
- Touch device optimization

### Security & Privacy
- Secure file upload validation
- User permission system
- Tag privacy settings
- Data retention policies

## Future Enhancements
- Face recognition for auto-tagging
- Bulk import and processing
- Social media integration
- Mobile app development
- AI-powered tag suggestions
- Export functionality (CSV, JSON)

## Success Metrics
- Face detection accuracy > 85%
- Processing time < 5 seconds per image
- User adoption rate
- Tag completion rate
- System uptime and reliability

This plan provides a comprehensive roadmap for implementing a robust face detection and tagging system that integrates seamlessly with Umbraco CMS while maintaining flexibility for future enhancements.