using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Storage;
using PowerPlaces.Models;
using PowerPlaces.Services;

namespace PowerPlaces.ViewModels
{
    public class AccountViewModel : INotifyPropertyChanged
    {
        private string? _email;
        private string? _password;
        private string? _statusMessage;
        private string? _statusMessageColor;
        private bool _isLoading;
        private int _selectedTabIndex; // 0 = Login, 1 = Registration
        private bool _isLoggedIn; // Track login status
        private string? _currentUserEmail; // Store current user's email
        private readonly IUserService _userService;
        private readonly ISessionService _sessionService;

        public AccountViewModel()
        {
            // Use concrete services directly for simplicity; consider DI later
            _userService = new UserService();
            _sessionService = new SessionService();
            LoginCommand = new Command(async () => await LoginAsync());
            RegisterCommand = new Command(async () => await RegisterAsync());
            SelectLoginTabCommand = new Command(() => SelectedTabIndex = 0);
            SelectRegistrationTabCommand = new Command(() => SelectedTabIndex = 1);
            LogoutCommand = new Command(async () => await LogoutAsync());
            _selectedTabIndex = 0; // Start with Login tab
            
            // Check if user is already logged in
            _ = CheckLoginStatusAsync();
        }

        public AccountViewModel(IUserService userService, ISessionService? sessionService = null)
        {
            // Constructor for DI
            _userService = userService;
            _sessionService = sessionService ?? new SessionService();
            LoginCommand = new Command(async () => await LoginAsync());
            RegisterCommand = new Command(async () => await RegisterAsync());
            SelectLoginTabCommand = new Command(() => SelectedTabIndex = 0);
            SelectRegistrationTabCommand = new Command(() => SelectedTabIndex = 1);
            LogoutCommand = new Command(async () => await LogoutAsync());
            _selectedTabIndex = 0;
            
            // Check if user is already logged in
            _ = CheckLoginStatusAsync();
        }

