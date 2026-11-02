using System;
using System.Security.Cryptography;
using System.Text;

namespace TaskTracker.Core.Infrastructure
{
    /// <summary>Хеширование паролей пользователей алгоритмом SHA-256 с индивидуальной солью.</summary>
    public static class PasswordHasher
    {
        public static string HashPassword(string password, string salt = null)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("Пароль не может быть пустым.", nameof(password));

            if (string.IsNullOrEmpty(salt))
            {
                byte[] saltBytes = new byte[12];
                using (var rng = RandomNumberGenerator.Create())
                {
                    rng.GetBytes(saltBytes);
                }
                salt = Convert.ToBase64String(saltBytes);
            }

            using (var sha = SHA256.Create())
            {
                byte[] combined = Encoding.UTF8.GetBytes(salt + ":" + password);
                byte[] hash = sha.ComputeHash(combined);
                return salt + "$" + BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }

        public static bool VerifyPassword(string password, string storedHash)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash))
                return false;

            int sep = storedHash.IndexOf('$');
            if (sep <= 0) return false;

            string salt = storedHash.Substring(0, sep);
            string computed = HashPassword(password, salt);
            return string.Equals(computed, storedHash, StringComparison.Ordinal);
        }
    }
}
