using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices.Sensors;
using PowerPlaces.Models;
using PowerPlaces.Services;

namespace PowerPlaces.ViewModels
{
    /// <summary>
    /// ViewModel for the MapPage.
    /// Handles loading places belonging to the current user and notifying about new places added.
    /// Only displays places created by the logged-in user.
    /// </summary>
    public class MapViewModel : INotifyPropertyChanged
    {
        private readonly IPlaceService _placeService;
        private readonly IUserService _userService;
        private string _title = "Map";
        private List<PlaceOfPower> _places = new();
        private bool _isLoading = false;
        private PlaceOfPower? _selectedPlace = null;
        private string _selectedPlaceTitle = string.Empty;
        private bool _isDraggingPlace = false;
        private Guid? _navigationPlaceId = null;
        private double? _userLatitude = null;
        private double? _userLongitude = null;
        private bool _isUserLocationAvailable = false;

        public ICommand CenterOnUserLocationCommand { get; private set; }

        public MapViewModel(IPlaceService placeService, IUserService userService)
        {
            _placeService = placeService;
            _userService = userService;

            // Initialize command for centering on user location
            CenterOnUserLocationCommand = new Command(
                execute: async () => await ExecuteCenterOnUserLocationAsync(),
                canExecute: () => _isUserLocationAvailable
            );
        }

        public string Title
        {
            get => _title;
            set { _title = value; OnPropertyChanged(); }
        }

