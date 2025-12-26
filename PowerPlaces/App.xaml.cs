namespace PowerPlaces
{
    /// <summary>
    /// Main App class for PowerPlaces MAUI application.
    /// 
    /// KEY PRINCIPLE: Never block UI during startup!
    /// 
    /// Startup Flow:
    /// 1. CreateWindow() creates AppShell immediately
    /// 2. AppShell is ALWAYS created (no conditional logic)
    /// 3. AppShell internally checks login status and shows appropriate content
    /// 4. No blocking async calls - UI renders first, logic runs after
    /// 5. No infinite loading screens
    /// </summary>
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            // IMPORTANT: Always create AppShell immediately
            // AppShell will internally handle login state detection
            // This ensures UI renders instantly without blocking
            return new Window(new AppShell());
        }
    }
}

