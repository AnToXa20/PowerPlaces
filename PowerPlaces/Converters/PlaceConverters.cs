using System.Globalization;
using PowerPlaces.Models;

namespace PowerPlaces.Converters
{
    /// <summary>
    /// Converts a list of tags to a comma-separated string for display.
    /// </summary>
    public class TagsToStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is List<string> tags && tags.Count > 0)
            {
                return string.Join(", ", tags.Take(3)); // Show first 3 tags
            }
            return "No tags";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string str)
            {
                return str.Split(',')
                    .Select(t => t.Trim())
                    .Where(t => !string.IsNullOrEmpty(t))
                    .ToList();
            }
            return new List<string>();
        }
    }

    /// <summary>
    /// Converts PlaceOfPower coordinates to a readable string format "lat, lon".
    /// </summary>
    public class CoordinatesToStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is PlaceOfPower place)
            {
                return $"{place.Latitude:F4}, {place.Longitude:F4}";
            }
            return "0.0000, 0.0000";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value;
        }
    }

    /// <summary>
    /// Converts boolean to its inverse value for visibility bindings.
    /// </summary>
    public class InvertedBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return !boolValue;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return !boolValue;
            }
            return false;
        }
    }

    /// <summary>
    /// Converts a local file path string to a FileImageSource for MAUI Image control.
    /// Handles empty paths, relative paths, and missing files gracefully.
    /// FIXED: This converter enables proper display of local photos in CollectionView.
    /// </summary>
    public class PhotoPathToImageSourceConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // If no path provided, return null (Image will show placeholder)
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
            {
                return null;
            }

            var photoPath = value.ToString().Trim();

            // Handle relative paths - combine with AppDataDirectory
            if (!Path.IsPathRooted(photoPath))
            {
                photoPath = Path.Combine(FileSystem.AppDataDirectory, photoPath);
                System.Diagnostics.Debug.WriteLine($"[PhotoPathToImageSourceConverter] Converting relative path. New path: {photoPath}");
            }

            // Check if file exists
            if (!File.Exists(photoPath))
            {
                System.Diagnostics.Debug.WriteLine($"[PhotoPathToImageSourceConverter] Photo file not found: {photoPath}");
                return null;
            }

            try
            {
                // Create FileImageSource for local file paths
                // This is the proper MAUI way to handle local file images
                var imageSource = new FileImageSource
                {
                    File = photoPath
                };

                System.Diagnostics.Debug.WriteLine($"[PhotoPathToImageSourceConverter] Successfully loaded image from: {photoPath}");
                return imageSource;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PhotoPathToImageSourceConverter] Error creating FileImageSource: {ex.Message}");
                return null;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is FileImageSource fis)
            {
                return fis.File;
            }
            return string.Empty;
        }
    }

    /// <summary>
    /// Converts an integer tab index to a boolean for visibility.
    /// Used to show/hide tab content based on which tab is selected.
    /// Parameter should be the tab index to match (e.g., "0" for first tab).
    /// </summary>
    public class IntToBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int index && parameter is string paramStr && int.TryParse(paramStr, out int paramIndex))
            {
                return index == paramIndex;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isVisible && parameter is string paramStr && int.TryParse(paramStr, out int paramIndex))
            {
                return isVisible ? paramIndex : -1;
            }
            return -1;
        }
    }

    /// <summary>
    /// Converts a tab index to button background color.
    /// Active tab shows blue, inactive tab shows gray.
    /// Parameter should indicate which tab this button represents ("Login" or "Register").
    /// </summary>
    public class TabIndexToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int index && parameter is string tabName)
            {
                // Login tab = index 0, Register tab = index 1
                int targetIndex = tabName == "Login" ? 0 : (tabName == "Register" ? 1 : -1);
                
                if (index == targetIndex)
                {
                    return Colors.LightBlue; // Active tab color
                }
            }
            return Colors.Gray; // Inactive tab color
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return 0;
        }
    }

    /// <summary>
    /// Converts an object to boolean - returns true if object is not null.
    /// Used for visibility of elements that depend on selection state.
    /// </summary>
    public class NotNullConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value != null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return null;
        }
    }

    /// <summary>
    /// Converts a string to boolean - returns true if string is not null and not empty.
    /// Used for visibility of status messages.
    /// </summary>
    public class StringNotEmptyConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return !string.IsNullOrWhiteSpace(value?.ToString());
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return string.Empty;
        }
    }
}

