using System.Collections.Generic;
using System.Threading.Tasks;
using PowerPlaces.Models;

namespace PowerPlaces.Services
{
    public interface IPlaceService
    {
        /// <summary>
        /// Load all places from places.json (no filtering).
        /// </summary>
        Task<List<PlaceOfPower>> LoadPlacesAsync();

        /// <summary>
        /// Load only places belonging to a specific user.
        /// </summary>
        Task<List<PlaceOfPower>> LoadPlacesByUserAsync(string userId);

        /// <summary>
        /// Save all places to places.json.
        /// </summary>
        Task SavePlacesAsync(List<PlaceOfPower> places);

        /// <summary>
        /// Add a new place to places.json.
        /// </summary>
        Task AddPlaceAsync(PlaceOfPower place);

        /// <summary>
        /// Delete a place by its ID from places.json.
        /// </summary>
        Task DeletePlaceAsync(Guid placeId);

        /// <summary>
        /// Update the coordinates of a place by its ID in places.json.
        /// </summary>
        Task UpdatePlaceCoordinatesAsync(Guid placeId, double latitude, double longitude);
    }
}
