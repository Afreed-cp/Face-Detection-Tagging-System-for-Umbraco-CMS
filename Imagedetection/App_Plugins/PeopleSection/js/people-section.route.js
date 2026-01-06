angular.module("umbraco").config(function($routeProvider) {
    $routeProvider.when("/peopleSection/peopleTree/overview", {
        templateUrl: "/App_Plugins/PeopleSection/backoffice/peopleTree/overview.html",
        controller: "PeopleController"
    });
}); 