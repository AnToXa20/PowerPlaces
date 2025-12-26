using PowerPlaces.Models;
using PowerPlaces.ViewModels;
using PowerPlaces.Services;

namespace PowerPlaces.Views;

/// <summary>
/// EditPlacePage allows users to modify an existing Place of Power.
/// Displays all fields for editing, handles photo changes, and persists changes.
/// Only allows editing if the current user owns the place.
/// </summary>
public partial class EditPlacePage : ContentPage
{
    private EditPlaceViewModel _viewModel;
    private PlacesViewModel _parentViewModel;
    private PlaceOfPower _originalPlace;

    /// <summary>
    /// Empty constructor required for XAML compilation.
    /// Parameters will be set via SetupPage method.
    /// </summary>
    public EditPlacePage()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Setup method called from PlacesPage before navigation.
    /// </summary>
    public void SetupPage(PlaceOfPower place, PlacesViewModel parentViewModel)
    {
        // Store references
        _originalPlace = place ?? new PlaceOfPower();
        _parentViewModel = parentViewModel;

        // Create a copy to edit without modifying the original until saved
        var placeCopy = new PlaceOfPower
        {
            Id = _originalPlace.Id,
            Title = _originalPlace.Title,
            Description = _originalPlace.Description,
            Latitude = _originalPlace.Latitude,
            Longitude = _originalPlace.Longitude,
            PhotoPath = _originalPlace.PhotoPath,
            CreatedAt = _originalPlace.CreatedAt,
            Tags = new List<string>(_originalPlace.Tags ?? new List<string>()),
            UserId = _originalPlace.UserId  // Preserve user ownership
        };

        // Get IUserService from DI container
        var userService = MauiProgram.ServiceProvider?.GetService<IUserService>() ?? new UserService();

        // Create ViewModel with the copy and user service
        _viewModel = new EditPlaceViewModel(placeCopy, userService);
        BindingContext = _viewModel;
    }

    /// <summary>
    /// Save changes to the place.
    /// </summary>
    private async void OnSaveClicked(object sender, EventArgs e)
    {
        try
        {
            // Update place object from UI fields
            _viewModel.UpdatePlace();

            // Validate (including user ownership check)
            var validationResult = await _viewModel.ValidateAsync();
            if (!validationResult.IsValid)
            {
                await DisplayAlert("Validation Error", validationResult.ErrorMessage ?? "Validation failed", "OK");
                return;
            }

            // Show loading indicator
            IsBusy = true;

            // Update via parent ViewModel (which saves to JSON)
            await _parentViewModel.UpdatePlaceAsync(_viewModel.CurrentPlace);

            await DisplayAlert("Success", "Place updated successfully", "OK");

            // Navigate back to PlacesPage
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Failed to save: {ex.Message}", "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Delete the place after confirmation.
    /// </summary>
    private async void OnDeleteClicked(object sender, EventArgs e)
    {
        try
        {
            bool confirm = await DisplayAlert(
                "Confirm Delete",
                "Are you sure you want to delete this place? This cannot be undone.",
                "Delete",
                "Cancel");

            if (!confirm) return;

            IsBusy = true;

            // Delete via parent ViewModel (which saves to JSON)
            await _parentViewModel.DeletePlaceAsync(_viewModel.CurrentPlace);

            await DisplayAlert("Success", "Place deleted successfully", "OK");

            // Navigate back to PlacesPage
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Failed to delete: {ex.Message}", "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Cancel editing and go back without saving.
    /// </summary>
    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}
