using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRMS.web.Models
{
    public class EditTaskVM
    {
        public int Id { get; set; }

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
        public string Priority { get; set; } = "Medium";

        [Required]
        [Display(Name = "Task Status")]
        public string Status { get; set; } = "Pending";

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Assigned Date")]
        public DateTime Date { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Due Date / Deadline")]
        public DateTime? DueDate { get; set; }

        public string? AssignedBy { get; set; }

        public DateTime? CompletedDate { get; set; }

        [Display(Name = "Employee Submission Remarks")]
        public string? EmployeeRemarks { get; set; }

        public bool IsCompleted { get; set; }

        public List<SelectListItem> Employees { get; set; } = new List<SelectListItem>();
    }
}
