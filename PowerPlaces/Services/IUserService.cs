using System.Threading.Tasks;
using PowerPlaces.Models;

namespace PowerPlaces.Services
{
    public interface IUserService
    {
        Task SaveUserAsync(User user);
        Task<User?> LoadUserAsync();
        /// <summary>
        /// Check if a user is registered (user.json exists and has valid data).
        /// </summary>
        Task<bool> IsUserRegisteredAsync();
        
        /// <summary>
        /// Check if an email is already registered.
        /// Used during registration to prevent duplicate accounts.
        /// </summary>
        Task<bool> IsEmailRegisteredAsync(string email);
        
        /// <summary>
        /// Verify user credentials for login.
        /// Returns true if email and password match the registered user.
        /// </summary>
        Task<bool> VerifyCredentialsAsync(string email, string password);
    }
}
