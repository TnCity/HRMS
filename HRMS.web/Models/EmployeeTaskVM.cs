using System;
using System.Collections.Generic;
using HRMS.Entities;

namespace HRMS.web.Models
{
    public class EmployeeTaskVM
    {
        public Employee? Employee { get; set; }
        public string ActiveTab { get; set; } = "all"; // all, pending, inprogress, completed, overdue

        // Employee specific KPI counters
        public int TotalAssigned { get; set; }
        public int PendingCount { get; set; }
        public int InProgressCount { get; set; }
        public int CompletedCount { get; set; }
        public int OverdueCount { get; set; }

        // Task Items
        public List<TaskItem> Tasks { get; set; } = new List<TaskItem>();
    }

    public class UpdateTaskStatusModel
    {
        public int TaskId { get; set; }
        public string Status { get; set; } = string.Empty; // In Progress, Completed, On Hold
        public string? Remarks { get; set; }
    }
}
