using PowerPlaces.ViewModels;
using PowerPlaces.Services;
using PowerPlaces.Models;

namespace PowerPlaces.Views;

/// <summary>
/// Modal page for adding a new place of power.
/// Receives latitude and longitude in the constructor,
/// binds to AddPlaceViewModel.
/// </summary>
public partial class AddPlacePage : ContentPage
{
    private readonly AddPlaceViewModel _viewModel;
    public event EventHandler<PlaceOfPower>? PlaceSaved;

    public AddPlacePage(double latitude, double longitude, IPlaceService placeService, IUserService userService)
    {
        InitializeComponent();

        _viewModel = new AddPlaceViewModel(placeService, userService);
        _viewModel.Latitude = latitude;
        _viewModel.Longitude = longitude;

        // Hook up the PlaceSaved event to close the modal
        _viewModel.PlaceSaved += async (s, place) =>
        {
            PlaceSaved?.Invoke(this, place);
            await Navigation.PopModalAsync();
        };

        BindingContext = _viewModel;
    }

    private async void OnCancelButtonClicked(object sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}
