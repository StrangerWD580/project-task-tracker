using System;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using TaskTracker.Core.Domain;
using TaskTracker.Core.Infrastructure;
using TaskTracker.Core.Interfaces;
using TaskTracker.Core.Models;

namespace TaskTracker.Services
{
    public class AuthService
    {
        private readonly IEmployeeRepository _employees;
        private readonly IAppLogger _logger;
        private readonly ConcurrentDictionary<string, int> _sessions = new ConcurrentDictionary<string, int>();

        public AuthService(IEmployeeRepository employees, IAppLogger logger)
        {
            _employees = employees;
            _logger = logger;
        }

        public (Employee user, string sessionToken) Login(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                throw new DomainException("Введите логин и пароль.");

            var user = _employees.GetByUsername(username);
            if (user == null || !PasswordHasher.VerifyPassword(password, user.PasswordHash))
            {
                _logger.Warn(nameof(AuthService), $"Неудачная попытка входа для логина '{username}'.");
                throw new DomainException("Неверный логин или пароль.", "INVALID_CREDENTIALS");
            }
            if (!user.IsActive)
            {
                _logger.Warn(nameof(AuthService), $"Попытка входа заблокированного пользователя '{username}'.");
                throw new AuthorizationException("Учетная запись заблокирована администратором.");
            }

            string token = GenerateToken();
            _sessions[token] = user.EmployeeId;
            _logger.Info(nameof(AuthService), $"Пользователь '{user.Username}' ({user.Role}) выполнил вход.");
            return (user, token);
        }

        public Employee GetUserByToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;
            if (_sessions.TryGetValue(token, out int employeeId))
            {
                var user = _employees.GetById(employeeId);
                if (user != null && user.IsActive) return user;
                _sessions.TryRemove(token, out _);
            }
            return null;
        }

        public void Logout(string token)
        {
            if (!string.IsNullOrWhiteSpace(token) && _sessions.TryRemove(token, out int empId))
            {
                _logger.Info(nameof(AuthService), $"Сессия пользователя id={empId} завершена.");
            }
        }

        public static void RequireRole(Employee actor, params UserRole[] allowedRoles)
        {
            if (actor == null) throw new AuthorizationException("Требуется авторизация в системе.");
            for (int i = 0; i < allowedRoles.Length; i++)
            {
                if (actor.Role == allowedRoles[i]) return;
            }
            throw new AuthorizationException("Недостаточно прав для выполнения операции.");
        }

        private static string GenerateToken()
        {
            byte[] data = new byte[24];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(data);
            return BitConverter.ToString(data).Replace("-", "").ToLowerInvariant();
        }
    }
}
