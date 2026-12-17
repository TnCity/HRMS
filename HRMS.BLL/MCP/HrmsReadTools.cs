using System.ComponentModel;
using HRMS.DAL;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;

namespace HRMS.BLL.MCP
{
    [McpServerToolType]
    public sealed class HrmsReadTools
    {
        private readonly HRMSDbContext _context;
        private readonly IMcpExecutionContext _executionContext;
        private readonly McpSettings _settings;

        public HrmsReadTools(
            HRMSDbContext context,
            IMcpExecutionContext executionContext,
            IOptions<McpSettings> settings)
        {
            _context = context;
            _executionContext = executionContext;
            _settings = settings.Value;
        }

        private bool CanReadOrgWideSensitiveData =>
            _executionContext.IsAdmin ||
            (!_executionContext.IsAuthenticated && _settings.AllowOrgQueriesWithoutUserContext);

        private static async Task<int> SafeCountAsync(Func<Task<int>> countAction)
        {
            try
            {
                return await countAction();
            }
            catch (SqlException ex) when (ex.Number == 208)
            {
                return 0;
            }
        }

        [McpServerTool(Name = "get_organization_overview", ReadOnly = true)]
        [Description("Get high-level HRMS counts: total employees, departments, open jobs, candidates, upcoming holidays, and pending leave requests.")]
        public async Task<object> GetOrganizationOverviewAsync(CancellationToken cancellationToken = default)
        {
            var today = DateTime.Today;

            return new
            {
                TotalEmployees = await SafeCountAsync(() => _context.Employees.AsNoTracking().CountAsync(cancellationToken)),
                TotalDepartments = await SafeCountAsync(() => _context.Departments.AsNoTracking().CountAsync(cancellationToken)),
                OpenJobs = await SafeCountAsync(() => _context.Jobs.AsNoTracking().CountAsync(j => j.Status == "Open", cancellationToken)),
                TotalCandidates = await SafeCountAsync(() => _context.Candidates.AsNoTracking().CountAsync(cancellationToken)),
                UpcomingHolidays = await SafeCountAsync(() => _context.Holidays.AsNoTracking().CountAsync(h => h.HolidayDate >= today, cancellationToken)),
                PendingLeaveRequests = await SafeCountAsync(() => _context.LeaveRequests.AsNoTracking().CountAsync(l => l.Status == "Pending", cancellationToken)),
                TotalAttendanceRecords = await SafeCountAsync(() => _context.Attendances.AsNoTracking().CountAsync(cancellationToken))
            };
        }

        [McpServerTool(Name = "list_departments", ReadOnly = true)]
        [Description("List all organization departments along with employee counts per department.")]
        public async Task<object> ListDepartmentsAsync(CancellationToken cancellationToken = default)
        {
            var departments = await _context.Departments
                .AsNoTracking()
                .Select(d => new
                {
                    d.DepartmentId,
                    d.DepartmentName,
                    EmployeeCount = _context.Employees.Count(e => e.DepartmentId == d.DepartmentId)
                })
                .OrderBy(d => d.DepartmentName)
                .ToListAsync(cancellationToken);

            return new { Count = departments.Count, Departments = departments };
        }

