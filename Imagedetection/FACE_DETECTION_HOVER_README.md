# Face Detection Hover Functionality

This feature adds hover effects to images in Umbraco templates to display the names of people when hovering over detected faces.

## Overview

When users hover over images that have been processed through the face detection system, tooltips will appear showing the names of people detected in those images. The system integrates with your existing Umbraco face detection backoffice package.

## Features

- **Hover Detection**: Automatically detects when the mouse is over a face region
- **Tooltip Display**: Shows person names in elegant tooltips
- **Caching**: Face data is cached for 5 minutes to improve performance
- **Mobile Support**: Touch events for mobile devices
- **Responsive Design**: Works on all screen sizes
- **Accessibility**: High contrast mode support and keyboard navigation

## How It Works

1. **Image Processing**: Images are processed through the Umbraco backoffice face detection system
2. **API Integration**: When hovering, the system calls `/api/facetagging/public/media/{mediaUdi}` to fetch face data
3. **Hover Detection**: JavaScript calculates mouse position and checks if it's over any face regions
4. **Tooltip Display**: If hovering over a face, a tooltip appears with the person's name(s)
5. **Caching**: Face data is cached to reduce API calls and improve performance

## Installation

The functionality is already integrated into your Umbraco templates. The following files have been created/modified:

### New Files Created:
- `/wwwroot/css/face-detection.css` - Styling for hover effects
- `/wwwroot/js/face-detection-display.js` - JavaScript functionality
- `/wwwroot/face-detection-demo.html` - Demo page for testing

### Modified Templates:
- `Views/Partials/blocklist/Components/imageRow.cshtml` - Single image display
- `Views/Partials/blocklist/Components/imageCarouselRow.cshtml` - Image carousel display

### New API Endpoint:
- `GET /api/facetagging/public/media/{mediaUdi}` - Returns face data for a specific media item

## Usage

### For Content Editors

1. **Process Images**: Use the face detection feature in the Umbraco backoffice to detect and tag faces in images
2. **Add Images to Content**: Add images to your content using the Image Row or Image Carousel Row components
3. **Publish Content**: The hover functionality will automatically work on published content

### For Developers

#### Adding to Custom Templates

To add face detection hover functionality to custom templates:

```html
<div class="face-detection-container" 
     data-media-udi="@image.Key" 
     data-image-url="@image.Url()">
    <img src="@image.Url()" alt="@image.Content.GetAltText()" class="face-detection-image">
    <div class="face-overlay"></div>
    <div class="face-tooltip" style="display: none;"></div>
</div>

<link rel="stylesheet" href="/css/face-detection.css">
<script src="/js/face-detection-display.js"></script>
```

#### Required Attributes

- `data-media-udi`: The Umbraco media UDI (e.g., `umb://media/1234567890abcdef1234567890abcdef`)
- `data-image-url`: The image URL (optional, for debugging)

#### Required CSS Classes

- `face-detection-container`: Main container
- `face-detection-image`: The image element
- `face-overlay`: Overlay for face regions (optional)
- `face-tooltip`: Tooltip element

#### JavaScript API

The system exposes a global API for manual control:

```javascript
// Refresh face detection for new content
window.initializeFaceDetection();

// Clear the cache
window.faceDetectionDisplay.clearCache();

// Access the main class
window.FaceDetectionDisplay
```

## Configuration

You can modify the configuration in `/wwwroot/js/face-detection-display.js`:

```javascript
const config = {
    apiEndpoint: '/api/facetagging/public/media/',
    tooltipDelay: 200,
    cacheTimeout: 5 * 60 * 1000, // 5 minutes
    enableHighlights: true
};
```

## Testing

### Demo Page

Visit `/face-detection-demo.html` to test the functionality with sample images.

### Manual Testing

1. **Process Images**: Go to Umbraco backoffice → Media → Select an image → Face Detection tab → Detect faces and tag people
2. **Add to Content**: Add the processed image to a page using Image Row or Image Carousel Row
3. **Test Hover**: Publish the page and hover over the faces in the image

## Troubleshooting

### No Tooltips Appearing

1. **Check API Response**: Open browser dev tools → Network tab → Look for calls to `/api/facetagging/public/media/{udi}`
2. **Verify Face Data**: Ensure the image has been processed and faces have been tagged in the backoffice
3. **Check Console**: Look for JavaScript errors in the browser console

### Tooltips Appearing in Wrong Position

1. **Image Loading**: Ensure images are fully loaded before hovering
2. **CSS Conflicts**: Check for CSS conflicts with other styles
3. **Responsive Issues**: Test on different screen sizes

### Performance Issues

1. **Cache**: The system caches face data for 5 minutes by default
2. **API Calls**: Check network tab to ensure API calls are not being repeated unnecessarily
3. **Image Size**: Large images may cause performance issues

## Browser Support

- Chrome 60+
- Firefox 55+
- Safari 12+
- Edge 79+
- Mobile browsers (iOS Safari, Chrome Mobile)

## Accessibility

- **High Contrast Mode**: Automatically adapts to system high contrast settings
- **Keyboard Navigation**: Tooltips can be triggered with keyboard focus
- **Screen Readers**: Tooltips are properly announced to screen readers
- **Touch Support**: Works with touch devices

## Customization

### Styling

Modify `/wwwroot/css/face-detection.css` to customize:

- Tooltip appearance
- Animation timing
- Colors and fonts
- Responsive breakpoints

### Behavior

Modify `/wwwroot/js/face-detection-display.js` to customize:

- API endpoint
- Caching behavior
- Tooltip positioning
- Touch sensitivity

## API Reference

### GET /api/facetagging/public/media/{mediaUdi}

Returns face data for a specific media item.

**Response Format:**
```json
[
  {
    "X": 100,
    "Y": 150,
    "Width": 80,
    "Height": 80,
    "Tags": [
      {
        "PersonName": "John Doe",
        "Confidence": 0.95
      }
    ]
  }
]
```

**Parameters:**
- `mediaUdi` (string): The Umbraco media UDI

**Response Codes:**
- `200 OK`: Face data returned successfully
- `404 Not Found`: No face data found for the media item
- `500 Internal Server Error`: Server error

## Support

For issues or questions:

1. Check the browser console for JavaScript errors
2. Verify the API endpoint is accessible
3. Ensure face detection data exists in the database
4. Test with the demo page first

## Future Enhancements

- Face region highlighting on hover
- Click-to-zoom functionality
- Batch loading for multiple images
- Custom tooltip templates
- Integration with social media platforms 