using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel;
using System.Globalization;
using System.Text.Json;
using System.Linq;
using PowerPlaces.Services;
using PowerPlaces.Models;
using PowerPlaces.ViewModels;

namespace PowerPlaces.Views;

/// <summary>
/// MapPage displays a Leaflet map via WebView and manages place markers.
/// Uses MapViewModel (MVVM pattern) to handle business logic.
/// </summary>
    public partial class MapPage : ContentPage
    {
        private bool _mapLoaded;
        private readonly MapViewModel _viewModel;
        private readonly IPlaceService _placeService;
        private readonly IUserService _userService;

        /// <summary>
        /// Constructor uses dependency injection to receive MapViewModel and IPlaceService.
        /// XAML will call this constructor via the DI container.
        /// </summary>
        public MapPage(MapViewModel viewModel, IPlaceService placeService, IUserService userService)
        {
            InitializeComponent();

            // Store references
            _viewModel = viewModel;
            _placeService = placeService;
            _userService = userService;

            // Set binding context for MVVM
            BindingContext = _viewModel;

            // Hook up WebView navigation
            MapWebView.Source = "map.html";
            MapWebView.Navigated += OnMapNavigated;

            // Subscribe to ViewModel's PlaceAdded event to add marker to map
            _viewModel.PlaceAdded += async (s, place) =>
            {
                await AddMarkerToMap(place);
            };

            // Subscribe to ViewModel's PlaceRemoved event to remove marker from map
            _viewModel.PlaceRemoved += async (s, place) =>
            {
                await RemoveMarkerFromMap(place.Id);
            };

            // Subscribe to ViewModel's CenterMapOnPlace event to center map when navigating from list
            _viewModel.CenterMapOnPlace += async (s, place) =>
            {
                await CenterMapOnPlaceAsync(place);
            };

            // Subscribe to ViewModel's CenterMapOnUserLocation event to center map on user location
            _viewModel.CenterMapOnUserLocation += async (s, coords) =>
            {
                await CenterMapOnUserLocationAsync(coords.Latitude, coords.Longitude);
            };

            // Setup JavaScript callback for when a place marker is clicked
            MapWebView.EvaluateJavaScriptAsync("true").ContinueWith(async (t) =>
            {
                // This will be called when JavaScript invokes window.onPlaceMarkerClicked
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    // Set up the callback - this will be invoked by JavaScript
                });
            });
        }

    /// <summary>
    /// Handle Add Place button click - opens AddPlacePage modal
    /// with the map center coordinates.
    /// FIXED: Properly handle JavaScript coordinate parsing with fallback strategies
    /// </summary>
    private async void OnAddPlaceButtonClicked(object sender, EventArgs e)
    {
        try
        {
            // Get map center coordinates via JavaScript helper function
            // The getMapCenter() function returns coordinates in "lat,lon" format
            // which avoids JSON parsing issues
            var result = await MapWebView.EvaluateJavaScriptAsync("window.getMapCenter();");
            
            System.Diagnostics.Debug.WriteLine($"[MapPage] JavaScript getMapCenter() result: '{result}'");
            
            if (string.IsNullOrWhiteSpace(result))
            {
                await DisplayAlert("Error", "Could not get map coordinates", "OK");
                return;
            }

            // Clean up the result - remove quotes and whitespace
            var cleanedResult = result.Trim().Trim('"');
            System.Diagnostics.Debug.WriteLine($"[MapPage] Cleaned result: '{cleanedResult}'");

            // Parse CSV format: "lat,lon"
            var parts = cleanedResult.Split(',');
            if (parts.Length == 2 &&
                double.TryParse(parts[0].Trim(), System.Globalization.CultureInfo.InvariantCulture, out var latitude) &&
                double.TryParse(parts[1].Trim(), System.Globalization.CultureInfo.InvariantCulture, out var longitude))
            {
                System.Diagnostics.Debug.WriteLine($"[MapPage] Successfully parsed coordinates: lat={latitude}, lon={longitude}");
                await OpenAddPlaceModal(latitude, longitude);
                return;
            }

            // Fallback: Try JSON parsing if CSV parsing failed
            System.Diagnostics.Debug.WriteLine($"[MapPage] CSV parsing failed, attempting JSON parsing...");
            try
            {
                var dto = JsonSerializer.Deserialize<CoordinatesDto>(cleanedResult);
                if (dto != null && dto.lat != 0 && dto.lon != 0)
                {
                    System.Diagnostics.Debug.WriteLine($"[MapPage] Successfully parsed JSON: lat={dto.lat}, lon={dto.lon}");
                    await OpenAddPlaceModal(dto.lat, dto.lon);
                    return;
                }
            }
            catch (JsonException jsonEx)
            {
                System.Diagnostics.Debug.WriteLine($"[MapPage] JSON parsing failed: {jsonEx.Message}");
            }

            // If we get here, both parsing methods failed
            await DisplayAlert("Error", $"Could not parse map coordinates: {cleanedResult}", "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MapPage] Exception in OnAddPlaceButtonClicked: {ex}");
            await DisplayAlert("Error", $"Failed to get coordinates: {ex.Message}", "OK");
        }
    }

    /// <summary>
    /// Open AddPlacePage as a modal dialog.
    /// When place is saved, the ViewModel's PlaceAdded event is triggered,
    /// which adds the marker to the map.
    /// </summary>
    private async Task OpenAddPlaceModal(double latitude, double longitude)
    {
        // Get IUserService from DI container
        var userService = MauiProgram.ServiceProvider?.GetService<IUserService>() ?? new UserService();
        
        var addPage = new AddPlacePage(latitude, longitude, _placeService, userService);
        
        // Subscribe to page's PlaceSaved event
        addPage.PlaceSaved += async (s, place) =>
        {
            // Update ViewModel - this will trigger PlaceAdded event
            _viewModel.AddPlace(place);
        };

        // Present as modal
        await Navigation.PushModalAsync(new NavigationPage(addPage));
    }

    /// <summary>
    /// Add a single place marker to the map via JavaScript.
    /// </summary>
    private async Task AddMarkerToMap(PlaceOfPower place)
    {
        try
        {
            var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
            var json = JsonSerializer.Serialize(place, options);
            await MapWebView.EvaluateJavaScriptAsync($"window.addPlaceMarker({json});");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error adding marker to map: {ex}");
        }
    }

    /// <summary>
    /// Called when WebView finishes loading map.html.
    /// Loads user location and existing places from JSON.
    /// Also processes query parameters for navigation from PlacesPage.
    /// </summary>
    private async void OnMapNavigated(object sender, WebNavigatedEventArgs e)
    {
        if (_mapLoaded)
            return;

        _mapLoaded = true;

        // Register JavaScript callback for place marker clicks
        RegisterPlaceMarkerClickCallback();

        // Show user location
        await ShowUserLocationAsync();

        // Load existing places from JSON and display markers
        await LoadAndDisplayPlaces();

        // Handle navigation parameter if present
        await HandleNavigationParameterAsync();
    }

    /// <summary>
    /// Handle query parameter from navigation (placeId).
    /// This is called when user navigates from PlacesPage to MapPage for a specific place.
    /// </summary>
    private async Task HandleNavigationParameterAsync()
    {
        try
        {
            // Check if there's a query parameter
            var queryProperty = this.GetType().GetProperty("QueryProperty");
            if (queryProperty != null)
            {
                var queryDict = (IDictionary<string, object>)queryProperty.GetValue(this);
                if (queryDict != null && queryDict.ContainsKey("placeId"))
                {
                    var placeIdParam = queryDict["placeId"]?.ToString();
                    if (!string.IsNullOrEmpty(placeIdParam))
                    {
                        System.Diagnostics.Debug.WriteLine($"[MapPage] Query parameter found: placeId={placeIdParam}");
                        await _viewModel.SetNavigationPlaceIdAsync(placeIdParam);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MapPage] Error handling navigation parameter: {ex}");
        }
    }

    /// <summary>
    /// Register callback for when JavaScript calls onPlaceMarkerClicked.
    /// </summary>
    private void RegisterPlaceMarkerClickCallback()
    {
        try
        {
            var script = @"
                window.onPlaceMarkerClicked = function(placeId) {
                    console.log('Place marker clicked with ID: ' + placeId);
                    // Store the ID for MAUI to retrieve
                    window.selectedPlaceId = placeId;
                };
            ";
            MapWebView.EvaluateJavaScriptAsync(script);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error registering callback: {ex}");
        }
    }

    /// <summary>
    /// Override OnAppearing to set up a periodic check for selected place marker.
    /// When user clicks a marker, we check if a placeId was selected and handle it.
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Start checking for marker clicks periodically
        // Use 250ms for faster response to deselect
        Dispatcher.StartTimer(TimeSpan.FromMilliseconds(250), () =>
        {
            // Use a non-async callback and handle async operations separately
            CheckForMarkerClickAsync();
            return true; // Continue timer
        });
    }

    /// <summary>
    /// Check if a marker was clicked and select the place (show delete button).
    /// Also check if map was clicked to deselect or if user marker was clicked.
    /// Also check for marker drag events.
    /// </summary>
    private async void CheckForMarkerClickAsync()
    {
        try
        {
            // PRIORITY 0A: Check for coordinates changed during drag (real-time update)
            var coordsChangedJson = await MapWebView.EvaluateJavaScriptAsync("window.markerCoordinatesChanged;");
            if (!string.IsNullOrWhiteSpace(coordsChangedJson) && coordsChangedJson != "undefined" && coordsChangedJson != "null")
            {
                try
                {
                    var dragData = JsonSerializer.Deserialize<DragEndData>(coordsChangedJson);
                    if (dragData != null && _viewModel.SelectedPlace?.Id.ToString() == dragData.placeId)
                    {
                        // Update in-memory place coordinates for UI (real-time visual feedback)
                        _viewModel.SelectedPlace.Latitude = dragData.latitude;
                        _viewModel.SelectedPlace.Longitude = dragData.longitude;
                        _viewModel.IsDragging = true;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[MapPage] Error parsing coordinates changed: {ex}");
                }
            }

            // PRIORITY 0B: Check for marker drag end (persist new coordinates)
            var dragEndJson = await MapWebView.EvaluateJavaScriptAsync("window.markerDragEnded;");
            if (!string.IsNullOrWhiteSpace(dragEndJson) && dragEndJson != "undefined" && dragEndJson != "null")
            {
                System.Diagnostics.Debug.WriteLine($"[MapPage] MARKER DRAG ENDED: {dragEndJson}");
                await MapWebView.EvaluateJavaScriptAsync("window.markerDragEnded = null;");
                _viewModel.IsDragging = false;

                try
                {
                    var dragData = JsonSerializer.Deserialize<DragEndData>(dragEndJson);
                    if (dragData != null && Guid.TryParse(dragData.placeId, out var placeId))
                    {
                        // Check if user owns this place
                        var place = _viewModel.Places.FirstOrDefault(p => p.Id == placeId);
                        if (place != null)
                        {
                            var currentUser = await _userService.LoadUserAsync();
                            if (currentUser?.Email == place.UserId)
                            {
                                System.Diagnostics.Debug.WriteLine($"[MapPage] Saving dragged place coordinates: {dragData.latitude}, {dragData.longitude}");
                                
                                // Update coordinates in background (don't block UI)
                                _ = Task.Run(async () =>
                                {
                                    var success = await _viewModel.UpdatePlaceCoordinatesAsync(placeId, dragData.latitude, dragData.longitude);
                                    if (success)
                                    {
                                        System.Diagnostics.Debug.WriteLine($"[MapPage] Place coordinates PERSISTED: {place.Title}");
                                    }
                                    else
                                    {
                                        System.Diagnostics.Debug.WriteLine($"[MapPage] FAILED to persist place coordinates");
                                    }
                                });
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[MapPage] Error parsing drag end data: {ex}");
                }
                
                return; // Exit early after handling drag
            }

            // PRIORITY 1: Check for user marker click (deselect) - user location can't be selected
            var userMarkerClicked = await MapWebView.EvaluateJavaScriptAsync("window.userMarkerClicked;");
            if (!string.IsNullOrWhiteSpace(userMarkerClicked) && userMarkerClicked != "undefined" && userMarkerClicked != "null" && userMarkerClicked != "false")
            {
                System.Diagnostics.Debug.WriteLine($"[MapPage] User location marker clicked - deselecting place");
                await MapWebView.EvaluateJavaScriptAsync("window.userMarkerClicked = null;");

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    _viewModel.DeselectPlace();
                    _viewModel.IsDragging = false;
                });
                return; // Exit early
            }

            // PRIORITY 2: Check for map click (deselect) - this should take priority
            var mapClicked = await MapWebView.EvaluateJavaScriptAsync("window.mapClicked;");
            if (!string.IsNullOrWhiteSpace(mapClicked) && mapClicked != "undefined" && mapClicked != "null" && mapClicked != "false")
            {
                System.Diagnostics.Debug.WriteLine($"[MapPage] Map clicked outside markers - deselecting place");
                await MapWebView.EvaluateJavaScriptAsync("window.mapClicked = null;");

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    _viewModel.DeselectPlace();
                    _viewModel.IsDragging = false;
                });
                return; // Exit early - don't check for marker click
            }

            // PRIORITY 3: Check for place marker click (select)
            var result = await MapWebView.EvaluateJavaScriptAsync("window.selectedPlaceId;");
            if (!string.IsNullOrWhiteSpace(result) && result != "undefined" && result != "null")
            {
                var selectedPlaceId = result.Trim().Trim('"');
                System.Diagnostics.Debug.WriteLine($"[MapPage] PLACE MARKER SELECTED: {selectedPlaceId}");

                // Clear the selection to avoid repeated triggers
                await MapWebView.EvaluateJavaScriptAsync("window.selectedPlaceId = null;");

                // Parse the GUID
                if (Guid.TryParse(selectedPlaceId, out var placeId))
                {
                    // Find the place in the viewmodel
                    var place = _viewModel.Places.FirstOrDefault(p => p.Id == placeId);
                    if (place != null)
                    {
                        // Check if user owns this place (for security)
                        var currentUser = await _userService.LoadUserAsync();
                        if (currentUser?.Email == place.UserId)
                        {
                            // Select the place and show delete button
                            MainThread.BeginInvokeOnMainThread(() =>
                            {
                                _viewModel.SelectPlace(place);
                                System.Diagnostics.Debug.WriteLine($"[MapPage] Delete button shown for place: {place.Title}");
                            });
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine($"[MapPage] User does not own this place");
                            // Deselect if user doesn't own the place
                            MainThread.BeginInvokeOnMainThread(() =>
                            {
                                _viewModel.DeselectPlace();
                            });
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error checking for marker click: {ex}");
        }
    }

    /// <summary>
    /// Handle the Delete Place button click.
    /// </summary>
    private async void OnDeletePlaceButtonClicked(object sender, EventArgs e)
    {
        try
        {
            if (_viewModel.SelectedPlace == null)
            {
                System.Diagnostics.Debug.WriteLine($"[MapPage] No place selected for deletion");
                return;
            }

            var placeName = _viewModel.SelectedPlace.Title;
            var placeId = _viewModel.SelectedPlace.Id;
            System.Diagnostics.Debug.WriteLine($"[MapPage] Delete button clicked for place: {placeName}");

            // Delete the place using ViewModel method (MVVM pattern)
            var success = await _viewModel.DeleteSelectedPlaceAsync();

            if (success)
            {
                // Remove marker from map
                await RemoveMarkerFromMap(placeId);
                System.Diagnostics.Debug.WriteLine($"[MapPage] Place deleted successfully: {placeName}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[MapPage] Failed to delete place: {placeName}");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MapPage] Error in OnDeletePlaceButtonClicked: {ex}");
        }
    }

    /// <summary>
    /// Center the map on a specific place and optionally select its marker.
    /// Called from ViewModel when navigating from PlacesPage.
    /// </summary>
    private async Task CenterMapOnPlaceAsync(PlaceOfPower place)
    {
        if (place == null) return;

        try
        {
            System.Diagnostics.Debug.WriteLine($"[MapPage] Centering map on place: {place.Title} ({place.Latitude}, {place.Longitude})");

            // Center map on the place coordinates with zoom level 14
            await MapWebView.EvaluateJavaScriptAsync(
                $"window.centerMapOnCoordinates({place.Latitude}, {place.Longitude}, 14);");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MapPage] Error centering map: {ex}");
        }
    }

    /// <summary>
    /// Remove a marker from the map via JavaScript.
    /// </summary>
    private async Task RemoveMarkerFromMap(Guid placeId)
    {
        try
        {
            await MapWebView.EvaluateJavaScriptAsync($"window.removePlaceMarker('{placeId}');");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error removing marker from map: {ex}");
        }
    }

    /// <summary>
    /// Load places from service and add markers to map.
    /// </summary>
    private async Task LoadAndDisplayPlaces()
    {
        try
        {
            var places = await _placeService.LoadPlacesAsync();
            if (places != null && places.Count > 0)
            {
                var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
                var json = JsonSerializer.Serialize(places, options);
                await MapWebView.EvaluateJavaScriptAsync($"window.addPlaceMarkers({json});");
                
                // Update ViewModel's places list
                _viewModel.Places = places;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading places: {ex}");
        }
    }

    /// <summary>
    /// Get user's current location and display marker on map.
    /// Also saves the location to ViewModel for later use by "Center on My Location" button.
    /// </summary>
    private async Task ShowUserLocationAsync()
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

            if (status != PermissionStatus.Granted)
                return;

            var location = await Geolocation.Default.GetLocationAsync(
                new GeolocationRequest(GeolocationAccuracy.Medium));

            if (location == null)
                return;

            string lat = location.Latitude.ToString(CultureInfo.InvariantCulture);
            string lon = location.Longitude.ToString(CultureInfo.InvariantCulture);

            // Store location in ViewModel for "Center on My Location" button
            _viewModel.SetUserLocation(location.Latitude, location.Longitude);

            await MapWebView.EvaluateJavaScriptAsync(
                $"window.addUserMarker({lat}, {lon});");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error showing user location: {ex}");
        }
    }

    /// <summary>
    /// Center the map on user's current location and update the user marker position.
    /// Called from ViewModel when user taps the "Center on My Location" button.
    /// Gets the CURRENT location and centers the map accurately.
    /// </summary>
    private async Task CenterMapOnUserLocationAsync(double latitude, double longitude)
    {
        if (double.IsNaN(latitude) || double.IsNaN(longitude))
        {
            System.Diagnostics.Debug.WriteLine($"[MapPage] Invalid user location coordinates: {latitude}, {longitude}");
            return;
        }

        try
        {
            System.Diagnostics.Debug.WriteLine($"[MapPage] Centering map on CURRENT user location: {latitude}, {longitude}");

            // First, update the user marker position to the current location
            var latStr = latitude.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var lonStr = longitude.ToString(System.Globalization.CultureInfo.InvariantCulture);
            
            System.Diagnostics.Debug.WriteLine($"[MapPage] Updating user marker to: {latStr}, {lonStr}");
            await MapWebView.EvaluateJavaScriptAsync(
                $"window.updateUserMarkerPosition({latStr}, {lonStr});");

            // Then center map on the user's coordinates with zoom level 15 (detailed view)
            await MapWebView.EvaluateJavaScriptAsync(
                $"window.centerMapOnCoordinates({latStr}, {lonStr}, 15);");

            System.Diagnostics.Debug.WriteLine($"[MapPage] Map centered and marker updated");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MapPage] Error centering map on user location: {ex}");
        }
    }

    /// <summary>
    /// DTO for coordinates sent from JavaScript
    /// </summary>
    private class CoordinatesDto { public double lat { get; set; } public double lon { get; set; } }

    /// <summary>
    /// DTO for drag end data sent from JavaScript
    /// </summary>
    private class DragEndData 
    { 
        public string placeId { get; set; }
        public double latitude { get; set; }
        public double longitude { get; set; }
    }

    // Tracking for manual drag simulation
    private Point _dragStartPoint = new();
    private bool _isDraggingManually = false;
    private DateTime _dragStartTime = DateTime.Now;
    private const double DRAG_THRESHOLD_PIXELS = 10; // Minimum movement to start drag
    private const int LONG_PRESS_DURATION_MS = 300; // Long press duration

    /// <summary>
    /// DTO for marker coordinates from JavaScript
    /// </summary>
    private class MarkerCoords
    {
        public double lat { get; set; }
        public double lng { get; set; }
    }
}