        /// <summary>
        /// User email field (used for both login and registration).
        /// </summary>
        public string? Email
        {
            get => _email;
            set { _email = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// User password field (used for both login and registration).
        /// </summary>
        public string? Password
        {
            get => _password;
            set { _password = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Status message displayed to user (success or error).
        /// </summary>
        public string? StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Color of status message (Green for success, Red for error).
        /// </summary>
        public string? StatusMessageColor
        {
            get => _statusMessageColor;
            set { _statusMessageColor = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Loading indicator state during async operations.
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Currently selected tab (0 = Login, 1 = Registration).
        /// </summary>
        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set { _selectedTabIndex = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Indicates whether a user is currently logged in.
        /// Used to show/hide login/registration forms vs logout section.
        /// </summary>
        public bool IsLoggedIn
        {
            get => _isLoggedIn;
            set { _isLoggedIn = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Email of the currently logged-in user.
        /// Displayed in the logged-in status section.
        /// </summary>
        public string? CurrentUserEmail
        {
            get => _currentUserEmail;
            set { _currentUserEmail = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Command for login button.
        /// </summary>
        public ICommand LoginCommand { get; }

        /// <summary>
        /// Command for registration button.
        /// </summary>
        public ICommand RegisterCommand { get; }

        /// <summary>
        /// Command to switch to Login tab.
        /// </summary>
        public ICommand SelectLoginTabCommand { get; }

        /// <summary>
        /// Command to switch to Registration tab.
        /// </summary>
        public ICommand SelectRegistrationTabCommand { get; }

        /// <summary>
        /// Command for logout button.
        /// </summary>
        public ICommand LogoutCommand { get; }

        /// <summary>
        /// Check if a user is already logged in.
        /// Uses session data (Preferences) - NOT registration status.
        /// Registration and login are separate concepts.
        /// </summary>
        private async Task CheckLoginStatusAsync()
        {
            try
            {
                // Check session state, NOT registration existence
                bool isLoggedIn = await _sessionService.IsLoggedInAsync();
                
                if (isLoggedIn)
                {
                    var currentEmail = await _sessionService.GetCurrentUserEmailAsync();
                    IsLoggedIn = true;
                    CurrentUserEmail = currentEmail;
                    System.Diagnostics.Debug.WriteLine($"[AccountViewModel] User is logged in: {currentEmail}");
                    return;
                }
                
                IsLoggedIn = false;
                CurrentUserEmail = null;
                System.Diagnostics.Debug.WriteLine($"[AccountViewModel] No active login session");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AccountViewModel] Error checking login status: {ex}");
                IsLoggedIn = false;
            }
        }

        /// <summary>
        /// Login user with email and password.
        /// Verifies credentials against stored user.json.
        /// On success, stores login state in session (Preferences).
        /// </summary>
        private async Task LoginAsync()
        {
            try
            {
                IsLoading = true;
                StatusMessage = string.Empty;

                // Validate input
                if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
                {
                    StatusMessage = "Email and Password are required";
                    StatusMessageColor = "Red";
                    return;
                }

                System.Diagnostics.Debug.WriteLine($"[AccountViewModel] Attempting login for email: {Email}");

                // Verify credentials against stored user
                bool isValid = await _userService.VerifyCredentialsAsync(Email, Password);

                if (isValid)
                {
                    StatusMessage = "Login successful!";
                    StatusMessageColor = "Green";
                    
                    System.Diagnostics.Debug.WriteLine($"[AccountViewModel] Login successful for user: {Email}");
                    
                    // CRITICAL: Store login state in session (Preferences)
                    // This is separate from registration - marks user as actively logged in
                    await _sessionService.SetLoggedInAsync(Email);
                    
                    // Clear form fields
                    Email = string.Empty;
                    Password = string.Empty;
                    
                    // Update login status
                    IsLoggedIn = true;
                    CurrentUserEmail = Email;
                    
                    // Fire event to notify listeners (AppShell) that login is complete
                    LoginCompleted?.Invoke(this, EventArgs.Empty);
                }
                else
                {
                    StatusMessage = "Invalid email or password";
                    StatusMessageColor = "Red";
                    System.Diagnostics.Debug.WriteLine($"[AccountViewModel] Login failed - invalid credentials for: {Email}");
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
                StatusMessageColor = "Red";
                System.Diagnostics.Debug.WriteLine($"[AccountViewModel] Error during login: {ex}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// Register new user with email and password.
        /// CRITICAL: Registration does NOT auto-login the user.
        /// User must explicitly click "Login" after registration.
        /// </summary>
        private async Task RegisterAsync()
        {
            try
            {
                IsLoading = true;
                StatusMessage = string.Empty;

                // Validate input
                if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
                {
                    StatusMessage = "Email and Password are required";
                    StatusMessageColor = "Red";
                    return;
                }

                // Validate password length (minimum 6 characters)
                if (Password.Length < 6)
                {
                    StatusMessage = "Password must be at least 6 characters";
                    StatusMessageColor = "Red";
                    return;
                }

                // Validate email format (simple check)
                if (!Email.Contains("@"))
                {
                    StatusMessage = "Please enter a valid email";
                    StatusMessageColor = "Red";
                    return;
                }

                System.Diagnostics.Debug.WriteLine($"[AccountViewModel] Attempting registration for email: {Email}");

                // Check if email already exists
                bool emailExists = await _userService.IsEmailRegisteredAsync(Email);
                if (emailExists)
                {
                    StatusMessage = "Email already registered. Please log in or use a different email.";
                    StatusMessageColor = "Red";
                    System.Diagnostics.Debug.WriteLine($"[AccountViewModel] Registration failed - email already exists: {Email}");
                    return;
                }

                // Create and save new user
                var user = new User { Email = Email, Password = Password };
                
                try
                {
                    await _userService.SaveUserAsync(user);
                }
                catch (InvalidOperationException ex)
                {
                    // User already exists - this shouldn't happen after the check above,
                    // but handle it just in case of race condition
                    StatusMessage = ex.Message;
                    StatusMessageColor = "Red";
                    System.Diagnostics.Debug.WriteLine($"[AccountViewModel] Registration failed: {ex.Message}");
                    return;
                }

                StatusMessage = "Registration successful! Please log in.";
                StatusMessageColor = "Green";
                
                System.Diagnostics.Debug.WriteLine($"[AccountViewModel] User registered successfully: {Email}");
                
                // Clear form fields
                Email = string.Empty;
                Password = string.Empty;
                
                // Switch to Login tab after successful registration
                SelectedTabIndex = 0;
                
                // CRITICAL: Do NOT auto-login after registration
                // User must explicitly login
                // This is intentional - keeps registration and login separate
                
                // Fire event to notify listeners that registration is complete
                RegistrationCompleted?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
                StatusMessageColor = "Red";
                System.Diagnostics.Debug.WriteLine($"[AccountViewModel] Error during registration: {ex}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// Log out the current user.
        /// Clears session state (Preferences) but keeps user.json.
        /// This allows user to log in again without re-registering.
        /// </summary>
        private async Task LogoutAsync()
        {
            try
            {
                IsLoading = true;
                
                System.Diagnostics.Debug.WriteLine($"[AccountViewModel] Logging out user: {CurrentUserEmail}");
                
                // Clear session state (Preferences)
                // NOTE: We keep user.json intact - only logout, don't delete user data
                await _sessionService.ClearSessionAsync();
                
                // Reset login state
                IsLoggedIn = false;
                CurrentUserEmail = null;
                Email = string.Empty;
                Password = string.Empty;
                StatusMessage = string.Empty;
                SelectedTabIndex = 0; // Show Login tab
                
                System.Diagnostics.Debug.WriteLine($"[AccountViewModel] User logged out successfully");
                
                // Fire event to notify listeners (AppShell) that logout is complete
                LogoutCompleted?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error during logout: {ex.Message}";
                StatusMessageColor = "Red";
                System.Diagnostics.Debug.WriteLine($"[AccountViewModel] Error during logout: {ex}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// Event fired when user successfully logs in.
        /// Listeners (like AppShell) can subscribe to navigate to main app.
        /// </summary>
        public event EventHandler? LoginCompleted;

        /// <summary>
        /// Event fired when user successfully registers.
        /// Listeners (like AppShell) can subscribe to navigate to main app.
        /// </summary>
        public event EventHandler? RegistrationCompleted;

        /// <summary>
        /// Event fired when user logs out.
        /// Listeners (like AppShell) can subscribe to reset navigation.
        /// </summary>
        public event EventHandler? LogoutCompleted;

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
