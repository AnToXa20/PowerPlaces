using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace PowerPlaces.Services
{
    /// <summary>
    /// Session management service using MAUI Preferences.
    /// Stores login state separately from user registration data.
    /// This ensures users are not auto-logged in after app restart.
    /// </summary>
    public class SessionService : ISessionService
    {
        private const string IsLoggedInKey = "IsLoggedIn";
        private const string CurrentUserEmailKey = "CurrentUserEmail";

        /// <summary>
        /// Check if a user is currently logged in.
        /// This is separate from registration - a user can be registered but not logged in.
        /// </summary>
        public async Task<bool> IsLoggedInAsync()
        {
            return await Task.FromResult(
                Preferences.Get(IsLoggedInKey, false)
            );
        }

        /// <summary>
        /// Get the currently logged-in user's email.
        /// Returns null if no user is logged in.
        /// </summary>
        public async Task<string?> GetCurrentUserEmailAsync()
        {
            return await Task.FromResult(
                Preferences.Get(CurrentUserEmailKey, (string?)null)
            );
        }

        /// <summary>
        /// Mark a user as logged in.
        /// Called after successful login.
        /// </summary>
        public async Task SetLoggedInAsync(string email)
        {
            Preferences.Set(IsLoggedInKey, true);
            Preferences.Set(CurrentUserEmailKey, email);
            
            System.Diagnostics.Debug.WriteLine($"[SessionService] User logged in: {email}");
            
            await Task.CompletedTask;
        }

        /// <summary>
        /// Mark user as logged out.
        /// Called after logout - clears session data.
        /// </summary>
        public async Task ClearSessionAsync()
        {
            Preferences.Remove(IsLoggedInKey);
            Preferences.Remove(CurrentUserEmailKey);
            
            System.Diagnostics.Debug.WriteLine($"[SessionService] Session cleared");
            
            await Task.CompletedTask;
        }
    }
}
