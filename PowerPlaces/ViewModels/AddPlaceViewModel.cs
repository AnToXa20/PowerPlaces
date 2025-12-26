using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using PowerPlaces.Models;
using PowerPlaces.Services;
using System.Globalization;
using Microsoft.Maui.Controls;
using System.Linq;
using System.Text.Json;

namespace PowerPlaces.ViewModels
{
    /// <summary>
    /// ViewModel for adding a new place of power.
    /// Handles form validation, photo picking, and saving to the service.
    /// Automatically assigns the current logged-in user to the place.
    /// </summary>
    public class  AddPlaceViewModel : INotifyPropertyChanged
    {
        private readonly IPlaceService _placeService;
        private readonly IUserService _userService;
        private string _title = string.Empty;
        private string _description = string.Empty;
        private string _tags = string.Empty;
        private string _photoPath = string.Empty;
        private bool _isBusy = false;
        private bool _isFormValid = false;
        private double _latitude;
        private double _longitude;

        public AddPlaceViewModel(IPlaceService placeService, IUserService userService)
        {
            _placeService = placeService;
            _userService = userService;
            SaveCommand = new Command(async () => await SavePlaceAsync(), () => !IsBusy && IsFormValid);
            PickPhotoCommand = new Command(async () => await PickPhotoAsync(), () => !IsBusy);
            TakePhotoCommand = new Command(async () => await TakePhotoAsync(), () => !IsBusy);
        }

        public string Title
        {
            get => _title;
            set { _title = value; OnPropertyChanged(); ValidateForm(); }
        }

        public string Description
        {
            get => _description;
            set { _description = value; OnPropertyChanged(); }
        }

        public string Tags
        {
            get => _tags;
            set { _tags = value; OnPropertyChanged(); }
        }

        public string PhotoPath
        {
            get => _photoPath;
            set { _photoPath = value; OnPropertyChanged(); }
        }

        public bool IsBusy
        {
            get => _isBusy;
            set 
            { 
                _isBusy = value; 
                OnPropertyChanged();
                ((Command)SaveCommand).ChangeCanExecute();
                ((Command)PickPhotoCommand).ChangeCanExecute();
            }
        }

        public bool IsFormValid
        {
            get => _isFormValid;
            set { _isFormValid = value; OnPropertyChanged(); ((Command)SaveCommand).ChangeCanExecute(); }
        }

        public double Latitude
        {
            get => _latitude;
            set { _latitude = value; OnPropertyChanged(); }
        }

        public double Longitude
        {
            get => _longitude;
            set { _longitude = value; OnPropertyChanged(); }
        }

        public ICommand SaveCommand { get; }
        public ICommand PickPhotoCommand { get; }
        public ICommand TakePhotoCommand { get; }

        /// <summary>
        /// Validate that the Title field is not empty.
        /// </summary>
        private void ValidateForm()
        {
            IsFormValid = !string.IsNullOrWhiteSpace(_title);
        }

