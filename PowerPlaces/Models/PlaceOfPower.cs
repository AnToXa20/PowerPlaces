using System;
using System.Collections.Generic;

namespace PowerPlaces.Models
{
    /// <summary>
    /// Represents a place of power with location, metadata and optional image path.
    /// Intended for local JSON storage. Collections are initialized to be safe for serialization.
    /// Now includes UserId to track which user created the place.
    /// </summary>
    public class PlaceOfPower
    {
        /// <summary>
        /// Parameterless constructor required for JSON (de)serialization.
        /// Initializes collections and sets defaults.
        /// </summary>
        public PlaceOfPower()
        {
            Id = Guid.NewGuid();
            Title = string.Empty;
            Description = string.Empty;
            Tags = new List<string>();
            PhotoPath = string.Empty;
            CreatedAt = DateTime.UtcNow;
            UserId = string.Empty; // Will be set to current user's email when creating
        }

        /// <summary>
        /// Unique identifier for this place.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Title of the place of power.
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// Description of the place of power.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Latitude coordinate of the place.
        /// </summary>
        public double Latitude { get; set; }

        /// <summary>
        /// Longitude coordinate of the place.
        /// </summary>
        public double Longitude { get; set; }

        /// <summary>
        /// Tags associated with the place (e.g., "sacred", "historical", "mystical").
        /// </summary>
        public List<string> Tags { get; set; }

        /// <summary>
        /// Local file path to a picked photo.
        /// </summary>
        public string PhotoPath { get; set; }

        /// <summary>
        /// Timestamp when the place was created.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Email of the user who created this place.
        /// Used to filter places by current user.
        /// </summary>
        public string UserId { get; set; }
    }
}
