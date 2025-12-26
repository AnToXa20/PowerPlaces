using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;
using PowerPlaces.Models;

namespace PowerPlaces.Services
{
    public class UserService : IUserService
    {
        const string FileName = "user.json";

        public async Task SaveUserAsync(User user)
        {
            var folder = FileSystem.AppDataDirectory;
            var path = Path.Combine(folder, FileName);

            // CRITICAL: Check if user with this email already exists
            // This prevents accidental overwriting of existing users
            if (File.Exists(path))
            {
                var existingUser = await LoadUserAsync();
                if (!string.IsNullOrWhiteSpace(existingUser?.Email) &&
                    !string.IsNullOrWhiteSpace(user?.Email) &&
                    existingUser.Email.Equals(user.Email, StringComparison.OrdinalIgnoreCase))
                {
                    System.Diagnostics.Debug.WriteLine($"[UserService] User with email '{user.Email}' already exists - NOT overwriting");
                    throw new InvalidOperationException($"User with email '{user.Email}' already exists");
                }
            }

            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            var json = JsonSerializer.Serialize(user, options);
            await File.WriteAllTextAsync(path, json).ConfigureAwait(false);
            System.Diagnostics.Debug.WriteLine($"[UserService] User saved: {user?.Email}");
        }

        public async Task<User?> LoadUserAsync()
        {
            var folder = FileSystem.AppDataDirectory;
            var path = Path.Combine(folder, FileName);

            try
            {
                if (!File.Exists(path))
                    return new User();

                var json = await File.ReadAllTextAsync(path).ConfigureAwait(false);
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var user = JsonSerializer.Deserialize<User>(json, options);
                return user ?? new User();
            }
            catch
            {
                // On any error return an empty User so callers have a safe default
                return new User();
            }
        }

        /// <summary>
        /// Check if a user is registered by verifying:
        /// 1. user.json file exists in AppDataDirectory
        /// 2. User has non-empty Email and Password
        /// </summary>
        public async Task<bool> IsUserRegisteredAsync()
        {
            try
            {
                var folder = FileSystem.AppDataDirectory;
                var path = Path.Combine(folder, FileName);

                // Check if user.json file exists
                if (!File.Exists(path))
                {
                    System.Diagnostics.Debug.WriteLine($"[UserService] user.json not found - user not registered");
                    return false;
                }

                // Load user and check if Email and Password are valid
                var user = await LoadUserAsync();
                bool isRegistered = !string.IsNullOrWhiteSpace(user?.Email) && !string.IsNullOrWhiteSpace(user?.Password);

                System.Diagnostics.Debug.WriteLine($"[UserService] IsUserRegisteredAsync: {isRegistered}");
                return isRegistered;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[UserService] Error checking registration: {ex}");
                return false;
            }
        }

        /// <summary>
        /// Check if an email is already registered.
        /// Used during registration to prevent duplicate accounts.
        /// </summary>
        public async Task<bool> IsEmailRegisteredAsync(string email)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email))
                    return false;

                var user = await LoadUserAsync();
                bool exists = !string.IsNullOrWhiteSpace(user?.Email) && 
                              user.Email.Equals(email, StringComparison.OrdinalIgnoreCase);

                System.Diagnostics.Debug.WriteLine($"[UserService] IsEmailRegisteredAsync for '{email}': {exists}");
                return exists;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[UserService] Error checking email: {ex}");
                return false;
            }
        }

        /// <summary>
        /// Verify user credentials for login.
        /// Returns true if email and password match the registered user.
        /// </summary>
        public async Task<bool> VerifyCredentialsAsync(string email, string password)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                {
                    System.Diagnostics.Debug.WriteLine($"[UserService] VerifyCredentialsAsync: Email or password is empty");
                    return false;
                }

                var user = await LoadUserAsync();
                bool isValid = !string.IsNullOrWhiteSpace(user?.Email) &&
                               !string.IsNullOrWhiteSpace(user?.Password) &&
                               user.Email.Equals(email, StringComparison.OrdinalIgnoreCase) &&
                               user.Password.Equals(password);

                System.Diagnostics.Debug.WriteLine($"[UserService] VerifyCredentialsAsync for '{email}': {isValid}");
                return isValid;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[UserService] Error verifying credentials: {ex}");
                return false;
            }
        }
    }
}

