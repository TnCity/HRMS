using HRMS.DAL.Repositories;
using HRMS.Entities;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;
using System.Text;

namespace HRMS.BLL.Services
{
    public class PasswordResetService
    {
        private readonly PasswordResetRepository _repository;
        private readonly PasswordHasher<Employee> _passwordHasher;

        public PasswordResetService(PasswordResetRepository repository)
        {
            _repository = repository;
            _passwordHasher = new PasswordHasher<Employee>();
        }

        public async Task<(string Token, PasswordResetToken ResetToken)>
            GenerateResetTokenAsync(int employeeId)
        {
            byte[] tokenBytes = RandomNumberGenerator.GetBytes(32);

            string token = Convert.ToHexString(tokenBytes).ToLower();

            string tokenHash = Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(token)));

            var resetToken = new PasswordResetToken
            {
                EmployeeId = employeeId,
                TokenHash = tokenHash,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                CreatedAt = DateTime.UtcNow
            };

            await _repository.CreateTokenAsync(resetToken);

            return (token, resetToken);
        }

        public async Task<Employee?> ValidateTokenAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return null;

            string tokenHash = Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(token)));

            var resetToken =
                await _repository.GetValidTokenAsync(tokenHash);

            // Backward compatibility fallback if '+' was decoded to ' ' by ASP.NET query parser
            if (resetToken == null && token.Contains(' '))
            {
                string recoveredToken = token.Replace(' ', '+');
                string recoveredHash = Convert.ToHexString(
                    SHA256.HashData(
                        Encoding.UTF8.GetBytes(recoveredToken)));

                resetToken = await _repository.GetValidTokenAsync(recoveredHash);
            }

            if (resetToken == null)
                return null;

            return resetToken.Employee;
        }

        public async Task<bool> ResetPasswordAsync(
            string token,
            string newPassword)
        {
            if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(newPassword))
                return false;

            string tokenHash = Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(token)));

            var resetToken =
                await _repository.GetValidTokenAsync(tokenHash);

            // Backward compatibility fallback if '+' was decoded to ' ' by ASP.NET query parser
            if (resetToken == null && token.Contains(' '))
            {
                string recoveredToken = token.Replace(' ', '+');
                string recoveredHash = Convert.ToHexString(
                    SHA256.HashData(
                        Encoding.UTF8.GetBytes(recoveredToken)));

                resetToken = await _repository.GetValidTokenAsync(recoveredHash);
            }

            if (resetToken == null ||
                resetToken.Employee == null)
            {
                return false;
            }

            resetToken.Employee.Password =
                _passwordHasher.HashPassword(resetToken.Employee, newPassword);

            await _repository.MarkTokenAsUsedAsync(resetToken);

            return true;
        }
    }
}