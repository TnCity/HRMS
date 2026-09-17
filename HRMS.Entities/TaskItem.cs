using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HRMS.Entities
{
    public class TaskItem
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Task title is required")]
        [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Please select an employee")]
        public int EmployeeId { get; set; }

        [ValidateNever]
        public Employee? Employee { get; set; }

        public string? AssignedBy { get; set; } // Admin email or Manager name

        [Required]
        [StringLength(50)]
        public string Priority { get; set; } = "Medium"; // Low, Medium, High, Urgent

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Pending"; // Pending, In Progress, Completed, On Hold

        public DateTime Date { get; set; } = DateTime.Now; // Created / Assigned Date

        public DateTime? DueDate { get; set; } // Deadline

        public DateTime? CompletedDate { get; set; }

        [StringLength(1000)]
        public string? EmployeeRemarks { get; set; }

        public bool IsCompleted { get; set; } = false;
    }
}