        public List<PlaceOfPower> Places
        {
            get => _places;
            set { _places = value; OnPropertyChanged(); }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        public PlaceOfPower? SelectedPlace
        {
            get => _selectedPlace;
            set { _selectedPlace = value; OnPropertyChanged(); }
        }

        public string SelectedPlaceTitle
        {
            get => _selectedPlaceTitle;
            set { _selectedPlaceTitle = value; OnPropertyChanged(); }
        }

        public bool IsDragging
        {
            get => _isDraggingPlace;
            set { _isDraggingPlace = value; OnPropertyChanged(); }
        }

        public double? UserLatitude
        {
            get => _userLatitude;
            set { _userLatitude = value; OnPropertyChanged(); }
        }

        public double? UserLongitude
        {
            get => _userLongitude;
            set { _userLongitude = value; OnPropertyChanged(); }
        }

        public bool IsUserLocationAvailable
        {
            get => _isUserLocationAvailable;
            set 
            { 
                _isUserLocationAvailable = value; 
                OnPropertyChanged();
                // Update command can execute state
                if (CenterOnUserLocationCommand is Command cmd)
                {
                    cmd.ChangeCanExecute();
                }
            }
        }

        /// <summary>
        /// Load places belonging to the current user from the service.
        /// Only displays places where UserId matches the current user's email.
        /// </summary>
        public async Task LoadPlacesAsync()
        {
            IsLoading = true;
            try
            {
                System.Diagnostics.Debug.WriteLine($"[MapViewModel] Loading places for current user...");
                
                // Get current user
                var currentUser = await _userService.LoadUserAsync();
                var userId = currentUser?.Email;

                if (string.IsNullOrWhiteSpace(userId))
                {
                    System.Diagnostics.Debug.WriteLine($"[MapViewModel] No user is logged in");
                    Places = new List<PlaceOfPower>();
                    return;
                }

                // Load places for this user only
                Places = await _placeService.LoadPlacesByUserAsync(userId) ?? new List<PlaceOfPower>();
                System.Diagnostics.Debug.WriteLine($"[MapViewModel] Loaded {Places.Count} places for user '{userId}'");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MapViewModel] Error loading places: {ex}");
                Places = new List<PlaceOfPower>();
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// Add a place to the in-memory collection and notify listeners.
        /// The place must belong to the current user.
        /// </summary>
        public void AddPlace(PlaceOfPower place)
        {
            if (place != null)
            {
                var updated = new List<PlaceOfPower>(Places) { place };
                Places = updated;
                System.Diagnostics.Debug.WriteLine($"[MapViewModel] Place added to map: {place.Title}, UserId={place.UserId}");
                PlaceAdded?.Invoke(this, place);
            }
        }

        /// <summary>
        /// Remove a place from the in-memory collection.
        /// </summary>
        public void RemovePlace(Guid placeId)
        {
            var place = Places.FirstOrDefault(p => p.Id == placeId);
            if (place != null)
            {
                var updated = new List<PlaceOfPower>(Places);
                updated.Remove(place);
                Places = updated;
                System.Diagnostics.Debug.WriteLine($"[MapViewModel] Place removed from map: {place.Title}");
                PlaceRemoved?.Invoke(this, place);
            }
        }

        /// <summary>
        /// Select a place and show the delete button.
        /// </summary>
        public void SelectPlace(PlaceOfPower place)
        {
            SelectedPlace = place;
            SelectedPlaceTitle = place?.Title ?? string.Empty;
            System.Diagnostics.Debug.WriteLine($"[MapViewModel] Place selected: {place?.Title}");
        }

        /// <summary>
        /// Deselect the current place and hide the delete button.
        /// </summary>
        public void DeselectPlace()
        {
            SelectedPlace = null;
            SelectedPlaceTitle = string.Empty;
            System.Diagnostics.Debug.WriteLine($"[MapViewModel] Place deselected");
        }

        /// <summary>
        /// Delete the selected place.
        /// Returns true if deletion was successful, false otherwise.
        /// </summary>
        public async Task<bool> DeleteSelectedPlaceAsync()
        {
            if (SelectedPlace == null)
            {
                System.Diagnostics.Debug.WriteLine($"[MapViewModel] No place selected for deletion");
                return false;
            }

            try
            {
                System.Diagnostics.Debug.WriteLine($"[MapViewModel] Deleting selected place: {SelectedPlace.Title} (ID: {SelectedPlace.Id})");

                // Delete from service (removes from JSON)
                await _placeService.DeletePlaceAsync(SelectedPlace.Id);

                // Remove from in-memory collection
                RemovePlace(SelectedPlace.Id);

                // Clear selection
                DeselectPlace();

                System.Diagnostics.Debug.WriteLine($"[MapViewModel] Place successfully deleted");
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MapViewModel] Error deleting place: {ex}");
                return false;
            }
        }

        /// <summary>
        /// Update the coordinates of a place after dragging.
        /// Returns true if update was successful, false otherwise.
        /// </summary>
        public async Task<bool> UpdatePlaceCoordinatesAsync(Guid placeId, double latitude, double longitude)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[MapViewModel] Updating coordinates for place ID: {placeId} to lat={latitude}, lon={longitude}");

                // Update in service (saves to JSON)
                await _placeService.UpdatePlaceCoordinatesAsync(placeId, latitude, longitude);

                // Update in-memory collection
                var place = Places.FirstOrDefault(p => p.Id == placeId);
                if (place != null)
                {
                    place.Latitude = latitude;
                    place.Longitude = longitude;
                    
                    // If this is the selected place, update the selection reference
                    if (SelectedPlace?.Id == placeId)
                    {
                        SelectedPlace = place;
                    }
                    
                    System.Diagnostics.Debug.WriteLine($"[MapViewModel] Coordinates updated for place: {place.Title}");
                }

                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MapViewModel] Error updating place coordinates: {ex}");
                return false;
            }
        }

        // Event fired when a new place is added
        public event EventHandler<PlaceOfPower>? PlaceAdded;

        // Event fired when a place is removed
        public event EventHandler<PlaceOfPower>? PlaceRemoved;

        // Event fired when map should center on a specific place
        public event EventHandler<PlaceOfPower>? CenterMapOnPlace;

        // Event fired when map should center on user location
        public event EventHandler<(double Latitude, double Longitude)>? CenterMapOnUserLocation;

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        /// <summary>
        /// Set user location coordinates. Called from MapPage when location is obtained.
        /// </summary>
        public void SetUserLocation(double latitude, double longitude)
        {
            UserLatitude = latitude;
            UserLongitude = longitude;
            IsUserLocationAvailable = true;
            System.Diagnostics.Debug.WriteLine($"[MapViewModel] User location set: {latitude}, {longitude}");
        }

        /// <summary>
        /// Execute center on user location command.
        /// Gets the CURRENT user location (not the cached one) and centers the map.
        /// Clears any selected place and fires event to center map.
        /// </summary>
        private async Task ExecuteCenterOnUserLocationAsync()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[MapViewModel] Getting current user location...");

                // Check location permission
                var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                if (status != PermissionStatus.Granted)
                {
                    System.Diagnostics.Debug.WriteLine($"[MapViewModel] Location permission not granted");
                    return;
                }

                // Get CURRENT location (not cached)
                var location = await Geolocation.Default.GetLocationAsync(
                    new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10)));

                if (location == null)
                {
                    System.Diagnostics.Debug.WriteLine($"[MapViewModel] Could not get current location");
                    return;
                }

                var latitude = location.Latitude;
                var longitude = location.Longitude;

                // Validate coordinates
                if (double.IsNaN(latitude) || double.IsNaN(longitude))
                {
                    System.Diagnostics.Debug.WriteLine($"[MapViewModel] Invalid location coordinates: {latitude}, {longitude}");
                    return;
                }

                System.Diagnostics.Debug.WriteLine($"[MapViewModel] Got CURRENT user location: {latitude}, {longitude}");

                // Update stored location
                UserLatitude = latitude;
                UserLongitude = longitude;

                // Clear any selected place
                DeselectPlace();

                // Fire event to center map on the CURRENT location
                CenterMapOnUserLocation?.Invoke(this, (latitude, longitude));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MapViewModel] Error getting current location: {ex}");
            }
        }

        /// <summary>
        /// Set the PlaceId for navigation and trigger map centering.
        /// Called from MapPage.xaml.cs when query parameter is received.
        /// </summary>
        public async Task SetNavigationPlaceIdAsync(string placeIdString)
        {
            if (string.IsNullOrEmpty(placeIdString))
            {
                return;
            }

            try
            {
                if (Guid.TryParse(placeIdString, out var placeId))
                {
                    _navigationPlaceId = placeId;
                    System.Diagnostics.Debug.WriteLine($"[MapViewModel] Navigation PlaceId set: {placeId}");

                    // Find the place in the loaded places
                    var place = Places.FirstOrDefault(p => p.Id == placeId);
                    if (place != null)
                    {
                        System.Diagnostics.Debug.WriteLine($"[MapViewModel] Found place for navigation: {place.Title}");
                        
                        // Select the place
                        SelectPlace(place);
                        
                        // Fire event to center map on this place
                        CenterMapOnPlace?.Invoke(this, place);
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"[MapViewModel] Place not found for ID: {placeId}");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MapViewModel] Error setting navigation place ID: {ex}");
            }
        }
    }
}
