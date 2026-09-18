using System;

namespace HRMS.Entities
{
    public class PasswordResetToken
    {
        public int Id { get; set; }

        public int EmployeeId { get; set; }

        public string TokenHash { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }

        public DateTime? UsedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Employee? Employee { get; set; }
    }
}