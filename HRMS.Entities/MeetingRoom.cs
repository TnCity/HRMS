using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS.Entities
{
    public class MeetingRoom
    {
        [Key]
        public int MeetingRoomId { get; set; }

        [Required]
        [StringLength(150)]
        public string? Title { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        public int CreatedByEmployeeId { get; set; }

        [ForeignKey(nameof(CreatedByEmployeeId))]
        public Employee? CreatedByEmployee { get; set; }

        [Required]
        public DateTime MeetingDate { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        // Zoom Meeting ID
        [StringLength(100)]
        public string? MeetingId { get; set; }

        // Zoom Password
        [StringLength(50)]
        public string? MeetingPassword { get; set; }

        // Zoom Join URL (Participants)
        [StringLength(500)]
        public string? JoinUrl { get; set; }

        // Zoom Start URL (Host)
        [StringLength(500)]
        public string? StartUrl { get; set; }

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Scheduled";

        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}