        /// <summary>
        /// Save the place to the service and trigger a callback event.
        /// Automatically assigns the current logged-in user's email as UserId.
        /// </summary>
        public async Task SavePlaceAsync()
        {
            if (IsBusy || !IsFormValid) return;

            IsBusy = true;
            try
            {
                // Load current user to get their email
                var currentUser = await _userService.LoadUserAsync();
                var userId = currentUser?.Email ?? string.Empty;

                if (string.IsNullOrWhiteSpace(userId))
                {
                    System.Diagnostics.Debug.WriteLine($"[AddPlaceViewModel] Error: No user is logged in");
                    throw new InvalidOperationException("No user is logged in. Cannot create a place.");
                }

                var place = new PlaceOfPower
                {
                    Id = Guid.NewGuid(),
                    Title = Title.Trim(),
                    Description = Description.Trim(),
                    Latitude = Latitude,
                    Longitude = Longitude,
                    PhotoPath = PhotoPath,
                    CreatedAt = DateTime.UtcNow,
                    Tags = ParseTags(Tags),
                    UserId = userId  // Assign current user's email
                };

                System.Diagnostics.Debug.WriteLine($"[AddPlaceViewModel] Saving place: Title={place.Title}, UserId={place.UserId}, PhotoPath={place.PhotoPath}");
                
                await _placeService.AddPlaceAsync(place);
                
                System.Diagnostics.Debug.WriteLine($"[AddPlaceViewModel] Place saved successfully with ID: {place.Id} for user: {place.UserId}");
                
                PlaceSaved?.Invoke(this, place);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AddPlaceViewModel] Error saving place: {ex}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// Take a photo using the device camera and save it to app's local storage.
        /// </summary>
        private async Task TakePhotoAsync()
        {
            try
            {
                // Проверить, доступна ли камера
                if (!MediaPicker.Default.IsCaptureSupported)
                {
                    await Application.Current!.MainPage!.DisplayAlert("Ошибка", "Камера не поддерживается на этом устройстве", "OK");
                    return;
                }

                // Сделать фото
                var result = await MediaPicker.Default.CapturePhotoAsync();
                if (result != null)
                {
                    var sourcePath = result.FullPath;
                    
                    // Создать папку Photos в AppDataDirectory
                    var appDataDir = FileSystem.AppDataDirectory;
                    var photosDir = Path.Combine(appDataDir, "Photos");
                    if (!Directory.Exists(photosDir))
                    {
                        Directory.CreateDirectory(photosDir);
                    }
                    
                    // Генерировать уникальное имя файла
                    var fileName = $"place_camera_{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}_{Guid.NewGuid():N}.jpg";
                    var destPath = Path.Combine(photosDir, fileName);
                    
                    // Копировать файл в AppDataDirectory
                    if (File.Exists(sourcePath))
                    {
                        File.Copy(sourcePath, destPath, overwrite: true);
                        PhotoPath = destPath;
                        System.Diagnostics.Debug.WriteLine($"[AddPlaceViewModel] Photo taken and saved: {destPath}");
                    }
                }
            }
            catch (PermissionException ex)
            {
                await Application.Current!.MainPage!.DisplayAlert("Ошибка", $"Нет доступа к камере: {ex.Message}", "OK");
                System.Diagnostics.Debug.WriteLine($"[AddPlaceViewModel] Camera permission error: {ex}");
            }
            catch (Exception ex)
            {
                await Application.Current!.MainPage!.DisplayAlert("Ошибка", $"Ошибка при съёмке фото: {ex.Message}", "OK");
                System.Diagnostics.Debug.WriteLine($"[AddPlaceViewModel] Take photo error: {ex}");
            }
        }

        /// <summary>
        /// Pick a photo from the device gallery and copy it to app's local storage.
        /// FIXED: Now copies the photo to AppDataDirectory and stores the new path.
        /// </summary>
        private async Task PickPhotoAsync()
        {
            try
            {
                // Получить фото из галереи (временный путь из MediaPicker)
                var result = await MediaPicker.Default.PickPhotoAsync();
                if (result != null)
                {
                    var sourcePath = result.FullPath;  
                    // Пример: "/tmp/photo_xyz.jpg" или "/var/mobile/photo.jpg"
                    
                    // Создать папку Photos в AppDataDirectory
                    var appDataDir = FileSystem.AppDataDirectory;
                    var photosDir = Path.Combine(appDataDir, "Photos");
                    if (!Directory.Exists(photosDir))
                    {
                        Directory.CreateDirectory(photosDir);
                    }
                    
                    // Генерировать уникальное имя файла
                    var fileName = $"place_{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}_{Guid.NewGuid():N}.jpg";
                    var destPath = Path.Combine(photosDir, fileName);
                    
                    // Копировать файл в AppDataDirectory
                    if (File.Exists(sourcePath))
                    {
                        File.Copy(sourcePath, destPath, overwrite: true);
                        PhotoPath = destPath;
                        System.Diagnostics.Debug.WriteLine($"[AddPlaceViewModel] Photo picked and saved: {destPath}");
                    }
                }
            }
            catch (PermissionException ex)
            {
                await Application.Current!.MainPage!.DisplayAlert("Ошибка", $"Нет доступа к галерее: {ex.Message}", "OK");
                System.Diagnostics.Debug.WriteLine($"[AddPlaceViewModel] Gallery permission error: {ex}");
            }
            catch (Exception ex)
            {
                await Application.Current!.MainPage!.DisplayAlert("Ошибка", $"Ошибка при выборе фото: {ex.Message}", "OK");
                System.Diagnostics.Debug.WriteLine($"[AddPlaceViewModel] Pick photo error: {ex}");
            }
        }

        /// <summary>
        /// Parse comma-separated tags into a List<string>.
        /// </summary>
        private List<string> ParseTags(string tagsString)
        {
            if (string.IsNullOrWhiteSpace(tagsString))
                return new List<string>();

            return tagsString
                .Split(',')
                .Select(t => t.Trim())
                .Where(t => !string.IsNullOrEmpty(t))
                .ToList();
        }

        // Event fired when place is successfully saved
        public event EventHandler<PlaceOfPower>? PlaceSaved;

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        private async Task<List<PlaceOfPower>> LoadPlacesAsync()
        {
            var path = Path.Combine(FileSystem.AppDataDirectory, "places.json");
            if (!File.Exists(path))
                return new List<PlaceOfPower>();

            var json = await File.ReadAllTextAsync(path);
            if (string.IsNullOrWhiteSpace(json))
                return new List<PlaceOfPower>();

            return JsonSerializer.Deserialize<List<PlaceOfPower>>(json) ?? new List<PlaceOfPower>();
        }
    }
}
