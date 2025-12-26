using Microsoft.Maui.Controls;
using PowerPlaces.ViewModels;
using PowerPlaces.Services;

namespace PowerPlaces.Views
{
    /// <summary>
    /// AccountPage allows users to register, login, and manage their account.
    /// 
    /// Features:
    /// - Two tabs: Login and Registration (hidden when logged in)
    /// - Shows logout option when user is logged in
    /// - On successful login: triggers Shell re-initialization
    /// - On logout: user session is cleared, MainPage is reset
    /// 
    /// Navigation logic is handled by AccountViewModel and AppShell.
    /// This page is simple and doesn't manage complex Shell state.
    /// </summary>
    public partial class AccountPage : ContentPage
    {
        private readonly AccountViewModel _viewModel;

        public AccountPage()
        {
            InitializeComponent();
            
            // Get or create ViewModel from binding context
            _viewModel = (BindingContext as AccountViewModel) ?? new AccountViewModel();
            
            // Subscribe to events
            _viewModel.LoginCompleted += OnLoginCompleted;
            _viewModel.RegistrationCompleted += OnRegistrationCompleted;
            _viewModel.LogoutCompleted += OnLogoutCompleted;
        }

        /// <summary>
        /// Handle successful login.
        /// After login, the AccountViewModel has already saved the user to user.json.
        /// Now we trigger app restart to load the main app properly.
        /// </summary>
        private void OnLoginCompleted(object? sender, EventArgs e)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("[AccountPage] Login completed");
                
                // CRITICAL: Reset MainPage to initialize AppShell fresh
                // This ensures the app detects the logged-in user and shows tabs
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    Application.Current!.MainPage = new AppShell();
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AccountPage] Error handling login: {ex}");
            }
        }

        /// <summary>
        /// Handle successful registration.
        /// User is now registered but not logged in.
        /// Show success message and let them log in next.
        /// </summary>
        private async void OnRegistrationCompleted(object? sender, EventArgs e)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("[AccountPage] Registration completed");
                
                // Show success message
                await DisplayAlert("Success", "Registration successful! Please log in with your credentials.", "OK");
                
                // ViewModel automatically switches to Login tab
                // User can now log in using the same page
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AccountPage] Error handling registration: {ex}");
            }
        }

        /// <summary>
        /// Handle logout completion.
        /// This event is fired from AccountViewModel after user.json is deleted.
        /// The AppShell will handle the MainPage reset (see AppShell.xaml.cs).
        /// </summary>
        private async void OnLogoutCompleted(object? sender, EventArgs e)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("[AccountPage] Logout completed");
                
                // Show confirmation message
                await DisplayAlert("Logged Out", "You have been successfully logged out.", "OK");
                
                // MainPage reset is handled by AppShell's logout handler
                // which calls: Application.Current.MainPage = new AppShell()
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AccountPage] Error handling logout: {ex}");
            }
        }
    }
}