        [McpServerTool(Name = "search_employees", ReadOnly = true)]
        [Description("Search employees by name, email, designation, or department name. Sensitive fields like passwords and salaries are never returned.")]
        public async Task<object> SearchEmployeesAsync(
            [Description("Optional name, email, or designation filter.")] string? query = null,
            [Description("Optional department name filter.")] string? departmentName = null,
            [Description("Maximum number of records to return (1-25).")] int limit = 10,
            CancellationToken cancellationToken = default)
        {
            if (!CanReadOrgWideSensitiveData && !_executionContext.EmployeeId.HasValue)
            {
                return new { Error = "Authorization required to view employee records." };
            }

            var cappedLimit = Math.Clamp(limit, 1, 25);

            var employeesQuery = _context.Employees
                .AsNoTracking()
                .Include(e => e.Department)
                .AsQueryable();

            if (!CanReadOrgWideSensitiveData && _executionContext.EmployeeId.HasValue)
            {
                employeesQuery = employeesQuery.Where(e => e.EmployeeId == _executionContext.EmployeeId.Value);
            }

            if (!string.IsNullOrWhiteSpace(query))
            {
                var term = query.Trim().ToLower();
                employeesQuery = employeesQuery.Where(e =>
                    e.Name.ToLower().Contains(term) ||
                    e.Email.ToLower().Contains(term) ||
                    e.Designation.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(departmentName))
            {
                var dept = departmentName.Trim().ToLower();
                employeesQuery = employeesQuery.Where(e =>
                    e.Department != null &&
                    e.Department.DepartmentName != null &&
                    e.Department.DepartmentName.ToLower().Contains(dept));
            }

            var employees = await employeesQuery
                .OrderBy(e => e.Name)
                .Take(cappedLimit)
                .Select(e => new
                {
                    e.EmployeeId,
                    e.EmployeeCode,
                    e.Name,
                    e.Email,
                    e.Designation,
                    e.Role,
                    Department = e.Department != null ? e.Department.DepartmentName : null,
                    JoinDate = e.JoinDate.ToString("yyyy-MM-dd")
                })
                .ToListAsync(cancellationToken);

            return new { Count = employees.Count, Employees = employees };
        }

        [McpServerTool(Name = "list_upcoming_holidays", ReadOnly = true)]
        [Description("List upcoming company holidays ordered by date.")]
        public async Task<object> ListUpcomingHolidaysAsync(
            [Description("Maximum number of holidays to return (1-25).")] int limit = 10,
            CancellationToken cancellationToken = default)
        {
            var cappedLimit = Math.Clamp(limit, 1, 25);
            var today = DateTime.Today;

            try
            {
                var holidays = await _context.Holidays
                    .AsNoTracking()
                    .Where(h => h.HolidayDate >= today)
                    .OrderBy(h => h.HolidayDate)
                    .Take(cappedLimit)
                    .Select(h => new
                    {
                        h.HolidayId,
                        h.HolidayName,
                        HolidayDate = h.HolidayDate.ToString("yyyy-MM-dd"),
                        h.Description
                    })
                    .ToListAsync(cancellationToken);

                if (holidays.Count == 0)
                {
                    holidays = await _context.Holidays
                        .AsNoTracking()
                        .OrderByDescending(h => h.HolidayDate)
                        .Take(cappedLimit)
                        .Select(h => new
                        {
                            h.HolidayId,
                            h.HolidayName,
                            HolidayDate = h.HolidayDate.ToString("yyyy-MM-dd"),
                            h.Description
                        })
                        .ToListAsync(cancellationToken);
                }

                return new { Count = holidays.Count, Holidays = holidays };
            }
            catch (SqlException ex) when (ex.Number == 208)
            {
                return new { Count = 0, Holidays = Array.Empty<object>(), Note = "Holidays table does not exist in the current database." };
            }
        }

        [McpServerTool(Name = "get_attendance_summary", ReadOnly = true)]
        [Description("Get attendance summary for a specific date (defaults to today). For non-admin employees, returns only their own attendance records.")]
        public async Task<object> GetAttendanceSummaryAsync(
            [Description("Optional date in yyyy-MM-dd format. Defaults to today.")] string? date = null,
            CancellationToken cancellationToken = default)
        {
            if (!CanReadOrgWideSensitiveData && !_executionContext.EmployeeId.HasValue)
            {
                return new { Error = "Authorization required to view attendance data." };
            }

            var targetDate = DateTime.Today;
            if (!string.IsNullOrWhiteSpace(date) && DateTime.TryParse(date, out var parsedDate))
            {
                targetDate = parsedDate.Date;
            }

            var dayStart = targetDate.Date;
            var dayEnd = dayStart.AddDays(1);

            if (!CanReadOrgWideSensitiveData && _executionContext.EmployeeId.HasValue)
            {
                var ownRecords = await _context.Attendances
                    .AsNoTracking()
                    .Where(a => a.EmployeeId == _executionContext.EmployeeId.Value)
                    .OrderByDescending(a => a.Date)
                    .Take(10)
                    .Select(a => new
                    {
                        Date = a.Date.ToString("yyyy-MM-dd"),
                        a.Status,
                        a.LoginTime,
                        a.LogoutTime,
                        a.WorkingHours
                    })
                    .ToListAsync(cancellationToken);

                return new { Scope = "Self", RecentAttendance = ownRecords };
            }

            var dayRecords = await _context.Attendances
                .AsNoTracking()
                .Where(a => a.Date >= dayStart && a.Date < dayEnd)
                .GroupBy(a => a.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);

            return new
            {
                Scope = "Organization",
                Date = targetDate.ToString("yyyy-MM-dd"),
                TotalForDate = dayRecords.Sum(x => x.Count),
                Breakdown = dayRecords
            };
        }

        [McpServerTool(Name = "list_leave_requests", ReadOnly = true)]
        [Description("List leave requests filtered by status (e.g. Pending, Approved, Rejected). Scoped to the current employee unless signed in as Admin.")]
        public async Task<object> ListLeaveRequestsAsync(
            [Description("Optional status filter such as Pending, Approved, or Rejected.")] string? status = "Pending",
            [Description("Maximum number of leave requests to return (1-25).")] int limit = 10,
            CancellationToken cancellationToken = default)
        {
            if (!CanReadOrgWideSensitiveData && !_executionContext.EmployeeId.HasValue)
            {
                return new { Error = "Authorization required to view leave requests." };
            }

            var cappedLimit = Math.Clamp(limit, 1, 25);

            var query = _context.LeaveRequests
                .AsNoTracking()
                .Include(l => l.Employee)
                .AsQueryable();

            if (!CanReadOrgWideSensitiveData && _executionContext.EmployeeId.HasValue)
            {
                query = query.Where(l => l.EmployeeId == _executionContext.EmployeeId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                var normalized = status.Trim().ToLower();
                query = query.Where(l => l.Status.ToLower() == normalized);
            }

            var leaves = await query
                .OrderByDescending(l => l.AppliedOn)
                .Take(cappedLimit)
                .Select(l => new
                {
                    l.Id,
                    EmployeeName = l.Employee != null ? l.Employee.Name : null,
                    LeaveType = l.LeaveType.ToString(),
                    FromDate = l.FromDate.ToString("yyyy-MM-dd"),
                    ToDate = l.ToDate.ToString("yyyy-MM-dd"),
                    l.Status,
                    l.Reason,
                    AppliedOn = l.AppliedOn.ToString("yyyy-MM-dd")
                })
                .ToListAsync(cancellationToken);

            return new { Count = leaves.Count, LeaveRequests = leaves };
        }

        [McpServerTool(Name = "list_open_jobs", ReadOnly = true)]
        [Description("List open job postings in HRMS recruitment.")]
        public async Task<object> ListOpenJobsAsync(
            [Description("Maximum number of jobs to return (1-25).")] int limit = 10,
            CancellationToken cancellationToken = default)
        {
            var cappedLimit = Math.Clamp(limit, 1, 25);

            var jobs = await _context.Jobs
                .AsNoTracking()
                .Where(j => j.Status == "Open")
                .OrderByDescending(j => j.JobId)
                .Take(cappedLimit)
                .Select(j => new
                {
                    j.JobId,
                    j.Title,
                    j.Department,
                    j.Location,
                    j.ExperienceRequired,
                    j.SalaryRange,
                    LastDate = j.LastDate.ToString("yyyy-MM-dd"),
                    j.Status
                })
                .ToListAsync(cancellationToken);

            return new { Count = jobs.Count, Jobs = jobs };
        }

        [McpServerTool(Name = "list_tasks", ReadOnly = true)]
        [Description("List assigned tasks optionally filtered by status (Pending, In Progress, Completed, On Hold). Scoped to the current employee unless signed in as Admin.")]
        public async Task<object> ListTasksAsync(
            [Description("Optional task status filter.")] string? status = null,
            [Description("Maximum number of tasks to return (1-25).")] int limit = 10,
            CancellationToken cancellationToken = default)
        {
            if (!CanReadOrgWideSensitiveData && !_executionContext.EmployeeId.HasValue)
            {
                return new { Error = "Authorization required to view tasks." };
            }

            var cappedLimit = Math.Clamp(limit, 1, 25);

            var query = _context.Tasks
                .AsNoTracking()
                .Include(t => t.Employee)
                .AsQueryable();

            if (!CanReadOrgWideSensitiveData && _executionContext.EmployeeId.HasValue)
            {
                query = query.Where(t => t.EmployeeId == _executionContext.EmployeeId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                var normalized = status.Trim().ToLower();
                query = query.Where(t => t.Status.ToLower() == normalized);
            }

            var tasks = await query
                .OrderByDescending(t => t.Date)
                .Take(cappedLimit)
                .Select(t => new
                {
                    t.Id,
                    t.Title,
                    EmployeeName = t.Employee != null ? t.Employee.Name : null,
                    t.Priority,
                    t.Status,
                    DueDate = t.DueDate.HasValue ? t.DueDate.Value.ToString("yyyy-MM-dd") : null,
                    t.IsCompleted
                })
                .ToListAsync(cancellationToken);

            return new { Count = tasks.Count, Tasks = tasks };
        }

        [McpServerTool(Name = "list_scheduled_meetings", ReadOnly = true)]
        [Description("List scheduled HRMS meeting rooms without exposing host start URLs or meeting passwords.")]
        public async Task<object> ListScheduledMeetingsAsync(
            [Description("Maximum number of meetings to return (1-25).")] int limit = 10,
            CancellationToken cancellationToken = default)
        {
            if (!CanReadOrgWideSensitiveData && !_executionContext.EmployeeId.HasValue)
            {
                return new { Error = "Authorization required to view scheduled meetings." };
            }

            var cappedLimit = Math.Clamp(limit, 1, 25);

            try
            {
                var meetings = await _context.Meetings
                    .AsNoTracking()
                    .Where(m => m.MeetingDate >= DateTime.Today)
                    .OrderBy(m => m.MeetingDate)
                    .ThenBy(m => m.StartTime)
                    .Take(cappedLimit)
                    .Select(m => new
                    {
                        m.MeetingRoomId,
                        m.Title,
                        MeetingDate = m.MeetingDate.ToString("yyyy-MM-dd"),
                        StartTime = m.StartTime.ToString(@"hh\:mm"),
                        EndTime = m.EndTime.ToString(@"hh\:mm"),
                        m.Status,
                        m.JoinUrl
                    })
                    .ToListAsync(cancellationToken);

                return new { Count = meetings.Count, Meetings = meetings };
            }
            catch (SqlException ex) when (ex.Number == 208)
            {
                return new { Count = 0, Meetings = Array.Empty<object>(), Note = "Meetings table does not exist in the current database." };
            }
        }
    }
}

