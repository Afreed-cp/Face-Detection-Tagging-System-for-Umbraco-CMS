angular.module("umbraco").controller("FaceDetectionController", function ($scope, $http, notificationsService, editorService, overlayService) {
    
    $scope.isProcessing = false;
    $scope.detectionResults = null;
    $scope.errorMessage = null;
    $scope.mediaItem = null;
    
    // Get the current media item from Umbraco context
    $scope.$on('mediaItemLoaded', function(event, mediaItem) {
        $scope.mediaItem = mediaItem;
    });
    
    // Initialize when the controller loads
    $scope.$on('$viewContentLoaded', function() {
        // Try to get the media item from the current context
        if (typeof umbraco !== 'undefined' && umbraco.media) {
            $scope.mediaItem = umbraco.media;
        }
        
        // Alternative way to get media item from editor service
        if (!$scope.mediaItem && editorService && editorService.getCurrent()) {
            $scope.mediaItem = editorService.getCurrent();
        }
        
        // Try to get from scope if available
        if (!$scope.mediaItem && $scope.model && $scope.model.value) {
            $scope.mediaItem = $scope.model.value;
        }
        
        // Try to get from parent scope
        if (!$scope.mediaItem && $scope.$parent && $scope.$parent.model && $scope.$parent.model.value) {
            $scope.mediaItem = $scope.$parent.model.value;
        }
        
        // Log for debugging
        console.log('Media item found:', $scope.mediaItem);
    });
    
    $scope.detectFaces = function() {
        if (!$scope.mediaItem || !$scope.mediaItem.udi) {
            notificationsService.error("Error", "No media item selected");
            return;
        }
        
        $scope.isProcessing = true;
        $scope.errorMessage = null;
        $scope.detectionResults = null;
        
        // Extract image URL - handle both string and object formats
        var imageUrl = '';
        
        // First try mediaLink (most reliable for Umbraco media)
        if ($scope.mediaItem.mediaLink) {
            imageUrl = $scope.mediaItem.mediaLink;
        }
        // Then try properties array
        else if ($scope.mediaItem.properties) {
            for (var i = 0; i < $scope.mediaItem.properties.length; i++) {
                var prop = $scope.mediaItem.properties[i];
                if (prop.alias === 'umbracoFile') {
                    if (typeof prop.value === 'string') {
                        imageUrl = prop.value;
                    } else if (prop.value && prop.value.src) {
                        imageUrl = prop.value.src;
                    }
                    break;
                }
            }
        }
        // Fallback to other properties
        else if ($scope.mediaItem.imageUrl) {
            if (typeof $scope.mediaItem.imageUrl === 'string') {
                imageUrl = $scope.mediaItem.imageUrl;
            } else if ($scope.mediaItem.imageUrl.src) {
                imageUrl = $scope.mediaItem.imageUrl.src;
            }
        } else if ($scope.mediaItem.url) {
            if (typeof $scope.mediaItem.url === 'string') {
                imageUrl = $scope.mediaItem.url;
            } else if ($scope.mediaItem.url.src) {
                imageUrl = $scope.mediaItem.url.src;
            }
        } else if ($scope.mediaItem.umbracoFile) {
            if (typeof $scope.mediaItem.umbracoFile === 'string') {
                imageUrl = $scope.mediaItem.umbracoFile;
            } else if ($scope.mediaItem.umbracoFile.src) {
                imageUrl = $scope.mediaItem.umbracoFile.src;
            }
        }
        
        var requestData = {
            mediaId: $scope.mediaItem.udi,
            imageUrl: imageUrl
        };
        
        console.log('Media item structure:', $scope.mediaItem);
        console.log('Extracted image URL:', imageUrl);
        console.log('Making request to:', '/umbraco/backoffice/api/FaceDetection/DetectFaces');
        console.log('Request data:', requestData);
        
        $http.post('/umbraco/backoffice/api/FaceDetection/DetectFaces', requestData)
            .then(function(response) {
                $scope.detectionResults = response.data;
                
                // Process the detected faces and add form properties
                if (response.data && response.data.length > 0) {
                    $scope.detectedFaces = response.data.map(face => ({
                        ...face,
                        // Add properties for inline form
                        showTagForm: false,
                        showEditForm: false,
                        isRecognized: face.recognizedPersonName && face.recognizedPersonName !== 'Unknown',
                        editPersonName: face.recognizedPersonName || '',
                        editPersonEmail: '',
                        newPersonName: '',
                        newPersonEmail: ''
                    }));
                    
                    notificationsService.success("Success", 
                        response.data.length + " face(s) detected and processed");
                } else {
                    $scope.detectedFaces = [];
                    notificationsService.info("No faces found", 
                        "No faces were detected in this image");
                }
            })
            .catch(function(error) {
                $scope.errorMessage = error.data?.message || "An error occurred during face detection";
                notificationsService.error("Error", $scope.errorMessage);
            })
            .finally(function() {
                $scope.isProcessing = false;
            });
    };
    
    $scope.showTagForm = function(face, index) {
        console.log('Show tag form for face:', face, 'index:', index);
        console.log('Current detectedFaces:', $scope.detectedFaces);
        console.log('Face object:', face);
        
        // Initialize detectedFaces if it doesn't exist
        if (!$scope.detectedFaces) {
            $scope.detectedFaces = [];
        }
        
        // Close any other open forms
        $scope.detectedFaces.forEach(function(f) {
            if (f !== face) {
                f.showTagForm = false;
                f.showEditForm = false; // Also close edit forms
            }
        });
        
        // Initialize face properties
        face.showTagForm = true;
        face.isRecognized = face.recognizedPersonName && face.recognizedPersonName !== 'Unknown';
        face.editPersonName = face.recognizedPersonName || '';
        face.editPersonEmail = '';
        face.newPersonName = '';
        face.newPersonEmail = '';
        
        console.log('After setting showTagForm:', face.showTagForm);
        console.log('Face isRecognized:', face.isRecognized);
        
        // Load people if not already loaded
        if (!$scope.people) {
            console.log('People not loaded yet, loading now...');
            $scope.loadPeople();
        } else {
            console.log('People already loaded:', $scope.people);
        }
    };
    
    $scope.cancelTagForm = function(face) {
        face.showTagForm = false;
    };

    $scope.showEditForm = function(face, index) {
        console.log('Show edit form for face:', face, 'index:', index);
        console.log('Current detectedFaces:', $scope.detectedFaces);
        console.log('Face object:', face);
        
        // Close any other open forms
        if (!$scope.detectedFaces) {
            $scope.detectedFaces = [];
        }
        $scope.detectedFaces.forEach(function(f) {
            f.showTagForm = false;
            f.showEditForm = false;
        });
        
        // Initialize face properties for the edit form
        face.showEditForm = true;
        face.editPersonName = face.recognizedPersonName || '';
        face.editPersonEmail = '';
        
        console.log('After setting showEditForm:', face.showEditForm);
        console.log('Face editPersonName:', face.editPersonName);
        console.log('Face showEditForm property:', face.showEditForm);
    };

    $scope.cancelEditForm = function(face) {
        face.showEditForm = false;
    };

    $scope.savePersonEdit = function(face) {
        console.log('Saving person edit for face:', face);
        if (face.editPersonName) {
            $scope.updatePerson(face, face.editPersonName, face.editPersonEmail);
            face.showEditForm = false;
        }
    };
    
    $scope.loadPeople = function() {
        $scope.loadingPeople = true;
        console.log('Loading people from API...');
        
        $http.get('/umbraco/backoffice/api/FaceDetection/GetPeople')
            .then(function(response) {
                console.log('API response:', response);
                $scope.people = response.data || [];
                $scope.loadingPeople = false;
                console.log('Loaded people:', $scope.people);
                console.log('People count:', $scope.people.length);
            })
            .catch(function(error) {
                console.error('Error loading people:', error);
                console.error('Error status:', error.status);
                console.error('Error data:', error.data);
                $scope.people = [];
                $scope.loadingPeople = false;
            });
    };
    
    $scope.selectPerson = function(face, person) {
        console.log('Selected person:', person, 'for face:', face);
        $scope.tagPerson(face, person.Name, person.Email || '');
        face.showTagForm = false;
    };
    
    $scope.savePerson = function(face) {
        console.log('Saving person for face:', face);
        if (face.editPersonName) {
            $scope.tagPerson(face, face.editPersonName, face.editPersonEmail);
            face.showTagForm = false;
        }
    };
    
    $scope.addNewPerson = function(face) {
        console.log('Adding new person for face:', face);
        if (face.newPersonName) {
            $scope.tagPerson(face, face.newPersonName, face.newPersonEmail);
            face.showTagForm = false;
        }
    };
    
    $scope.tagPerson = function(face, personName, personEmail) {
        console.log('Tagging person:', personName, 'for face:', face);
        
        var requestData = {
            faceDetectionId: face.detectionId,
            personName: personName,
            personEmail: personEmail,
            x: face.x,
            y: face.y,
            width: face.width,
            height: face.height
        };
        
        console.log('Sending tag person request:', requestData);
        
        $http.post('/umbraco/backoffice/api/FaceDetection/TagPerson', requestData)
            .then(function(response) {
                notificationsService.success("Success", "Person tagged successfully");
                // Refresh the detection results
                $scope.detectFaces();
            })
            .catch(function(error) {
                notificationsService.error("Error", 
                    error.data?.message || "Failed to tag person");
            });
    };
    

    
    $scope.updatePerson = function(face, personName, personEmail) {
        var requestData = {
            personId: face.recognizedPersonId,
            personName: personName,
            personEmail: personEmail
        };
        
        $http.put('/umbraco/backoffice/api/FaceDetection/UpdatePerson', requestData)
            .then(function(response) {
                notificationsService.success("Success", "Person updated successfully");
                // Refresh the detection results
                $scope.detectFaces();
            })
            .catch(function(error) {
                notificationsService.error("Error", 
                    error.data?.message || "Failed to update person");
            });
    };
    
    // Auto-detect faces when the media item loads
    $scope.$watch('mediaItem', function(newVal, oldVal) {
        if (newVal && newVal !== oldVal && newVal.udi) {
            // Auto-detect faces when a new image is loaded
            console.log('Media item changed, auto-detecting faces...');
            $scope.detectFaces();
        }
    });

    $scope.clearDatabase = function() {
        if (confirm('Are you sure you want to clear all face detection data? This action cannot be undone.')) {
            $http.post('/umbraco/backoffice/api/FaceDetection/ClearDatabase')
                .then(function(response) {
                    console.log('Database cleared:', response.data);
                    alert('Database cleared successfully!');
                    // Clear the current results
                    $scope.detectionResults = [];
                    $scope.detectedFaces = [];
                    $scope.people = [];
                })
                .catch(function(error) {
                    console.error('Clear database failed:', error);
                    alert('Failed to clear database: ' + error.data?.message || error.statusText);
                });
        }
    };
    
    // Listen for Umbraco content app events
    $scope.$on('contentAppLoaded', function(event, args) {
        if (args && args.content) {
            $scope.mediaItem = args.content;
            console.log('Content app loaded with media item:', $scope.mediaItem);
            // Auto-detect faces when content app loads with a media item
            if ($scope.mediaItem && $scope.mediaItem.udi) {
                console.log('Content app loaded with media item, auto-detecting faces...');
                $scope.detectFaces();
            }
        }
    });
    
    // Try to get media item from various sources on initialization
    function initializeMediaItem() {
        // Try multiple ways to get the media item
        var sources = [
            function() { return $scope.model && $scope.model.value; },
            function() { return $scope.$parent && $scope.$parent.model && $scope.$parent.model.value; },
            function() { return $scope.$parent && $scope.$parent.content; },
            function() { return typeof umbraco !== 'undefined' && umbraco.media; },
            function() { return editorService && editorService.getCurrent(); }
        ];
        
        for (var i = 0; i < sources.length; i++) {
            var mediaItem = sources[i]();
            if (mediaItem) {
                $scope.mediaItem = mediaItem;
                console.log('Media item found from source', i, ':', mediaItem);
                // Auto-detect faces when media item is found during initialization
                if ($scope.mediaItem && $scope.mediaItem.udi) {
                    console.log('Media item found during initialization, auto-detecting faces...');
                    $scope.detectFaces();
                }
                break;
            }
        }
    }
    
    // Call initialization after a short delay to ensure Umbraco is ready
    setTimeout(initializeMediaItem, 100);
    
    $scope.refreshMediaItem = function() {
        console.log('Refreshing media item...');
        initializeMediaItem();
        if ($scope.mediaItem) {
            notificationsService.success("Success", "Media item refreshed: " + ($scope.mediaItem.name || $scope.mediaItem.udi || 'Unknown'));
        } else {
            notificationsService.warning("Warning", "No media item found. Please ensure you're viewing an image in the media section.");
        }
    };
    
    $scope.testController = function() {
        console.log('Testing controller connection...');
        $http.get('/umbraco/backoffice/api/FaceDetection/Test')
            .then(function(response) {
                console.log('Controller test successful:', response.data);
                notificationsService.success("Success", "Controller is working: " + response.data.message);
            })
            .catch(function(error) {
                console.error('Controller test failed:', error);
                notificationsService.error("Error", "Controller test failed: " + (error.data?.message || error.statusText));
            });
    };
    
    $scope.testImagePath = function() {
        if (!$scope.mediaItem) {
            notificationsService.warning("Warning", "No media item found");
            return;
        }
        
        // Extract image URL - handle both string and object formats
        var imageUrl = '';
        
        // First try mediaLink (most reliable for Umbraco media)
        if ($scope.mediaItem.mediaLink) {
            imageUrl = $scope.mediaItem.mediaLink;
        }
        // Then try properties array
        else if ($scope.mediaItem.properties) {
            for (var i = 0; i < $scope.mediaItem.properties.length; i++) {
                var prop = $scope.mediaItem.properties[i];
                if (prop.alias === 'umbracoFile') {
                    if (typeof prop.value === 'string') {
                        imageUrl = prop.value;
                    } else if (prop.value && prop.value.src) {
                        imageUrl = prop.value.src;
                    }
                    break;
                }
            }
        }
        // Fallback to other properties
        else if ($scope.mediaItem.imageUrl) {
            if (typeof $scope.mediaItem.imageUrl === 'string') {
                imageUrl = $scope.mediaItem.imageUrl;
            } else if ($scope.mediaItem.imageUrl.src) {
                imageUrl = $scope.mediaItem.imageUrl.src;
            }
        } else if ($scope.mediaItem.url) {
            if (typeof $scope.mediaItem.url === 'string') {
                imageUrl = $scope.mediaItem.url;
            } else if ($scope.mediaItem.url.src) {
                imageUrl = $scope.mediaItem.url.src;
            }
        } else if ($scope.mediaItem.umbracoFile) {
            if (typeof $scope.mediaItem.umbracoFile === 'string') {
                imageUrl = $scope.mediaItem.umbracoFile;
            } else if ($scope.mediaItem.umbracoFile.src) {
                imageUrl = $scope.mediaItem.umbracoFile.src;
            }
        }
        
        var requestData = {
            mediaId: $scope.mediaItem.udi,
            imageUrl: imageUrl
        };
        
        console.log('Testing image path with data:', requestData);
        
        $http.post('/umbraco/backoffice/api/FaceDetection/TestImagePath', requestData)
            .then(function(response) {
                console.log('Image path test successful:', response.data);
                var message = "Image path test: " + (response.data.fileExists ? "File found" : "File not found") + 
                             " at " + response.data.convertedPath;
                notificationsService.success("Success", message);
            })
            .catch(function(error) {
                console.error('Image path test failed:', error);
                notificationsService.error("Error", "Image path test failed: " + (error.data?.message || error.statusText));
            });
    };
    
});

