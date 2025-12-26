using PowerPlaces.Services;
using PowerPlaces.Views;
using PowerPlaces.ViewModels;

namespace PowerPlaces
{

    public partial class AppShell : Shell
    {
        private readonly IUserService _userService;
        private readonly ISessionService _sessionService;
        private readonly IServiceProvider _serviceProvider;
        private bool _contentInitialized;

        public AppShell()
        {
            InitializeComponent();

            // Get services from DI container
            _serviceProvider = MauiProgram.ServiceProvider
                ?? throw new InvalidOperationException("ServiceProvider not initialized");

            _userService = _serviceProvider.GetService<IUserService>()
                ?? new UserService();
            
            _sessionService = _serviceProvider.GetService<ISessionService>()
                ?? new SessionService();

            // Register routes that are always available
            RegisterAllRoutes();

            // Hook into Loaded event to initialize content asynchronously
            // This happens AFTER UI renders, avoiding blocks
            this.Loaded += OnShellLoaded;
        }

        /// <summary>
        /// Register all navigation routes.
        /// These are available regardless of login state.
        /// </summary>
        private void RegisterAllRoutes()
        {
            Routing.RegisterRoute("account", typeof(AccountPage));
            Routing.RegisterRoute("map", typeof(MapPage));
            Routing.RegisterRoute("places", typeof(PlacesPage));
            Routing.RegisterRoute("addplace", typeof(AddPlacePage));
            Routing.RegisterRoute("editplace", typeof(EditPlacePage));
        }

        /// <summary>
        /// Called when Shell is loaded and rendered.
        /// At this point, UI is visible and non-blocking.
        /// We check login status asynchronously without freezing UI.
        /// </summary>
        private async void OnShellLoaded(object? sender, EventArgs e)
        {
            if (_contentInitialized)
                return;

            _contentInitialized = true;

            System.Diagnostics.Debug.WriteLine($"[AppShell] Shell loaded - checking login status...");

            try
            {
                // Small delay to let UI fully render
                await Task.Delay(50);

                // CRITICAL: Check LOGIN STATE (Preferences), NOT registration existence
                // A user can be registered but not logged in after app restart
                bool isLoggedIn = await _sessionService.IsLoggedInAsync();

                if (isLoggedIn)
                {
                    System.Diagnostics.Debug.WriteLine($"[AppShell] User is logged in - showing main app");
                    SetupMainAppShell();
                    // Don't navigate yet - let the TabBar render first
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[AppShell] User is NOT logged in - showing login page");
                    SetupAccountShell();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AppShell] Error during shell initialization: {ex}");
                // Fallback to account page on error
                SetupAccountShell();
            }
        }

        /// <summary>
        /// Setup Shell for logged-out users (show AccountPage).
        /// This is called during initialization.
        /// </summary>
        private void SetupAccountShell()
        {
            try
            {
                // Clear any existing items
                Items.Clear();

                // Create AccountPage for login/registration
                var accountPage = new AccountPage();
                var accountViewModel = new AccountViewModel(_userService, _sessionService);
                accountPage.BindingContext = accountViewModel;

                // Subscribe to login event - when user logs in, show main app
                accountViewModel.LoginCompleted += (s, e) =>
                {
                    System.Diagnostics.Debug.WriteLine($"[AppShell] Login completed");
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        SetupMainAppShell();
                    });
                };

                // Subscribe to logout event (shouldn't happen from login screen, but just in case)
                accountViewModel.LogoutCompleted += (s, e) =>
                {
                    System.Diagnostics.Debug.WriteLine($"[AppShell] Logout completed from login screen");
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        Application.Current!.MainPage = new AppShell();
                    });
                };

                // Add AccountPage as shell content
                var shellContent = new ShellContent
                {
                    Content = accountPage,
                    Title = "Аккаунт",
                    Route = "account"
                };

                Items.Add(shellContent);

                System.Diagnostics.Debug.WriteLine($"[AppShell] Account shell setup complete");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AppShell] Error setting up account shell: {ex}");
            }
        }

        /// <summary>
        /// Setup Shell for logged-in users (show TabBar with Map/Places/Account).
        /// This is called during initialization when user is already logged in.
        /// </summary>
        private void SetupMainAppShell()
        {
            try
            {
                // Clear any existing items
                Items.Clear();

                // Create TabBar with three tabs
                var tabBar = new TabBar();

                // Map tab
                var mapTab = new ShellContent
                {
                    Title = "Карта",
                    Icon = "map.png",
                    ContentTemplate = new DataTemplate(() =>
                    {
                        var mapViewModel = _serviceProvider.GetService<MapViewModel>()
                            ?? throw new InvalidOperationException("MapViewModel not found in DI");
                        var placeService = _serviceProvider.GetService<IPlaceService>()
                            ?? throw new InvalidOperationException("IPlaceService not found in DI");
                        var userService = _serviceProvider.GetService<IUserService>()
                            ?? throw new InvalidOperationException("IUserService not found in DI");
                        return new MapPage(mapViewModel, placeService, userService);
                    }),
                    Route = "map"
                };
                tabBar.Items.Add(mapTab);

                // Places tab
                var placesTab = new ShellContent
                {
                    Title = "Места",
                    Icon = "places.png",
                    ContentTemplate = new DataTemplate(() =>
                    {
                        var placesViewModel = _serviceProvider.GetService<PlacesViewModel>()
                            ?? throw new InvalidOperationException("PlacesViewModel not found in DI");
                        return new PlacesPage(placesViewModel);
                    }),
                    Route = "places"
                };
                tabBar.Items.Add(placesTab);

                // Account tab
                var accountTab = new ShellContent
                {
                    Title = "Аккаунт",
                    Icon = "account.png",
                    ContentTemplate = new DataTemplate(() =>
                    {
                        var accountPage = new AccountPage();
                        var accountViewModel = new AccountViewModel(_userService, _sessionService);
                        accountPage.BindingContext = accountViewModel;

                        // Subscribe to logout event
                        accountViewModel.LogoutCompleted += (s, e) =>
                        {
                            System.Diagnostics.Debug.WriteLine($"[AppShell] Logout completed from main app");
                            // CRITICAL: Reset MainPage to fix Shell state
                            // This is the KEY FIX for the infinite loading bug
                            MainThread.BeginInvokeOnMainThread(() =>
                            {
                                Application.Current!.MainPage = new AppShell();
                            });
                        };

                        return accountPage;
                    }),
                    Route = "account"
                };
                tabBar.Items.Add(accountTab);

                // Add TabBar to Shell
                Items.Add(tabBar);

                System.Diagnostics.Debug.WriteLine($"[AppShell] Main app shell setup complete - TabBar visible with Map, Places, Account tabs");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AppShell] Error setting up main app shell: {ex}");
            }
        }
    }
}