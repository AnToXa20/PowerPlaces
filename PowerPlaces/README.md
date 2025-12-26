# PowerPlaces ??

A modern .NET MAUI application for discovering and managing places of power - mystical, historical, and sacred locations around the world.

## Features

- ??? **Interactive Map** - Explore places of power on an interactive map using Leaflet
- ?? **Photo Support** - Capture photos with your camera or choose from gallery
- ?? **Location Tagging** - Tag places with custom categories (sacred, ancient, mystical, etc.)
- ?? **User Accounts** - Sign up and manage your own collection of places
- ?? **Modern Dark UI** - Beautiful dark purple theme with neon accents
- ?? **Secure Authentication** - User registration and login system
- ?? **Cross-Platform** - Works on Windows, iOS, Android, and macOS

## Technology Stack

- **Framework:** .NET 9 MAUI (Multi-platform App UI)
- **Language:** C# 13.0
- **UI:** XAML
- **Database:** SQLite (via Entity Framework Core)
- **Map:** Leaflet.js with OpenStreetMap
- **Authentication:** Firebase (optional)

## Project Structure

```
PowerPlaces/
??? Views/                  # XAML pages
?   ??? MapPage.xaml       # Interactive map interface
?   ??? PlacesPage.xaml    # List of places
?   ??? AccountPage.xaml   # Login/Registration
?   ??? AddPlacePage.xaml  # Add new place
?   ??? EditPlacePage.xaml # Edit existing place
??? ViewModels/            # MVVM ViewModels
??? Models/                # Data models
??? Services/              # Business logic
??? Converters/            # XAML converters
??? Resources/             # Styles, colors, icons
??? Platforms/             # Platform-specific code
```

## Color Palette

- **Background:** `#0B0B0F` (Deep Black)
- **Primary:** `#6A00FF` (Vibrant Purple)
- **Accent:** `#9D6CFF` (Neon Purple)
- **Text Light:** `#FFFFFF` (White)
- **Text Dark:** `#B0B0B0` (Light Gray)

## Getting Started

### Prerequisites

- .NET 9 SDK
- Visual Studio 2022 or VS Code
- MAUI workload installed

### Installation

1. Clone the repository:
```bash
git clone https://github.com/YOUR_USERNAME/PowerPlaces.git
cd PowerPlaces
```

2. Restore dependencies:
```bash
dotnet restore
```

3. Build the project:
```bash
dotnet build
```

4. Run on your platform:
```bash
# Android
dotnet build -f net9.0-android -c Release

# Windows
dotnet build -f net9.0-windows -c Release

# iOS
dotnet build -f net9.0-ios -c Release
```

## Usage

1. **Create Account** - Sign up with your email on the Account page
2. **Explore Map** - Navigate the map to find locations
3. **Add Place** - Long-press on the map to add a new place of power
4. **Upload Photo** - Take a photo with camera or choose from gallery
5. **Add Details** - Fill in title, description, and tags
6. **Save & Share** - Your places are synced to your account

## Features in Development

- [ ] Cloud sync (Firebase/Azure)
- [ ] Social sharing
- [ ] Place ratings and reviews
- [ ] Offline mode
- [ ] Advanced search filters
- [ ] Custom map layers
- [ ] AR visualization

## License

This project is licensed under the MIT License - see the LICENSE file for details.

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## Contact

For questions or feedback, please open an issue on the repository.

---

**Made with ?? by PowerPlaces Team**
