/**
 * Face Detection Display JavaScript
 * Handles hover effects and tooltips for face detection in images
 * Includes keyboard accessibility for screen readers and keyboard navigation
 */
(function() {
    'use strict';
    
    // Cache for face data to avoid repeated API calls
    const faceDataCache = new Map();
    
    // Configuration
    const config = {
        apiEndpoint: '/api/facetagging/public/media/',
        tooltipDelay: 200,
        cacheTimeout: 5 * 60 * 1000, // 5 minutes
        enableHighlights: true,
        keyboardNavigation: true
    };
    
    class FaceDetectionDisplay {
        constructor() {
            this.containers = [];
            this.currentFocusIndex = -1;
            this.init();
        }
        
        init() {
            this.findContainers();
            this.attachEventListeners();
            this.setupAccessibility();
        }
        
        findContainers() {
            this.containers = document.querySelectorAll('.face-detection-container');
        }
        
        setupAccessibility() {
            this.containers.forEach((container, index) => {
                const image = container.querySelector('.face-detection-image');
                if (!image) return;
                
                // Make container focusable
                container.setAttribute('tabindex', '0');
                container.setAttribute('role', 'button');
                container.setAttribute('aria-label', 'Image with face detection - press Enter or Space to view detected faces');
                
                // Add data attribute for tracking
                container.setAttribute('data-container-index', index);
                
                // Add focus indicator styles
                container.classList.add('face-detection-focusable');
            });
        }
        
        attachEventListeners() {
            this.containers.forEach(container => {
                const mediaUdi = container.dataset.mediaUdi;
                if (!mediaUdi) return;
                
                const tooltip = container.querySelector('.face-tooltip');
                const image = container.querySelector('.face-detection-image');
                
                if (!tooltip || !image) return;
                
                let faceData = null;
                let isLoading = false;
                let tooltipTimeout = null;
                
                // Mouse enter event
                container.addEventListener('mouseenter', async (e) => {
                    if (isLoading) return;
                    
                    // Check cache first
                    if (faceDataCache.has(mediaUdi)) {
                        const cached = faceDataCache.get(mediaUdi);
                        if (Date.now() - cached.timestamp < config.cacheTimeout) {
                            faceData = cached.data;
                            this.checkAndShowTooltip(e, faceData, tooltip, image, container);
                            return;
                        } else {
                            faceDataCache.delete(mediaUdi);
                        }
                    }
                    
                    isLoading = true;
                    
                    try {
                        const response = await fetch(config.apiEndpoint + mediaUdi);
                        if (response.ok) {
                            faceData = await response.json();
                            faceDataCache.set(mediaUdi, {
                                data: faceData,
                                timestamp: Date.now()
                            });
                            
                            if (faceData && faceData.length > 0) {
                                this.checkAndShowTooltip(e, faceData, tooltip, image, container);
                            }
                        } else if (response.status === 404) {
                            // Cache empty result to avoid repeated 404 calls
                            faceDataCache.set(mediaUdi, {
                                data: [],
                                timestamp: Date.now()
                            });
                        }
                    } catch (error) {
                        // Silent error handling
                    } finally {
                        isLoading = false;
                    }
                });
                
                // Mouse move event
                container.addEventListener('mousemove', (e) => {
                    if (!faceData) return;
                    
                    // Clear existing timeout
                    if (tooltipTimeout) {
                        clearTimeout(tooltipTimeout);
                    }
                    
                    // Add small delay to prevent flickering
                    tooltipTimeout = setTimeout(() => {
                        this.checkAndShowTooltip(e, faceData, tooltip, image, container);
                    }, 50);
                });
                
                // Mouse leave event
                container.addEventListener('mouseleave', () => {
                    if (tooltipTimeout) {
                        clearTimeout(tooltipTimeout);
                    }
                    this.hideTooltip(tooltip);
                });
                
                // Touch events for mobile
                container.addEventListener('touchstart', (e) => {
                    e.preventDefault();
                    const touch = e.touches[0];
                    const mouseEvent = new MouseEvent('mouseenter', {
                        clientX: touch.clientX,
                        clientY: touch.clientY
                    });
                    container.dispatchEvent(mouseEvent);
                });
                
                container.addEventListener('touchmove', (e) => {
                    e.preventDefault();
                    const touch = e.touches[0];
                    const mouseEvent = new MouseEvent('mousemove', {
                        clientX: touch.clientX,
                        clientY: touch.clientY
                    });
                    container.dispatchEvent(mouseEvent);
                });
                
                container.addEventListener('touchend', () => {
                    this.hideTooltip(tooltip);
                });
                
                // Keyboard accessibility events
                container.addEventListener('focus', async (e) => {
                    if (isLoading) return;
                    
                    // Check cache first
                    if (faceDataCache.has(mediaUdi)) {
                        const cached = faceDataCache.get(mediaUdi);
                        if (Date.now() - cached.timestamp < config.cacheTimeout) {
                            faceData = cached.data;
                            this.showAllFacesForKeyboard(faceData, tooltip, image, container);
                            return;
                        } else {
                            faceDataCache.delete(mediaUdi);
                        }
                    }
                    
                    isLoading = true;
                    
                    try {
                        const response = await fetch(config.apiEndpoint + mediaUdi);
                        if (response.ok) {
                            faceData = await response.json();
                            faceDataCache.set(mediaUdi, {
                                data: faceData,
                                timestamp: Date.now()
                            });
                            
                            if (faceData && faceData.length > 0) {
                                this.showAllFacesForKeyboard(faceData, tooltip, image, container);
                            } else {
                                this.updateAriaLabel(container, 'No faces detected in this image');
                            }
                        } else if (response.status === 404) {
                            // Cache empty result to avoid repeated 404 calls
                            faceDataCache.set(mediaUdi, {
                                data: [],
                                timestamp: Date.now()
                            });
                            this.updateAriaLabel(container, 'No faces detected in this image');
                        }
                    } catch (error) {
                        this.updateAriaLabel(container, 'Error loading face detection data');
                    } finally {
                        isLoading = false;
                    }
                });
                
                container.addEventListener('blur', () => {
                    this.hideTooltip(tooltip);
                    this.hideAllFaceHighlights(container);
                });
                
                container.addEventListener('keydown', (e) => {
                    switch (e.key) {
                        case 'Enter':
                        case ' ':
                            e.preventDefault();
                            this.toggleFaceDetails(container, faceData, tooltip, image);
                            break;
                        case 'ArrowRight':
                            e.preventDefault();
                            this.navigateToNextFace(container, faceData, tooltip, image);
                            break;
                        case 'ArrowLeft':
                            e.preventDefault();
                            this.navigateToPreviousFace(container, faceData, tooltip, image);
                            break;
                        case 'Escape':
                            e.preventDefault();
                            this.hideTooltip(tooltip);
                            this.hideAllFaceHighlights(container);
                            break;
                    }
                });
            });
        }
        
        showAllFacesForKeyboard(faceData, tooltip, image, container) {
            if (!faceData || faceData.length === 0) {
                this.updateAriaLabel(container, 'No faces detected in this image');
                return;
            }
            
            // Collect all names from all faces
            const allNames = [];
            faceData.forEach(face => {
                const tags = face.Tags || face.tags;
                if (tags && tags.length > 0) {
                    const names = tags.map(tag => tag.PersonName || tag.personName);
                    allNames.push(...names);
                }
            });
            
            if (allNames.length > 0) {
                const uniqueNames = [...new Set(allNames)];
                const namesText = uniqueNames.join(', ');
                tooltip.textContent = `Detected faces: ${namesText}`;
                this.showTooltipForKeyboard(tooltip, container);
                this.updateAriaLabel(container, `Image with ${faceData.length} detected face(s): ${namesText}. Use arrow keys to navigate between faces, Enter to toggle details.`);
                
                // Show all face highlights
                if (config.enableHighlights) {
                    this.showAllFaceHighlights(faceData, image, container);
                }
            } else {
                this.updateAriaLabel(container, 'Faces detected but not tagged');
            }
        }
        
        toggleFaceDetails(container, faceData, tooltip, image) {
            if (!faceData || faceData.length === 0) return;
            
            const currentIndex = parseInt(container.getAttribute('data-current-face-index') || '0');
            const face = faceData[currentIndex];
            
            if (face) {
                const tags = face.Tags || face.tags;
                if (tags && tags.length > 0) {
                    const names = tags.map(tag => tag.PersonName || tag.personName).join(', ');
                    tooltip.textContent = `Face ${currentIndex + 1} of ${faceData.length}: ${names}`;
                    this.showTooltipForKeyboard(tooltip, container);
                    
                    // Highlight specific face
                    if (config.enableHighlights) {
                        this.hideAllFaceHighlights(container);
                        this.showFaceHighlight(face, image, container);
                    }
                }
            }
        }
        
        navigateToNextFace(container, faceData, tooltip, image) {
            if (!faceData || faceData.length === 0) return;
            
            let currentIndex = parseInt(container.getAttribute('data-current-face-index') || '0');
            currentIndex = (currentIndex + 1) % faceData.length;
            container.setAttribute('data-current-face-index', currentIndex.toString());
            
            const face = faceData[currentIndex];
            if (face) {
                const tags = face.Tags || face.tags;
                if (tags && tags.length > 0) {
                    const names = tags.map(tag => tag.PersonName || tag.personName).join(', ');
                    tooltip.textContent = `Face ${currentIndex + 1} of ${faceData.length}: ${names}`;
                    this.showTooltipForKeyboard(tooltip, container);
                    
                    // Highlight specific face
                    if (config.enableHighlights) {
                        this.hideAllFaceHighlights(container);
                        this.showFaceHighlight(face, image, container);
                    }
                }
            }
        }
        
        navigateToPreviousFace(container, faceData, tooltip, image) {
            if (!faceData || faceData.length === 0) return;
            
            let currentIndex = parseInt(container.getAttribute('data-current-face-index') || '0');
            currentIndex = currentIndex === 0 ? faceData.length - 1 : currentIndex - 1;
            container.setAttribute('data-current-face-index', currentIndex.toString());
            
            const face = faceData[currentIndex];
            if (face) {
                const tags = face.Tags || face.tags;
                if (tags && tags.length > 0) {
                    const names = tags.map(tag => tag.PersonName || tag.personName).join(', ');
                    tooltip.textContent = `Face ${currentIndex + 1} of ${faceData.length}: ${names}`;
                    this.showTooltipForKeyboard(tooltip, container);
                    
                    // Highlight specific face
                    if (config.enableHighlights) {
                        this.hideAllFaceHighlights(container);
                        this.showFaceHighlight(face, image, container);
                    }
                }
            }
        }
        
        showTooltipForKeyboard(tooltip, container) {
            const containerRect = container.getBoundingClientRect();
            
            // Position tooltip at the top center of the container
            tooltip.style.left = '50%';
            tooltip.style.top = '-10px';
            tooltip.style.transform = 'translateX(-50%)';
            tooltip.style.display = 'block';
            
            // Trigger reflow for transition
            tooltip.offsetHeight;
            tooltip.classList.add('show');
        }
        
        updateAriaLabel(container, text) {
            container.setAttribute('aria-label', text);
        }
        
        showAllFaceHighlights(faceData, image, container) {
            faceData.forEach(face => {
                this.showFaceHighlight(face, image, container);
            });
        }
        
        hideAllFaceHighlights(container) {
            const highlights = container.querySelectorAll('.face-region-highlight');
            highlights.forEach(highlight => {
                highlight.classList.remove('active');
            });
        }
        
        checkAndShowTooltip(e, faceData, tooltip, image, container) {
            if (!faceData || faceData.length === 0) return;
            
            const rect = image.getBoundingClientRect();
            const x = e.clientX - rect.left;
            const y = e.clientY - rect.top;
            
            // Check if mouse is over any face region
            const face = faceData.find(f => {
                // Handle both uppercase and lowercase property names
                const faceX = f.X !== undefined ? f.X : f.x;
                const faceY = f.Y !== undefined ? f.Y : f.y;
                const faceWidth = f.Width !== undefined ? f.Width : f.width;
                const faceHeight = f.Height !== undefined ? f.Height : f.height;
                
                // Convert face coordinates from natural image size to display size
                const displayFaceX = (faceX / image.naturalWidth) * image.offsetWidth;
                const displayFaceY = (faceY / image.naturalHeight) * image.offsetHeight;
                const displayFaceWidth = (faceWidth / image.naturalWidth) * image.offsetWidth;
                const displayFaceHeight = (faceHeight / image.naturalHeight) * image.offsetHeight;
                
                // Check if mouse is within the face region
                return x >= displayFaceX && x <= displayFaceX + displayFaceWidth && 
                       y >= displayFaceY && y <= displayFaceY + displayFaceHeight;
            });
            
            if (face) {
                // Handle both uppercase and lowercase property names for tags
                const tags = face.Tags || face.tags;
                
                if (tags && tags.length > 0) {
                    const names = tags.map(tag => tag.PersonName || tag.personName).join(', ');
                    tooltip.textContent = names;
                    this.showTooltip(e, tooltip, container);
                    
                    // Show face region highlight if enabled
                    if (config.enableHighlights) {
                        this.showFaceHighlight(face, image, container);
                    }
                } else {
                    this.hideTooltip(tooltip);
                    this.hideFaceHighlight(container);
                }
            } else {
                this.hideTooltip(tooltip);
                this.hideFaceHighlight(container);
            }
        }
        
        showTooltip(e, tooltip, container) {
            const tooltipRect = tooltip.getBoundingClientRect();
            const containerRect = container.getBoundingClientRect();
            
            let left = e.clientX - containerRect.left;
            let top = e.clientY - containerRect.top - tooltipRect.height - 10;
            
            // Adjust if tooltip goes outside container
            if (left + tooltipRect.width > containerRect.width) {
                left = containerRect.width - tooltipRect.width - 10;
            }
            if (left < 0) {
                left = 10;
            }
            if (top < 0) {
                top = e.clientY - containerRect.top + 20;
            }
            
            tooltip.style.left = left + 'px';
            tooltip.style.top = top + 'px';
            tooltip.style.display = 'block';
            
            // Trigger reflow for transition
            tooltip.offsetHeight;
            tooltip.classList.add('show');
        }
        
        hideTooltip(tooltip) {
            tooltip.classList.remove('show');
            setTimeout(() => {
                if (!tooltip.classList.contains('show')) {
                    tooltip.style.display = 'none';
                }
            }, config.tooltipDelay);
        }
        
        showFaceHighlight(face, image, container) {
            let highlight = container.querySelector('.face-region-highlight');
            
            if (!highlight) {
                highlight = document.createElement('div');
                highlight.className = 'face-region-highlight';
                container.appendChild(highlight);
            }
            
            // Handle both uppercase and lowercase property names
            const x = face.X !== undefined ? face.X : face.x;
            const y = face.Y !== undefined ? face.Y : face.y;
            const width = face.Width !== undefined ? face.Width : face.width;
            const height = face.Height !== undefined ? face.Height : face.height;
            
            const faceX = (x / image.naturalWidth) * image.offsetWidth;
            const faceY = (y / image.naturalHeight) * image.offsetHeight;
            const faceWidth = (width / image.naturalWidth) * image.offsetWidth;
            const faceHeight = (height / image.naturalHeight) * image.offsetHeight;
            
            highlight.style.left = faceX + 'px';
            highlight.style.top = faceY + 'px';
            highlight.style.width = faceWidth + 'px';
            highlight.style.height = faceHeight + 'px';
            highlight.classList.add('active');
        }
        
        hideFaceHighlight(container) {
            const highlight = container.querySelector('.face-region-highlight');
            if (highlight) {
                highlight.classList.remove('active');
            }
        }
        
        // Public method to refresh containers (useful for dynamic content)
        refresh() {
            this.findContainers();
            this.attachEventListeners();
            this.setupAccessibility();
        }
        
        // Public method to clear cache
        clearCache() {
            faceDataCache.clear();
        }
    }
    
    // Initialize when DOM is ready
    let faceDetectionDisplay = null;
    
    function initialize() {
        if (faceDetectionDisplay) {
            faceDetectionDisplay.refresh();
        } else {
            faceDetectionDisplay = new FaceDetectionDisplay();
        }
    }
    
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initialize);
    } else {
        initialize();
    }
    
    // Expose to global scope for manual initialization
    window.FaceDetectionDisplay = FaceDetectionDisplay;
    window.initializeFaceDetection = initialize;
    
})(); 