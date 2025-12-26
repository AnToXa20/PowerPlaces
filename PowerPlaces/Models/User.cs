using System;

namespace PowerPlaces.Models
{
    /// <summary>
    /// Represents an application user for local JSON storage.
    /// Plain POCO with simple properties; no validation or platform code.
    /// </summary>
    public class User
    {
        /// <summary>
        /// Parameterless constructor required for JSON (de)serialization.
        /// </summary>
        public User()
        {
        }

        /// <summary>
        /// User email (identifier).
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// User password (stored as plain string for local sample storage).
        /// </summary>
        public string? Password { get; set; }
    }
}
