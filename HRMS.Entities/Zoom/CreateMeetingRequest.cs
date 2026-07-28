namespace HRMS.Entities
{
    public class CreateMeetingRequest
    {
        public string Topic { get; set; } = string.Empty;

        public DateTime StartTime { get; set; }

        public int DurationMinutes { get; set; }

        public string TimeZone { get; set; } = "Asia/Kolkata";
    }
}