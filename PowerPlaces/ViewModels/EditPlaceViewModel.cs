using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using PowerPlaces.Models;
using PowerPlaces.Services;
using Microsoft.Maui.Controls;

namespace PowerPlaces.ViewModels
{
    /// <summary>
    /// ViewModel for editing a place of power.
    /// Handles loading, modifying, and persisting changes to a single place.
    /// Supports photo picking with MediaPicker.
    /// Verifies that the current user owns the place before allowing edits.
    /// </summary>
    public class EditPlaceViewModel : INotifyPropertyChanged
    {
        private readonly IUserService _userService;
        private PlaceOfPower _currentPlace;
        private string _tagsString = string.Empty;
        private string _locationInfo = string.Empty;
        private bool _isBusy = false;

        public EditPlaceViewModel(PlaceOfPower place, IUserService userService)
        {
            _userService = userService;
            _currentPlace = place ?? new PlaceOfPower();
            UpdateFromPlace();
            PickPhotoCommand = new Command(async () => await PickPhotoAsync(), () => !IsBusy);
        }

        /// <summary>
        /// The place being edited - bound to XAML fields.
        /// </summary>
        public PlaceOfPower CurrentPlace
        {
            get => _currentPlace;
            set { _currentPlace = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Tags as a comma-separated string for the Entry field.
        /// </summary>
        public string TagsString
        {
            get => _tagsString;
            set { _tagsString = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Formatted location info for display.
        /// </summary>
        public string LocationInfo
        {
            get => _locationInfo;
            set { _locationInfo = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Indicates if operations are in progress (photo picking, etc).
        /// </summary>
        public bool IsBusy
        {
            get => _isBusy;
            set 
            { 
                _isBusy = value; 
                OnPropertyChanged();
                ((Command)PickPhotoCommand).ChangeCanExecute();
            }
        }

        /// <summary>
        /// Command for picking a photo from device gallery.
        /// </summary>
        public ICommand PickPhotoCommand { get; }

        /// <summary>
        /// Update internal properties from the current place.
        /// </summary>
        private void UpdateFromPlace()
        {
            if (_currentPlace != null)
            {
                // Convert tags list to comma-separated string
                TagsString = string.Join(", ", _currentPlace.Tags ?? new List<string>());
                
                // Format location info
                LocationInfo = $"Latitude: {_currentPlace.Latitude:F6}\nLongitude: {_currentPlace.Longitude:F6}";
            }
        }

        /// <summary>
        /// Pick a photo from the device gallery and copy it to app's local storage.
        /// </summary>
        private async Task PickPhotoAsync()
        {
            try
            {
                IsBusy = true;
                var result = await MediaPicker.Default.PickPhotoAsync();
                
                if (result != null)
                {
                    var sourcePath = result.FullPath;
                    
                    // Create Photos folder in AppDataDirectory
                    var appDataDir = FileSystem.AppDataDirectory;
                    var photosDir = Path.Combine(appDataDir, "Photos");
                    if (!Directory.Exists(photosDir))
                    {
                        Directory.CreateDirectory(photosDir);
                    }
                    
                    // Generate unique filename
                    var fileName = $"place_{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}_{Guid.NewGuid():N}.jpg";
                    var destPath = Path.Combine(photosDir, fileName);
                    
                    // Copy file to AppDataDirectory
                    if (File.Exists(sourcePath))
                    {
                        File.Copy(sourcePath, destPath, overwrite: true);
                        CurrentPlace.PhotoPath = destPath;
                        
                        System.Diagnostics.Debug.WriteLine($"[EditPlaceViewModel] Photo copied to: {destPath}");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EditPlaceViewModel] Error picking photo: {ex}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// Update the place object from the UI fields.
        /// Called before saving.
        /// </summary>
        public void UpdatePlace()
        {
            if (_currentPlace != null)
            {
                // Parse tags from comma-separated string
                _currentPlace.Tags = string.IsNullOrWhiteSpace(TagsString)
                    ? new List<string>()
                    : TagsString
                        .Split(',')
                        .Select(t => t.Trim())
                        .Where(t => !string.IsNullOrEmpty(t))
                        .ToList();
            }
        }

        /// <summary>
        /// Validation result containing success flag and error message.
        /// </summary>
        public class ValidationResult
        {
            public bool IsValid { get; set; }
            public string? ErrorMessage { get; set; }
        }

        /// <summary>
        /// Validate the place before saving.
        /// Also checks that the current user owns this place.
        /// </summary>
        public async Task<ValidationResult> ValidateAsync()
        {
            if (_currentPlace == null)
            {
                return new ValidationResult 
                { 
                    IsValid = false, 
                    ErrorMessage = "Place data is missing" 
                };
            }

            if (string.IsNullOrWhiteSpace(_currentPlace.Title))
            {
                return new ValidationResult 
                { 
                    IsValid = false, 
                    ErrorMessage = "Title is required" 
                };
            }

            // Verify current user owns this place
            try
            {
                var currentUser = await _userService.LoadUserAsync();
                if (!_currentPlace.UserId.Equals(currentUser?.Email, StringComparison.OrdinalIgnoreCase))
                {
                    System.Diagnostics.Debug.WriteLine($"[EditPlaceViewModel] Access denied: User does not own place");
                    return new ValidationResult 
                    { 
                        IsValid = false, 
                        ErrorMessage = "You don't have permission to edit this place." 
                    };
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EditPlaceViewModel] Error in ValidateAsync: {ex}");
                return new ValidationResult 
                { 
                    IsValid = false, 
                    ErrorMessage = $"Error verifying ownership: {ex.Message}" 
                };
            }

            return new ValidationResult { IsValid = true };
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
