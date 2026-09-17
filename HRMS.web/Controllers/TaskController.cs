using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRMS.DAL;
using HRMS.Entities;
using HRMS.web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS.web.Controllers
{
    public class TaskController : Controller
    {
        private readonly HRMSDbContext _context;

        public TaskController(HRMSDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // 🔒 AUTHENTICATION & ACCESS HELPERS
        // ==========================================

        private bool IsAdminLoggedIn()
        {
            return HttpContext.Session.GetString("Admin") != null;
        }

        private int? GetCurrentEmployeeId()
        {
            return HttpContext.Session.GetInt32("EmployeeId");
        }

        private string? GetCurrentEmployeeName()
        {
            return HttpContext.Session.GetString("EmployeeName");
        }

        private bool IsManagerOrAdmin()
        {
            if (IsAdminLoggedIn()) return true;

            var empId = GetCurrentEmployeeId();
            if (empId.HasValue)
            {
                var role = HttpContext.Session.GetString("EmployeeRole");
                if (!string.IsNullOrEmpty(role) && (role.Equals("Manager", StringComparison.OrdinalIgnoreCase) || role.Equals("Admin", StringComparison.OrdinalIgnoreCase)))
                {
                    return true;
                }

                // Check DB designation / role if not cached in session
                var emp = _context.Employees.FirstOrDefault(e => e.EmployeeId == empId.Value);
                if (emp != null && ((emp.Role != null && emp.Role.Equals("Manager", StringComparison.OrdinalIgnoreCase)) ||
                                    (emp.Designation != null && emp.Designation.Contains("Manager", StringComparison.OrdinalIgnoreCase))))
                {
                    return true;
                }
            }

            return false;
        }

        private string GetAssignedByLabel()
        {
            var admin = HttpContext.Session.GetString("Admin");
            if (!string.IsNullOrEmpty(admin))
            {
                return $"Admin ({admin})";
            }

            var empName = GetCurrentEmployeeName();
            if (!string.IsNullOrEmpty(empName))
            {
                return $"Manager ({empName})";
            }

            return "HR Management";
        }

        // ==========================================
        // 🔹 ADMIN & MANAGER: TASK MANAGEMENT HUB
        // ==========================================

        public async Task<IActionResult> Index(string? search, string? status, string? priority, int? employeeId, int? departmentId)
        {
            if (!IsManagerOrAdmin())
            {
                if (GetCurrentEmployeeId() != null)
                {
                    return RedirectToAction(nameof(MyTasks));
                }
                return RedirectToAction("Login", "Admin");
            }

            var query = _context.Tasks
                .Include(t => t.Employee)
                .ThenInclude(e => e!.Department)
                .AsQueryable();

            // Search filter (title, description, employee name, employee code)
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(t =>
                    t.Title.ToLower().Contains(s) ||
                    (t.Description != null && t.Description.ToLower().Contains(s)) ||
                    (t.Employee != null && t.Employee.Name.ToLower().Contains(s)) ||
                    (t.AssignedBy != null && t.AssignedBy.ToLower().Contains(s)));
            }

            // Status filter
            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                query = query.Where(t => t.Status == status);
            }

            // Priority filter
            if (!string.IsNullOrWhiteSpace(priority) && priority != "All")
            {
                query = query.Where(t => t.Priority == priority);
            }

            // Employee filter
            if (employeeId.HasValue && employeeId.Value > 0)
            {
                query = query.Where(t => t.EmployeeId == employeeId.Value);
            }

            // Department filter
            if (departmentId.HasValue && departmentId.Value > 0)
            {
                query = query.Where(t => t.Employee != null && t.Employee.DepartmentId == departmentId.Value);
            }

            var allTasks = await query.OrderByDescending(t => t.Date).ToListAsync();

            // Global KPI counts (unfiltered for full visibility)
            var allTasksForStats = await _context.Tasks.ToListAsync();
            var today = DateTime.Today;

            var vm = new TaskManagementVM
            {
                Search = search,
                StatusFilter = status,
                PriorityFilter = priority,
                EmployeeIdFilter = employeeId,
                DepartmentIdFilter = departmentId,
                Tasks = allTasks,
                TotalTasks = allTasksForStats.Count,
                PendingTasks = allTasksForStats.Count(t => t.Status == "Pending"),
                InProgressTasks = allTasksForStats.Count(t => t.Status == "In Progress"),
                CompletedTasks = allTasksForStats.Count(t => t.Status == "Completed" || t.IsCompleted),
                OverdueTasks = allTasksForStats.Count(t => t.DueDate.HasValue && t.DueDate.Value.Date < today && t.Status != "Completed" && !t.IsCompleted),
                Employees = await _context.Employees
                    .OrderBy(e => e.Name)
                    .Select(e => new SelectListItem
                    {
                        Value = e.EmployeeId.ToString(),
                        Text = $"{e.Name} ({e.Designation ?? "Employee"})"
                    }).ToListAsync(),
                Departments = await _context.Departments
                    .OrderBy(d => d.DepartmentName)
                    .Select(d => new SelectListItem
                    {
                        Value = d.DepartmentId.ToString(),
                        Text = d.DepartmentName
                    }).ToListAsync()
            };

            return View(vm);
        }

        // ==========================================
        // 🔹 ADMIN & MANAGER: ASSIGN TASK
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> AddTask(int? employeeId)
        {
            if (!IsManagerOrAdmin())
            {
                return RedirectToAction("Login", "Admin");
            }

            var vm = new AddTaskVM
            {
                Date = DateTime.Today,
                DueDate = DateTime.Today.AddDays(3),
                Priority = "Medium",
                Status = "Pending",
                AssignedBy = GetAssignedByLabel(),
                EmployeeId = employeeId ?? 0,
                Employees = await _context.Employees
                    .Include(e => e.Department)
                    .OrderBy(e => e.Name)
                    .Select(e => new SelectListItem
                    {
                        Value = e.EmployeeId.ToString(),
                        Text = $"{e.Name} - {e.Designation ?? "Staff"} (Dept: {(e.Department != null ? e.Department.DepartmentName : "General")})"
                    }).ToListAsync(),
                Departments = await _context.Departments
                    .OrderBy(d => d.DepartmentName)
                    .Select(d => new SelectListItem
                    {
                        Value = d.DepartmentId.ToString(),
                        Text = d.DepartmentName
                    }).ToListAsync()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTask(AddTaskVM vm)
        {
            if (!IsManagerOrAdmin())
            {
                return RedirectToAction("Login", "Admin");
            }

            if (!ModelState.IsValid)
            {
                vm.Employees = await _context.Employees
                    .Include(e => e.Department)
                    .OrderBy(e => e.Name)
                    .Select(e => new SelectListItem
                    {
                        Value = e.EmployeeId.ToString(),
                        Text = $"{e.Name} - {e.Designation ?? "Staff"} (Dept: {(e.Department != null ? e.Department.DepartmentName : "General")})"
                    }).ToListAsync();

                vm.Departments = await _context.Departments
                    .OrderBy(d => d.DepartmentName)
                    .Select(d => new SelectListItem
                    {
                        Value = d.DepartmentId.ToString(),
                        Text = d.DepartmentName
                    }).ToListAsync();

                return View(vm);
            }

            var isCompleted = vm.Status == "Completed";

            var task = new TaskItem
            {
                Title = vm.Title.Trim(),
                Description = vm.Description?.Trim(),
                EmployeeId = vm.EmployeeId,
                Priority = vm.Priority,
                Status = vm.Status,
                Date = vm.Date,
                DueDate = vm.DueDate,
                AssignedBy = string.IsNullOrWhiteSpace(vm.AssignedBy) ? GetAssignedByLabel() : vm.AssignedBy,
                IsCompleted = isCompleted,
                CompletedDate = isCompleted ? DateTime.Now : null
            };

            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();

            var assignedEmp = await _context.Employees.FindAsync(vm.EmployeeId);
            TempData["Success"] = $"Task '{task.Title}' assigned successfully to {assignedEmp?.Name ?? "Employee"}!";

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // 🔹 ADMIN & MANAGER: EDIT TASK
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (!IsManagerOrAdmin())
            {
                return RedirectToAction("Login", "Admin");
            }

            var task = await _context.Tasks.Include(t => t.Employee).FirstOrDefaultAsync(t => t.Id == id);
            if (task == null)
            {
                TempData["Error"] = "Task not found.";
                return RedirectToAction(nameof(Index));
            }

            var vm = new EditTaskVM
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                EmployeeId = task.EmployeeId,
                Priority = task.Priority,
                Status = task.Status,
                Date = task.Date,
                DueDate = task.DueDate,
                AssignedBy = task.AssignedBy,
                CompletedDate = task.CompletedDate,
                EmployeeRemarks = task.EmployeeRemarks,
                IsCompleted = task.IsCompleted,
                Employees = await _context.Employees
                    .OrderBy(e => e.Name)
                    .Select(e => new SelectListItem
                    {
                        Value = e.EmployeeId.ToString(),
                        Text = $"{e.Name} ({e.Designation ?? "Employee"})",
                        Selected = e.EmployeeId == task.EmployeeId
                    }).ToListAsync()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditTaskVM vm)
        {
            if (!IsManagerOrAdmin())
            {
                return RedirectToAction("Login", "Admin");
            }

            if (!ModelState.IsValid)
            {
                vm.Employees = await _context.Employees
                    .OrderBy(e => e.Name)
                    .Select(e => new SelectListItem
                    {
                        Value = e.EmployeeId.ToString(),
                        Text = $"{e.Name} ({e.Designation ?? "Employee"})"
                    }).ToListAsync();
                return View(vm);
            }

            var task = await _context.Tasks.FindAsync(vm.Id);
            if (task == null)
            {
                TempData["Error"] = "Task not found.";
                return RedirectToAction(nameof(Index));
            }

            task.Title = vm.Title.Trim();
            task.Description = vm.Description?.Trim();
            task.EmployeeId = vm.EmployeeId;
            task.Priority = vm.Priority;
            task.Status = vm.Status;
            task.Date = vm.Date;
            task.DueDate = vm.DueDate;
            task.EmployeeRemarks = vm.EmployeeRemarks;

            if (vm.Status == "Completed")
            {
                task.IsCompleted = true;
                if (!task.CompletedDate.HasValue)
                {
                    task.CompletedDate = DateTime.Now;
                }
            }
            else
            {
                task.IsCompleted = false;
                task.CompletedDate = null;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Task updated successfully!";

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // 🔹 ADMIN & MANAGER: DELETE TASK
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            if (!IsManagerOrAdmin())
            {
                return RedirectToAction("Login", "Admin");
            }

            var task = await _context.Tasks.FindAsync(id);
            if (task != null)
            {
                _context.Tasks.Remove(task);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Task deleted successfully.";
            }
            else
            {
                TempData["Error"] = "Task not found.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // 🔹 AJAX DETAILS ENDPOINT (MODAL)
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> GetTaskDetails(int id)
        {
            var task = await _context.Tasks
                .Include(t => t.Employee)
                .ThenInclude(e => e!.Department)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null)
            {
                return NotFound(new { message = "Task not found" });
            }

            var isOverdue = task.DueDate.HasValue && task.DueDate.Value.Date < DateTime.Today && task.Status != "Completed";

            return Json(new
            {
                id = task.Id,
                title = task.Title,
                description = task.Description ?? "No description provided.",
                employeeName = task.Employee?.Name ?? "Unassigned",
                departmentName = task.Employee?.Department?.DepartmentName ?? "General",
                priority = task.Priority,
                status = task.Status,
                assignedDate = task.Date.ToString("MMM dd, yyyy"),
                dueDate = task.DueDate.HasValue ? task.DueDate.Value.ToString("MMM dd, yyyy") : "No deadline",
                assignedBy = task.AssignedBy ?? "HR Administration",
                isOverdue = isOverdue,
                isCompleted = task.IsCompleted || task.Status == "Completed",
                completedDate = task.CompletedDate.HasValue ? task.CompletedDate.Value.ToString("MMM dd, yyyy hh:mm tt") : null,
                employeeRemarks = task.EmployeeRemarks
            });
        }

        // ==========================================
        // 🔹 EMPLOYEE PANEL: MY ASSIGNED TASKS
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> MyTasks(string tab = "all")
        {
            var empId = GetCurrentEmployeeId();
            if (!empId.HasValue)
            {
                return RedirectToAction("Login", "Employee");
            }

            var employee = await _context.Employees
                .Include(e => e.Department)
                .FirstOrDefaultAsync(e => e.EmployeeId == empId.Value);

            if (employee == null)
            {
                return RedirectToAction("Login", "Employee");
            }

            var allTasks = await _context.Tasks
                .Where(t => t.EmployeeId == empId.Value)
                .OrderByDescending(t => t.Date)
                .ToListAsync();

            var today = DateTime.Today;

            var pendingCount = allTasks.Count(t => t.Status == "Pending");
            var inProgressCount = allTasks.Count(t => t.Status == "In Progress");
            var completedCount = allTasks.Count(t => t.Status == "Completed" || t.IsCompleted);
            var overdueCount = allTasks.Count(t => t.DueDate.HasValue && t.DueDate.Value.Date < today && t.Status != "Completed" && !t.IsCompleted);

            // Filter by active tab
            var filteredTasks = tab.ToLower() switch
            {
                "pending" => allTasks.Where(t => t.Status == "Pending").ToList(),
                "inprogress" => allTasks.Where(t => t.Status == "In Progress").ToList(),
                "completed" => allTasks.Where(t => t.Status == "Completed" || t.IsCompleted).ToList(),
                "overdue" => allTasks.Where(t => t.DueDate.HasValue && t.DueDate.Value.Date < today && t.Status != "Completed" && !t.IsCompleted).ToList(),
                _ => allTasks
            };

            var vm = new EmployeeTaskVM
            {
                Employee = employee,
                ActiveTab = tab.ToLower(),
                TotalAssigned = allTasks.Count,
                PendingCount = pendingCount,
                InProgressCount = inProgressCount,
                CompletedCount = completedCount,
                OverdueCount = overdueCount,
                Tasks = filteredTasks
            };

            return View(vm);
        }

        // ==========================================
        // 🔹 EMPLOYEE PANEL: UPDATE TASK STATUS
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int taskId, string status, string? remarks)
        {
            var empId = GetCurrentEmployeeId();
            var isAdmin = IsAdminLoggedIn();

            if (!empId.HasValue && !isAdmin)
            {
                return RedirectToAction("Login", "Employee");
            }

            var task = await _context.Tasks.FindAsync(taskId);
            if (task == null)
            {
                TempData["Error"] = "Task not found.";
                return RedirectToAction(nameof(MyTasks));
            }

            // Security check: Employee can only update their own assigned task
            if (empId.HasValue && task.EmployeeId != empId.Value && !isAdmin)
            {
                TempData["Error"] = "Unauthorized action.";
                return RedirectToAction(nameof(MyTasks));
            }

            task.Status = status;

            if (!string.IsNullOrWhiteSpace(remarks))
            {
                task.EmployeeRemarks = remarks.Trim();
            }

            if (status == "Completed")
            {
                task.IsCompleted = true;
                task.CompletedDate = DateTime.Now;
            }
            else if (status == "In Progress")
            {
                task.IsCompleted = false;
                task.CompletedDate = null;
            }
            else if (status == "Pending")
            {
                task.IsCompleted = false;
                task.CompletedDate = null;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Task status updated to '{status}' successfully!";

            if (isAdmin && !empId.HasValue)
            {
                return RedirectToAction(nameof(Index));
            }

            return RedirectToAction(nameof(MyTasks));
        }
    }
}
