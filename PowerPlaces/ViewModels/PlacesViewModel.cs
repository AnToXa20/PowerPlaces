using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using PowerPlaces.Models;
using PowerPlaces.Services;

namespace PowerPlaces.ViewModels
{
    /// <summary>
    /// ViewModel for the PlacesPage.
    /// Manages the list of places loaded from JSON for the currently logged-in user, with binding support.
    /// Only displays places created by the current user.
    /// </summary>
    public class PlacesViewModel : INotifyPropertyChanged
    {
        private readonly IPlaceService _placeService;
        private readonly IUserService _userService;
        private ObservableCollection<PlaceOfPower> _places;
        private bool _isLoading = false;
        private bool _isEmpty = true;

        public ICommand SelectPlaceCommand { get; private set; }

        public PlacesViewModel(IPlaceService placeService, IUserService userService)
        {
            _placeService = placeService;
            _userService = userService;
            _places = new ObservableCollection<PlaceOfPower>();

            // Initialize command for selecting a place and navigating to map
            SelectPlaceCommand = new Command<PlaceOfPower>(async (place) => await NavigateToMapAsync(place));
        }

        /// <summary>
        /// ObservableCollection of places belonging to the current user - binds to CollectionView.
        /// </summary>
        public ObservableCollection<PlaceOfPower> Places
        {
            get => _places;
            set { _places = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Indicates if data is currently being loaded.
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Indicates if the places list is empty (for showing empty state).
        /// </summary>
        public bool IsEmpty
        {
            get => _isEmpty;
            set { _isEmpty = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Load places for the currently logged-in user from PlacesService and populate the ObservableCollection.
        /// Only shows places where UserId matches the current user's email.
        /// Validates that photo files exist before adding to collection.
        /// </summary>
        public async Task LoadPlacesAsync()
        {
            IsLoading = true;
            try
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] Loading places for current user...");
                
                // Get current user
                var currentUser = await _userService.LoadUserAsync();
                var userId = currentUser?.Email;

                if (string.IsNullOrWhiteSpace(userId))
                {
                    System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] No user is logged in");
                    Places.Clear();
                    IsEmpty = true;
                    return;
                }

                // Load places for this user only
                var places = await _placeService.LoadPlacesByUserAsync(userId) ?? new List<PlaceOfPower>();
                
                System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] Loaded {places.Count} places for user '{userId}'");
                
                // Clear and repopulate ObservableCollection
                Places.Clear();
                foreach (var place in places)
                {
                    // Validate photo path - resolve relative paths and check existence
                    ValidatePhotoPath(place);
                    
                    System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] Adding place to collection: {place.Title}, UserId={place.UserId}, PhotoPath={place.PhotoPath}");
                    Places.Add(place);
                }

                // Update empty state
                IsEmpty = Places.Count == 0;
                
                System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] PlacesCollection now contains {Places.Count} items");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] Error loading places: {ex}");
                IsEmpty = true;
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// Validate and fix photo paths for a place.
        /// Converts relative paths to absolute paths using AppDataDirectory.
        /// Sets PhotoPath to empty if file doesn't exist.
        /// </summary>
        private void ValidatePhotoPath(PlaceOfPower place)
        {
            if (place == null || string.IsNullOrWhiteSpace(place.PhotoPath))
            {
                return;
            }

            var photoPath = place.PhotoPath.Trim();

            // If path is relative (not rooted), combine with AppDataDirectory
            if (!Path.IsPathRooted(photoPath))
            {
                photoPath = Path.Combine(FileSystem.AppDataDirectory, photoPath);
            }

            // Check if file exists
            if (File.Exists(photoPath))
            {
                // Update place with valid absolute path if it was relative
                if (!Path.IsPathRooted(place.PhotoPath))
                {
                    place.PhotoPath = photoPath;
                }
                System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] Photo exists: {photoPath}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] Photo file not found: {photoPath}. Clearing PhotoPath.");
                place.PhotoPath = string.Empty;
            }
        }

        /// <summary>
        /// Delete a place from the collection and service (only if current user owns it).
        /// </summary>
        public async Task DeletePlaceAsync(PlaceOfPower place)
        {
            if (place == null) return;

            try
            {
                // Verify current user owns this place
                var currentUser = await _userService.LoadUserAsync();
                if (!place.UserId.Equals(currentUser?.Email, StringComparison.OrdinalIgnoreCase))
                {
                    System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] Access denied: User does not own this place");
                    throw new UnauthorizedAccessException("You don't have permission to delete this place.");
                }

                Places.Remove(place);
                
                // Save the updated list
                var updatedList = Places.ToList();
                await _placeService.SavePlacesAsync(updatedList);
                
                IsEmpty = Places.Count == 0;
                System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] Place deleted: {place.Title}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] Error deleting place: {ex}");
                // Reload to restore the deleted item if deletion failed
                await LoadPlacesAsync();
            }
        }

        /// <summary>
        /// Update an existing place in the collection and service (only if current user owns it).
        /// </summary>
        public async Task UpdatePlaceAsync(PlaceOfPower updatedPlace)
        {
            if (updatedPlace == null) return;

            try
            {
                // Verify current user owns this place
                var currentUser = await _userService.LoadUserAsync();
                if (!updatedPlace.UserId.Equals(currentUser?.Email, StringComparison.OrdinalIgnoreCase))
                {
                    System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] Access denied: User does not own this place");
                    throw new UnauthorizedAccessException("You don't have permission to edit this place.");
                }

                // Find and replace in collection
                var index = Places.IndexOf(Places.FirstOrDefault(p => p.Id == updatedPlace.Id));
                if (index >= 0)
                {
                    Places[index] = updatedPlace;
                }

                // Save the updated list
                var updatedList = Places.ToList();
                await _placeService.SavePlacesAsync(updatedList);
                System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] Place updated: {updatedPlace.Title}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] Error updating place: {ex}");
                // Reload to restore if update failed
                await LoadPlacesAsync();
            }
        }

        /// <summary>
        /// Navigate to MapPage with the selected place ID as a query parameter.
        /// This centers the map on the selected place.
        /// </summary>
        private async Task NavigateToMapAsync(PlaceOfPower place)
        {
            if (place == null) return;

            try
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] Navigating to map for place: {place.Title} (ID: {place.Id})");
                
                // Navigate to map with query parameter
                var navigationParameter = new Dictionary<string, object>
                {
                    { "placeId", place.Id.ToString() }
                };

                await Shell.Current.GoToAsync($"map?placeId={place.Id}", navigationParameter);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesViewModel] Error navigating to map: {ex}");
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
