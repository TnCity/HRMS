using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRMS.web.Models
{
    public class AddTaskVM
    {
        [Required(ErrorMessage = "Task title is required")]
        [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Please select an assigned employee")]
        [Display(Name = "Assign To")]
        public int EmployeeId { get; set; }

        [Required]
        [Display(Name = "Priority Level")]
        public string Priority { get; set; } = "Medium"; // Low, Medium, High, Urgent

        [Required]
        [Display(Name = "Initial Status")]
        public string Status { get; set; } = "Pending"; // Pending, In Progress, Completed, On Hold

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Assigned Date")]
        public DateTime Date { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        [Display(Name = "Due Date / Deadline")]
        public DateTime? DueDate { get; set; }

        public string? AssignedBy { get; set; }

        public bool IsCompleted { get; set; } = false;

        public int? DepartmentFilterId { get; set; }

        public List<SelectListItem> Employees { get; set; } = new List<SelectListItem>();

        public List<SelectListItem> Departments { get; set; } = new List<SelectListItem>();
    }
}
