using System;
using System.Collections.Generic;
using HRMS.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRMS.web.Models
{
    public class TaskManagementVM
    {
        // Filters & Search
        public string? Search { get; set; }
        public string? StatusFilter { get; set; }
        public string? PriorityFilter { get; set; }
        public int? EmployeeIdFilter { get; set; }
        public int? DepartmentIdFilter { get; set; }
        public string? DateRangeFilter { get; set; }

        // KPI Counts
        public int TotalTasks { get; set; }
        public int PendingTasks { get; set; }
        public int InProgressTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int OverdueTasks { get; set; }

        // Data Lists
        public List<TaskItem> Tasks { get; set; } = new List<TaskItem>();
        public List<SelectListItem> Employees { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> Departments { get; set; } = new List<SelectListItem>();
    }
}
