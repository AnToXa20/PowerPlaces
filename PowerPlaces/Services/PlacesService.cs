using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;
using PowerPlaces.Models; // Убедитесь, что PlaceOfPower определён в этом пространстве имён

namespace PowerPlaces.Services
{
    public class PlacesService : IPlaceService
    {
        const string FileName = "places.json";

        public async Task<List<PlaceOfPower>> LoadPlacesAsync()
        {
            var folder = FileSystem.AppDataDirectory;
            var path = Path.Combine(folder, FileName);

            try
            {
                if (!File.Exists(path))
                {
                    // Attempt to copy a default resource file bundled with the app (Resources/Raw/places.json)
                    try
                    {
                        var assembly = typeof(PlacesService).Assembly;
                        using var stream = assembly.GetManifestResourceStream("PowerPlaces.Resources.Raw.places.json");
                        if (stream != null)
                        {
                            using var reader = new StreamReader(stream);
                            var defaultJson = await reader.ReadToEndAsync().ConfigureAwait(false);
                            var defaultOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                            var defaultPlaces = JsonSerializer.Deserialize<List<PlaceOfPower>>(defaultJson, defaultOptions);
                            return defaultPlaces ?? new List<PlaceOfPower>();
                        }
                    }
                    catch
                    {
                        // ignore and continue with empty list
                    }

                    return new List<PlaceOfPower>();
                }

                var json = await File.ReadAllTextAsync(path).ConfigureAwait(false);
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var places = JsonSerializer.Deserialize<List<PlaceOfPower>>(json, options);
                return places ?? new List<PlaceOfPower>();
            }
            catch
            {
                return new List<PlaceOfPower>();
            }
        }

        /// <summary>
        /// Load only places belonging to a specific user (by email).
        /// Filters the places list by UserId field.
        /// </summary>
        public async Task<List<PlaceOfPower>> LoadPlacesByUserAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesService] LoadPlacesByUserAsync: userId is empty, returning empty list");
                return new List<PlaceOfPower>();
            }

            try
            {
                // Load all places
                var allPlaces = await LoadPlacesAsync().ConfigureAwait(false);

                // Filter by userId (case-insensitive comparison)
                var userPlaces = allPlaces
                    .Where(p => !string.IsNullOrWhiteSpace(p.UserId) && 
                                p.UserId.Equals(userId, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                System.Diagnostics.Debug.WriteLine($"[PlacesService] LoadPlacesByUserAsync: Found {userPlaces.Count} places for user '{userId}'");
                return userPlaces;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesService] Error in LoadPlacesByUserAsync: {ex}");
                return new List<PlaceOfPower>();
            }
        }

        public async Task SavePlacesAsync(List<PlaceOfPower> places)
        {
            var folder = FileSystem.AppDataDirectory;
            var path = Path.Combine(folder, FileName);

            try
            {
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };

                var json = JsonSerializer.Serialize(places ?? new List<PlaceOfPower>(), options);
                await File.WriteAllTextAsync(path, json).ConfigureAwait(false);
            }
            catch
            {
                // swallow exceptions to keep service UI-agnostic; callers can handle failure if needed
            }
        }

        // Helper to append a place safely
        public async Task AddPlaceAsync(PlaceOfPower place)
        {
            if (place == null) return;
            
            try
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesService] Loading existing places...");
                var places = await LoadPlacesAsync().ConfigureAwait(false);
                
                System.Diagnostics.Debug.WriteLine($"[PlacesService] Found {places.Count} existing places");
                System.Diagnostics.Debug.WriteLine($"[PlacesService] Adding new place: {place.Title}, PhotoPath={place.PhotoPath}");
                
                places.Add(place);
                await SavePlacesAsync(places).ConfigureAwait(false);
                
                System.Diagnostics.Debug.WriteLine($"[PlacesService] Successfully saved {places.Count} places to JSON");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesService] Error in AddPlaceAsync: {ex}");
                throw;
            }
        }

        /// <summary>
        /// Delete a place by its ID from places.json.
        /// </summary>
        public async Task DeletePlaceAsync(Guid placeId)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesService] Deleting place with ID: {placeId}");
                
                var places = await LoadPlacesAsync().ConfigureAwait(false);
                var placeToRemove = places.FirstOrDefault(p => p.Id == placeId);
                
                if (placeToRemove == null)
                {
                    System.Diagnostics.Debug.WriteLine($"[PlacesService] Place with ID {placeId} not found");
                    return;
                }
                
                places.Remove(placeToRemove);
                await SavePlacesAsync(places).ConfigureAwait(false);
                
                System.Diagnostics.Debug.WriteLine($"[PlacesService] Successfully deleted place: {placeToRemove.Title}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesService] Error in DeletePlaceAsync: {ex}");
                throw;
            }
        }

        /// <summary>
        /// Update the coordinates of a place by its ID in places.json.
        /// </summary>
        public async Task UpdatePlaceCoordinatesAsync(Guid placeId, double latitude, double longitude)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesService] Updating coordinates for place ID: {placeId} to lat={latitude}, lon={longitude}");
                
                var places = await LoadPlacesAsync().ConfigureAwait(false);
                var placeToUpdate = places.FirstOrDefault(p => p.Id == placeId);
                
                if (placeToUpdate == null)
                {
                    System.Diagnostics.Debug.WriteLine($"[PlacesService] Place with ID {placeId} not found");
                    return;
                }
                
                // Store old coordinates for logging
                var oldLat = placeToUpdate.Latitude;
                var oldLon = placeToUpdate.Longitude;
                
                // Update coordinates
                placeToUpdate.Latitude = latitude;
                placeToUpdate.Longitude = longitude;
                
                // Save updated places
                await SavePlacesAsync(places).ConfigureAwait(false);
                
                System.Diagnostics.Debug.WriteLine($"[PlacesService] Successfully updated coordinates for place '{placeToUpdate.Title}' from ({oldLat}, {oldLon}) to ({latitude}, {longitude})");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlacesService] Error in UpdatePlaceCoordinatesAsync: {ex}");
                throw;
            }
        }
    }
}
