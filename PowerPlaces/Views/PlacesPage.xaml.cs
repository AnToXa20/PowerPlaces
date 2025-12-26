using Microsoft.Maui.Controls;
using PowerPlaces.Models;
using PowerPlaces.ViewModels;

namespace PowerPlaces.Views
{
    /// <summary>
    /// PlacesPage displays a list of all Places of Power with photos, titles, and descriptions.
    /// Uses CollectionView with MVVM binding to PlacesViewModel.
    /// Tapping on an item navigates to EditPlacePage.
    /// </summary>
    public partial class PlacesPage : ContentPage
    {
        private readonly PlacesViewModel _viewModel;

        public PlacesPage(PlacesViewModel viewModel)
        {
            InitializeComponent();
            
            // Set ViewModel for MVVM binding
            _viewModel = viewModel;
            BindingContext = _viewModel;
        }

        /// <summary>
        /// Load places from JSON when the page appears.
        /// </summary>
        protected override async void OnAppearing()
        {
            base.OnAppearing();
            System.Diagnostics.Debug.WriteLine($"[PlacesPage] OnAppearing - starting to load places");
            await _viewModel.LoadPlacesAsync();
            System.Diagnostics.Debug.WriteLine($"[PlacesPage] OnAppearing - finished loading places. Count: {_viewModel.Places.Count}");
        }

        /// <summary>
        /// Handle Edit button click - navigate to EditPlacePage with the selected place.
        /// The Edit button is on each CollectionView item, so the sender is the Button
        /// and CommandParameter is the PlaceOfPower object.
        /// </summary>
        private async void OnEditPlaceClicked(object sender, EventArgs e)
        {
            try
            {
                // Get the button that was clicked
                if (sender is Button button && button.CommandParameter is PlaceOfPower placeToEdit)
                {
                    System.Diagnostics.Debug.WriteLine($"[PlacesPage] Edit button clicked for place: {placeToEdit.Title}");
                    
                    // Create EditPlacePage instance
                    var editPage = new EditPlacePage();
                    editPage.SetupPage(placeToEdit, _viewModel);
                    
                    // Navigate to EditPlacePage with animation
                    await Navigation.PushAsync(editPage);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesPage] Error navigating to edit page: {ex}");
                await DisplayAlert("Error", "Failed to open edit page", "OK");
            }
        }

        /// <summary>
        /// Handle Delete button click - confirm and delete the place from JSON.
        /// </summary>
        private async void OnDeletePlaceClicked(object sender, EventArgs e)
        {
            try
            {
                // Get the button that was clicked
                if (sender is Button button && button.CommandParameter is PlaceOfPower placeToDelete)
                {
                    System.Diagnostics.Debug.WriteLine($"[PlacesPage] Delete button clicked for place: {placeToDelete.Title}");
                    
                    // Show confirmation dialog
                    bool confirm = await DisplayAlert(
                        "Delete Place",
                        $"Are you sure you want to delete '{placeToDelete.Title}'? This action cannot be undone.",
                        "Delete",
                        "Cancel");

                    if (confirm)
                    {
                        // Delete via PlacesViewModel (which updates JSON and refreshes CollectionView)
                        await _viewModel.DeletePlaceAsync(placeToDelete);
                        
                        System.Diagnostics.Debug.WriteLine($"[PlacesPage] Place deleted successfully: {placeToDelete.Title}");
                        await DisplayAlert("Success", "Place deleted successfully", "OK");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesPage] Error deleting place: {ex}");
                await DisplayAlert("Error", "Failed to delete place", "OK");
            }
        }
    }
}



