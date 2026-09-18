using HRMS.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Security.Cryptography;
using System.Text;

namespace HRMS.DAL.Repositories
{
    public class PasswordResetRepository
    {
        private readonly HRMSDbContext _context;

        public PasswordResetRepository(HRMSDbContext context)
        {
            _context = context;
        }

        public async Task CreateTokenAsync(PasswordResetToken resetToken)
        {
            _context.PasswordResetTokens.Add(resetToken);
            await _context.SaveChangesAsync();
        }

        public async Task<PasswordResetToken?> GetValidTokenAsync(string tokenHash)
        {
            return await _context.PasswordResetTokens
                .Include(x => x.Employee)
                .FirstOrDefaultAsync(x =>
                    x.TokenHash == tokenHash &&
                    x.UsedAt == null &&
                    x.ExpiresAt > DateTime.UtcNow);
        }

        public async Task MarkTokenAsUsedAsync(PasswordResetToken resetToken)
        {
            resetToken.UsedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }
    }
}