// Overlay Controllers
angular.module("umbraco").controller("TagPersonDialogController", function ($scope, $http) {
    console.log('TagPersonDialogController initialized with model:', $scope.model);
    
    // Initialize with values from model
    $scope.personName = $scope.model?.personName || '';
    $scope.personEmail = $scope.model?.personEmail || '';
    $scope.newPersonName = $scope.model?.newPersonName || '';
    $scope.newPersonEmail = $scope.model?.newPersonEmail || '';
    $scope.people = [];
    $scope.loading = false;
    
    // Check if we have a face and if it's recognized
    // The model structure from the overlay service is different
    var actualModel = $scope.model?.model || $scope.model;
    $scope.isRecognized = actualModel?.face?.recognizedPersonName && 
                          actualModel.face.recognizedPersonName !== 'Unknown';
    
    console.log('Actual model:', actualModel);
    console.log('Is recognized:', $scope.isRecognized);
    console.log('Face data:', actualModel?.face);
    
    // Define loadPeople function first
    $scope.loadPeople = function() {
        $scope.loading = true;
        $http.get('/umbraco/backoffice/api/FaceDetection/GetPeople')
            .then(function(response) {
                $scope.people = response.data || [];
                $scope.loading = false;
                console.log('Loaded people:', $scope.people);
            })
            .catch(function(error) {
                console.error('Error loading people:', error);
                $scope.people = [];
                $scope.loading = false;
            });
    };
    
    // Load existing people if this is for an unrecognized face
    if (!$scope.isRecognized) {
        $scope.loadPeople();
    }
    
    $scope.selectPerson = function(person) {
        console.log('Selected person:', person);
        $scope.personName = person.Name;
        $scope.personEmail = person.Email || '';
        $scope.save();
    };
    
    $scope.save = function() {
        console.log('Saving with personName:', $scope.personName);
        if ($scope.personName) {
            // Update the model that will be passed back to the overlay
            $scope.model.personName = $scope.personName;
            $scope.model.personEmail = $scope.personEmail;
            // The overlay service will handle the submit
        }
    };
    
    $scope.addNewPerson = function() {
        console.log('Adding new person:', $scope.newPersonName);
        if ($scope.newPersonName) {
            // Update the model that will be passed back to the overlay
            $scope.model.personName = $scope.newPersonName;
            $scope.model.personEmail = $scope.newPersonEmail;
            // The overlay service will handle the submit
        }
    };
    
    $scope.close = function() {
        console.log('Closing dialog');
        // The overlay service will handle the close
    };
});

// Test Overlay Controller
angular.module("umbraco").controller("TestOverlayController", function ($scope) {
    console.log('TestOverlayController initialized with model:', $scope.model);
    
    $scope.testValue = '';
    
    $scope.save = function() {
        console.log('Test overlay save with value:', $scope.testValue);
        // The overlay service will handle the submit
    };
    
    $scope.close = function() {
        console.log('Test overlay close');
        // The overlay service will handle the close
    };
});

angular.module("umbraco").controller("EditPersonDialogController", function ($scope) {
    // Initialize with existing person data from the model
    $scope.personName = $scope.model?.personName || '';
    $scope.personEmail = $scope.model?.personEmail || '';
    
    // The overlay service will handle the submit/close
    // The form will automatically bind to $scope.personName and $scope.personEmail
}); 