namespace HRMS.web.Models
{
    public class PerformanceVM
    {
        public int EmployeeId { get; set; }  

        public string EmployeeName { get; set; }

        public int TasksCompleted { get; set; }

        public int LeavesTaken { get; set; }

        public int ProductivityScore { get; set; }

        public int Rating { get; set; }

        public string Status { get; set; }

        public int Year { get; set; }

        public int Month { get; set; }

        public string? MonthName { get; set; }

        public int ScoreDelta { get; set; }

        public string? DepartmentName { get; set; }

        public string? Designation { get; set; }

        public string? Role { get; set; }

        public string? Email { get; set; }

        public string? ProfileImagePath { get; set; }
    }
}

