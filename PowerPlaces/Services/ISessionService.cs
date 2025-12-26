using System.Threading.Tasks;

namespace PowerPlaces.Services
{
    public interface ISessionService
    {
        /// <summary>
        /// Check if a user is currently logged in.
        /// This is separate from registration - a user can be registered but not logged in.
        /// </summary>
        Task<bool> IsLoggedInAsync();

        /// <summary>
        /// Get the currently logged-in user's email.
        /// Returns null if no user is logged in.
        /// </summary>
        Task<string?> GetCurrentUserEmailAsync();

        /// <summary>
        /// Mark a user as logged in.
        /// Called after successful login.
        /// </summary>
        Task SetLoggedInAsync(string email);

        /// <summary>
        /// Mark user as logged out.
        /// Called after logout - clears session data.
        /// </summary>
        Task ClearSessionAsync();
    }
}
