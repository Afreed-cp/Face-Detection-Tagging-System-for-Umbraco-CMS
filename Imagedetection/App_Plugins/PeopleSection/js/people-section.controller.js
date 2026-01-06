console.log('People section JavaScript file loaded');

// Register the controller with Umbraco's AngularJS module
angular.module("umbraco").controller("PeopleController", ["$scope", "$http", "notificationsService", function ($scope, $http, notificationsService) {
    console.log('PeopleController constructor called');
    
    // Initialize scope variables
    $scope.testMessage = "Controller is working!";
    $scope.people = [];
    $scope.loading = false;
    $scope.searchQuery = '';
    $scope.selectedPerson = null;
    $scope.newPerson = {
        name: '',
        email: ''
    };

    // Simple test function to verify controller binding
    $scope.testFunction = function() {
        console.log('Test function called!');
        alert('Controller is working!');
    };

    // Initialize the controller
    $scope.init = function() {
        console.log('Initializing controller...');
        $scope.showPersonOverlay = false;
        $scope.selectedPerson = null;
        $scope.testMessage = 'Controller loaded successfully!';
        console.log('Initialized showPersonOverlay:', $scope.showPersonOverlay);
        $scope.loadPeople();
    };

    // Load all people
    $scope.loadPeople = function() {
        $scope.loading = true;
        console.log('Loading people...');
        
        $http.get('/umbraco/backoffice/api/FaceDetection/GetPeople')
            .then(function(response) {
                console.log('=== API RESPONSE DEBUG ===');
                console.log('Response status:', response.status);
                console.log('Response headers:', response.headers);
                console.log('Raw response data:', response.data);
                console.log('Response data type:', typeof response.data);
                console.log('Is array:', Array.isArray(response.data));
                console.log('People array length:', response.data ? response.data.length : 0);
                
                if (response.data && response.data.length > 0) {
                    console.log('=== FIRST PERSON DETAILS ===');
                    console.log('First person object:', response.data[0]);
                    console.log('First person keys:', Object.keys(response.data[0]));
                    console.log('First person name property:', response.data[0].name);
                    console.log('First person Name property (capital N):', response.data[0].Name);
                    console.log('First person has primaryThumbnail:', response.data[0].primaryThumbnail ? 'Yes' : 'No');
                    console.log('First person has PrimaryThumbnail (capital P):', response.data[0].PrimaryThumbnail ? 'Yes' : 'No');
                    if (response.data[0].primaryThumbnail) {
                        console.log('Primary thumbnail object:', response.data[0].primaryThumbnail);
                        console.log('Thumbnail URL:', response.data[0].primaryThumbnail.thumbnailUrl);
                        console.log('Thumbnail URL (capital T):', response.data[0].primaryThumbnail.ThumbnailUrl);
                    }
                }
                
                $scope.people = response.data || [];
                console.log('=== SCOPE UPDATE ===');
                console.log('$scope.people length:', $scope.people.length);
                console.log('$scope.people first item:', $scope.people[0]);
                $scope.loading = false;
            })
            .catch(function(error) {
                console.error('Error loading people:', error);
                notificationsService.error("Error", "Failed to load people");
                $scope.people = [];
                $scope.loading = false;
            });
    };

    // Search people
    $scope.searchPeople = function() {
        if (!$scope.searchQuery || $scope.searchQuery.trim().length < 2) {
            $scope.loadPeople();
            return;
        }

        $scope.loading = true;
        
        $http.get('/umbraco/backoffice/api/FaceDetection/GetPeople?search=' + encodeURIComponent($scope.searchQuery))
            .then(function(response) {
                $scope.people = response.data || [];
                $scope.loading = false;
            })
            .catch(function(error) {
                console.error('Error searching people:', error);
                notificationsService.error("Error", "Failed to search people");
                $scope.loading = false;
            });
    };

    // Show add person modal
    $scope.showAddPersonModal = function() {
        $scope.newPerson = {
            name: '',
            email: ''
        };
        $('#addPersonModal').modal('show');
    };

    // Add new person
    $scope.addPerson = function() {
        if (!$scope.newPerson.name) {
            notificationsService.error("Error", "Name is required");
            return;
        }

        $http.post('/umbraco/backoffice/api/FaceDetection/AddPerson', {
            name: $scope.newPerson.name,
            email: $scope.newPerson.email
        })
        .then(function(response) {
            notificationsService.success("Success", "Person added successfully");
            $('#addPersonModal').modal('hide');
            $scope.loadPeople();
        })
        .catch(function(error) {
            console.error('Error adding person:', error);
            notificationsService.error("Error", "Failed to add person");
        });
    };

    // Show person details
    $scope.showPersonDetails = function(person) {
        console.log('Showing person details:', person);
        console.log('Person ID:', person.Id);
        console.log('Person Name:', person.Name);
        
        $scope.selectedPerson = person;
        $scope.showPersonOverlay = true;
        
        console.log('Overlay should be visible now');
        console.log('showPersonOverlay:', $scope.showPersonOverlay);
        console.log('selectedPerson:', $scope.selectedPerson);
        
        // Force Angular to update the view
        if (!$scope.$$phase) {
            $scope.$apply();
        }
        
        // Load additional details after showing the overlay
        $scope.loadPersonDetails(person.Id);
        
        // Check if overlay element exists and is visible
        setTimeout(function() {
            var overlay = document.querySelector('.person-overlay');
            console.log('Overlay element found:', overlay);
            if (overlay) {
                console.log('Overlay display style:', overlay.style.display);
                console.log('Overlay computed style:', window.getComputedStyle(overlay).display);
                console.log('Overlay z-index:', window.getComputedStyle(overlay).zIndex);
                console.log('Overlay position:', window.getComputedStyle(overlay).position);
                console.log('Overlay ng-show value:', overlay.getAttribute('ng-show'));
            } else {
                console.log('Overlay element NOT found in DOM');
                // Try to find any element with ng-show
                var ngShowElements = document.querySelectorAll('[ng-show]');
                console.log('Elements with ng-show found:', ngShowElements.length);
                ngShowElements.forEach(function(el, index) {
                    console.log('Element', index, ':', el.tagName, 'ng-show="', el.getAttribute('ng-show'), '"');
                });
            }
        }, 100);
    };

    // Load person details including thumbnails and images
    $scope.loadPersonDetails = function(personId) {
        $http.get('/umbraco/backoffice/api/FaceDetection/GetPerson/' + personId)
            .then(function(response) {
                // Merge the API response with existing person data
                if ($scope.selectedPerson) {
                    $scope.selectedPerson = Object.assign({}, $scope.selectedPerson, response.data);
                } else {
                    $scope.selectedPerson = response.data;
                }
                $scope.loadPersonImages(personId);
            })
            .catch(function(error) {
                console.error('Error loading person details:', error);
                notificationsService.error("Error", "Failed to load person details");
            });
    };

    // Load person images
    $scope.loadPersonImages = function(personId) {
        $http.get('/umbraco/backoffice/api/FaceDetection/GetPersonImages/' + personId)
            .then(function(response) {
                $scope.selectedPerson.images = response.data || [];
            })
            .catch(function(error) {
                console.error('Error loading person images:', error);
                $scope.selectedPerson.images = [];
            });
    };

    // Set primary thumbnail
    $scope.setPrimaryThumbnail = function(personId, thumbnailId) {
        $http.post('/umbraco/backoffice/api/FaceDetection/SetPrimaryThumbnail/' + personId + '/' + thumbnailId)
            .then(function(response) {
                notificationsService.success("Success", "Primary thumbnail updated");
                $scope.loadPersonDetails(personId);
            })
            .catch(function(error) {
                console.error('Error setting primary thumbnail:', error);
                notificationsService.error("Error", "Failed to update primary thumbnail");
            });
    };

    // Delete person
    $scope.deletePerson = function() {
        if (!$scope.selectedPerson) return;

        if (!confirm('Are you sure you want to delete this person? This action cannot be undone.')) {
            return;
        }

        $http.delete('/umbraco/backoffice/api/FaceDetection/DeletePerson/' + $scope.selectedPerson.Id)
            .then(function(response) {
                notificationsService.success("Success", "Person deleted successfully");
                
                // Close overlay
                $scope.closeOverlay();
                $scope.loadPeople();
            })
            .catch(function(error) {
                console.error('Error deleting person:', error);
                notificationsService.error("Error", "Failed to delete person");
            });
    };

    // View image full size
    $scope.viewImageFullSize = function(imageUrl) {
        var modal = $('<div class="modal fade">' +
            '<div class="modal-dialog modal-lg">' +
            '<div class="modal-content">' +
            '<div class="modal-header">' +
            '<h5 class="modal-title">Full Size Image</h5>' +
            '<button type="button" class="btn-close" data-bs-dismiss="modal"></button>' +
            '</div>' +
            '<div class="modal-body text-center">' +
            '<img src="' + imageUrl + '" class="img-fluid" alt="Full size image">' +
            '</div>' +
            '</div>' +
            '</div>' +
            '</div>');
        
        $('body').append(modal);
        modal.modal('show');
        
        modal.on('hidden.bs.modal', function() {
            modal.remove();
        });
    };

    // View image details
    $scope.viewImageDetails = function(detectionId) {
        window.open('/umbraco/backoffice/media?detection=' + detectionId, '_blank');
    };

    // Close overlay
    $scope.closeOverlay = function() {
        $scope.showPersonOverlay = false;
        $scope.selectedPerson = null;
    };



    // Bridge function to call JavaScript overlay from AngularJS
    $scope.showPersonOverlayJSFromAngular = function(person) {
        // Call the JavaScript function
        if (typeof showPersonOverlayJS === 'function') {
            showPersonOverlayJS(null, person);
        }
    };

    // Initialize when controller loads
    console.log('PeopleController initialized, calling init()');
    $scope.init();
}]);