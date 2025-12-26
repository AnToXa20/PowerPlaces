using Microsoft.Extensions.Logging;
using PowerPlaces.Services;
using PowerPlaces.Views;
using PowerPlaces.ViewModels;

namespace PowerPlaces
{
    public static class MauiProgram
    {
        /// <summary>
        /// Static reference to the service provider for accessing DI container globally.
        /// Set during app initialization to allow access to services from anywhere.
        /// </summary>
        public static IServiceProvider? ServiceProvider { get; private set; }

        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                })
                .ConfigureServices();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            var app = builder.Build();
            // Store service provider for global access
            ServiceProvider = app.Services;
            return app;
        }

        private static MauiAppBuilder ConfigureServices(this MauiAppBuilder builder)
        {
            // Register services for dependency injection
            builder.Services.AddSingleton<IPlaceService, PlacesService>();
            builder.Services.AddSingleton<IUserService, UserService>();
            builder.Services.AddSingleton<ISessionService, SessionService>();
            
            // Register ViewModels with their dependencies
            builder.Services.AddSingleton<MapViewModel>(sp =>
                new MapViewModel(
                    sp.GetRequiredService<IPlaceService>(),
                    sp.GetRequiredService<IUserService>()
                ));
            
            builder.Services.AddSingleton<PlacesViewModel>(sp =>
                new PlacesViewModel(
                    sp.GetRequiredService<IPlaceService>(),
                    sp.GetRequiredService<IUserService>()
                ));
            
            builder.Services.AddTransient<AddPlaceViewModel>(sp =>
                new AddPlaceViewModel(
                    sp.GetRequiredService<IPlaceService>(),
                    sp.GetRequiredService<IUserService>()
                ));
            
            // Register Pages
            builder.Services.AddSingleton<MapPage>();
            builder.Services.AddSingleton<PlacesPage>();
            builder.Services.AddTransient<AddPlacePage>();
            builder.Services.AddTransient<EditPlacePage>();
            builder.Services.AddSingleton<AccountPage>();

            return builder;
        }
    }
}


