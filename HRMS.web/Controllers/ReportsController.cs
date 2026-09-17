
using HRMS.BLL.Services;
using HRMS.DAL;
using HRMS.web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS.web.Controllers
{
    public class ReportsController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly PerformanceService _service;
        private readonly AttendanceService _attendanceService;

        public ReportsController(
            HRMSDbContext context,
            PerformanceService service,
            AttendanceService attendanceService)
        {
            _context = context;
            _service = service;
            _attendanceService = attendanceService;
        }
        private bool IsAdminLoggedIn()
        {
            return HttpContext.Session.GetString("Admin") != null;
        }
        // ===================== DASHBOARD =====================
        public IActionResult ManageReports()
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Admin");

            return View();
        }

        // ===================== ATTENDANCE =====================
        public IActionResult AttendanceReport()
        {
            if (HttpContext.Session.GetString("Admin") == null)
                return RedirectToAction("Login", "Admin");

            ViewBag.Employees = _context.Employees
                .OrderBy(e => e.Name)
                .Select(e => new
                {
                    Id = e.EmployeeId,
                    Name = e.Name
                }).ToList();

            // Detect latest available year and month with data
            var latestDate = _context.Attendances
                .OrderByDescending(a => a.Date)
                .Select(a => (DateTime?)a.Date)
                .FirstOrDefault();

            int defaultYear = latestDate?.Year ?? DateTime.Now.Year;
            int defaultMonth = latestDate?.Month ?? DateTime.Now.Month;

            ViewBag.DefaultYear = defaultYear;
            ViewBag.DefaultMonth = defaultMonth;

            var years = _context.Attendances
                .Select(a => a.Date.Year)
                .Distinct()
                .OrderByDescending(y => y)
                .ToList();

            if (!years.Contains(DateTime.Now.Year))
                years.Insert(0, DateTime.Now.Year);

            ViewBag.AvailableYears = years;

            return View();
        }

        // ===================== ALL EMPLOYEES ATTENDANCE (VIEW ALL) =====================
        [HttpGet]
        public async Task<JsonResult> GetAllEmployeesAttendance(int year, int month)
        {
            try
            {
                await _attendanceService.ProcessAttendanceAsync();
            }
            catch
            {
                // In case stored procedure is unavailable or already processed
            }

            var start = new DateTime(year, month, 1);
            var end = start.AddMonths(1);

            var attendances = await _context.Attendances
                .Where(a => a.Date >= start && a.Date < end)
                .ToListAsync();

            var employees = await _context.Employees
                .Include(e => e.Department)
                .OrderBy(e => e.Name)
                .ToListAsync();

            // Employee-level summary
            var empSummaries = employees.Select(emp =>
            {
                var empAtt = attendances.Where(a => a.EmployeeId == emp.EmployeeId).ToList();
                int present = empAtt.Count(a => a.Status == "Present");
                int absent = empAtt.Count(a => a.Status == "Absent");
                int leave = empAtt.Count(a => a.Status == "Leave");
                int incomplete = empAtt.Count(a => a.Status == "Incomplete");
                decimal totalHours = empAtt.Sum(a => a.WorkingHours);
                int activeDays = present + absent + leave + incomplete;
                decimal attendancePct = activeDays > 0 ? Math.Round(((decimal)present / activeDays) * 100, 1) : 0;
                decimal avgHours = present > 0 ? Math.Round(totalHours / present, 1) : 0;

                return new
                {
                    employeeId = emp.EmployeeId,
                    name = emp.Name,
                    employeeCode = emp.EmployeeCode.HasValue ? $"EMP-{emp.EmployeeCode.Value:D3}" : $"EMP-{emp.EmployeeId:D3}",
                    department = emp.Department?.DepartmentName ?? "General",
                    role = emp.Role ?? "Employee",
                    profileImage = emp.ProfileImagePath,
                    present,
                    absent,
                    leave,
                    incomplete,
                    totalHours,
                    avgHours,
                    attendancePct,
                    totalDays = activeDays
                };
            }).ToList();

            // Daily company-wide breakdown (for stacked bar chart)
            var dailyTrend = attendances
                .GroupBy(a => a.Date.Date)
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    rawDate = g.Key,
                    date = g.Key.ToString("dd MMM"),
                    day = g.Key.Day,
                    present = g.Count(a => a.Status == "Present"),
                    absent = g.Count(a => a.Status == "Absent"),
                    leave = g.Count(a => a.Status == "Leave"),
                    incomplete = g.Count(a => a.Status == "Incomplete"),
                    totalWorkingHours = g.Sum(a => a.WorkingHours)
                }).ToList();

            // Overall totals
            int totalPresent = attendances.Count(a => a.Status == "Present");
            int totalAbsent = attendances.Count(a => a.Status == "Absent");
            int totalLeave = attendances.Count(a => a.Status == "Leave");
            int totalIncomplete = attendances.Count(a => a.Status == "Incomplete");
            int grandTotal = totalPresent + totalAbsent + totalLeave + totalIncomplete;
            decimal overallPct = grandTotal > 0 ? Math.Round(((decimal)totalPresent / grandTotal) * 100, 1) : 0;
            decimal overallAvgHours = totalPresent > 0 ? Math.Round(attendances.Where(a => a.Status == "Present").Average(a => a.WorkingHours), 1) : 0;

            return Json(new
            {
                employees = empSummaries,
                dailyTrend,
                summary = new
                {
                    totalStaff = employees.Count,
                    totalPresent,
                    totalAbsent,
                    totalLeave,
                    totalIncomplete,
                    grandTotal,
                    overallPct,
                    overallAvgHours
                }
            });
        }

        public async Task<JsonResult> GetEmployeeAttendance(int empId, int year, int month)
        {
            try
            {
                await _attendanceService.ProcessAttendanceAsync();
            }
            catch {}

            var start = new DateTime(year, month, 1);
            var end = start.AddMonths(1);

            var data = await _context.Attendances
                .Where(a => a.EmployeeId == empId &&
                            a.Date >= start &&
                            a.Date < end)
                .OrderBy(a => a.Date)
                .ToListAsync();

            var result = data
                .Select(a => new
                {
                    rawDate = a.Date,
                    date = a.Date.ToString("dd MMM"),
                    day = a.Date.Day,
                    status = a.Status,
                    workingHours = a.WorkingHours,
                    present = a.Status == "Present" ? 1 : 0,
                    absent = a.Status == "Absent" ? 1 : 0,
                    leave = a.Status == "Leave" ? 1 : 0,
                    incomplete = a.Status == "Incomplete" ? 1 : 0
                })
                .ToList();

            return Json(result);
        }

        // ===================== ATTENDANCE DETAILS =====================
        public async Task<JsonResult> GetAttendanceWithDetails(int empId, int year, int month)
        {
            try
            {
                await _attendanceService.ProcessAttendanceAsync();
            }
            catch {}

            var start = new DateTime(year, month, 1);
            var end = start.AddMonths(1);

            var emp = await _context.Employees
                .Where(e => e.EmployeeId == empId)
                .FirstOrDefaultAsync();

            var attendance = await _context.Attendances
                .Where(a => a.EmployeeId == empId &&
                            a.Date >= start && a.Date < end)
                .OrderBy(a => a.Date)
                .ToListAsync();

            Dictionary<DateTime, List<string>> rawGrouped = new();
            if (emp != null && emp.EmployeeCode.HasValue && emp.EmployeeCode.Value > 0)
            {
                try
                {
                    var rawLogs = await _context.AttendanceRawDatas
                        .Where(r => r.EmployeeCode == emp.EmployeeCode.Value &&
                                    r.Timestamp >= start &&
                                    r.Timestamp < end)
                        .ToListAsync();

                    rawGrouped = rawLogs
                        .GroupBy(r => r.Timestamp.Date)
                        .ToDictionary(
                            g => g.Key,
                            g => g.OrderBy(x => x.Timestamp)
                                  .Select(x => x.Timestamp.ToString("HH:mm"))
                                  .ToList()
                        );
                }
                catch
                {
                    // Fallback gracefully if raw punches table is unmapped or empty
                }
            }

            var result = attendance.Select(a => new
            {
                date = a.Date.ToString("dd MMM yyyy"),
                dayName = a.Date.ToString("ddd"),
                rawDate = a.Date,

                status = a.Status,
                login = a.LoginTime,
                logout = a.LogoutTime,
                totalHours = a.TotalHours,
                workingHours = a.WorkingHours,

                punches = rawGrouped.ContainsKey(a.Date.Date)
                    ? rawGrouped[a.Date.Date]
                    : new List<string>()
            })
            .OrderBy(x => x.rawDate)
            .ToList();

            return Json(result);
        }

        // ===================== PERFORMANCE =====================
        public async Task<IActionResult> PerformanceReport(int? year, int? month)
        {
            if (HttpContext.Session.GetString("Admin") == null)
                return RedirectToAction("Login", "Admin");

            int y = year ?? DateTime.Now.Year;
            int m = month ?? DateTime.Now.Month;

            if (m < 1 || m > 12)
                m = DateTime.Now.Month;

            await _service.GenerateMonthlyPerformance(y, m);

            var data = await _context.MonthlyPerformances
                .Include(x => x.Employee)
                .Where(x => x.Year == y && x.Month == m)
                .ToListAsync();

            var result = data.Select(x =>
            {
                int rating = x.Score switch
                {
                    >= 80 => 5,
                    >= 60 => 4,
                    >= 40 => 3,
                    >= 25 => 2,
                    _ => 1
                };

                string status = rating switch
                {
                    >= 4 => "Good",
                    3 => "Average",
                    _ => "Poor"
                };

                return new PerformanceVM
                {
                    EmployeeId = x.EmployeeId,
                    EmployeeName = x.Employee.Name,
                    TasksCompleted = x.TasksCompleted,
                    LeavesTaken = x.LeavesTaken,
                    ProductivityScore = x.Score,
                    Rating = rating,
                    Status = status
                };
            }).ToList();

            ViewBag.Year = y;
            ViewBag.Month = m;

            ViewBag.TotalEmployees = result.Count;
            ViewBag.TopPerformers = result.Count(x => x.Rating >= 4);
            ViewBag.Average = result.Count(x => x.Rating == 3);
            ViewBag.LowPerformers = result.Count(x => x.Rating <= 2);

            return View(result);
        }

        public async Task<JsonResult> GetPerformanceData(int? year, int? month)
        {
            int y = year ?? DateTime.Now.Year;
            int m = month ?? DateTime.Now.Month;

            if (m < 1 || m > 12)
                m = DateTime.Now.Month;

            await _service.GenerateMonthlyPerformance(y, m);

            var data = await _context.MonthlyPerformances
                .Include(x => x.Employee)
                .Where(x => x.Year == y && x.Month == m)
                .ToListAsync();

            var result = data.Select(x => new
            {
                name = x.Employee.Name,
                score = x.Score
            });

            return Json(result);
        }

        // ===================== INDIVIDUAL PERFORMANCE =====================
        public async Task<IActionResult> IndividualPerformance(int? empId)
        {
            if (HttpContext.Session.GetString("Admin") == null)
                return RedirectToAction("Login", "Admin");

            var employees = await _context.Employees
                .Include(e => e.Department)
                .OrderBy(e => e.Name)
                .ToListAsync();

            ViewBag.Employees = employees
                .Select(e => new
                {
                    Id = e.EmployeeId,
                    Name = e.Name,
                    Code = e.EmployeeCode.HasValue ? $"EMP-{e.EmployeeCode.Value:D3}" : $"EMP-{e.EmployeeId:D3}",
                    Department = e.Department?.DepartmentName ?? "General"
                }).ToList();

            if (empId == null)
                return View(new List<PerformanceVM>());

            var emp = employees.FirstOrDefault(e => e.EmployeeId == empId);
            if (emp == null)
                return View(new List<PerformanceVM>());

            ViewBag.SelectedEmployee = emp;

            // Generate monthly performance for the past 6 months to ensure current & historic data is computed
            var now = DateTime.Now;
            for (int i = 5; i >= 0; i--)
            {
                var targetDate = now.AddMonths(-i);
                try
                {
                    await _service.GenerateMonthlyPerformance(targetDate.Year, targetDate.Month);
                }
                catch
                {
                    // Ignore transient calculation errors if any month has boundary issues
                }
            }

            var monthlyData = await _context.MonthlyPerformances
                .Where(x => x.EmployeeId == empId)
                .OrderBy(x => x.Year)
                .ThenBy(x => x.Month)
                .ToListAsync();

            // Build full chronological list of PerformanceVM
            var result = new List<PerformanceVM>();
            PerformanceVM? prevVm = null;

            foreach (var record in monthlyData)
            {
                int rating = record.Score switch
                {
                    >= 80 => 5,
                    >= 60 => 4,
                    >= 40 => 3,
                    >= 25 => 2,
                    _ => 1
                };

                string status = rating switch
                {
                    >= 4 => "Good",
                    3 => "Average",
                    _ => "Poor"
                };

                var dt = new DateTime(record.Year, record.Month, 1);
                var vm = new PerformanceVM
                {
                    EmployeeId = emp.EmployeeId,
                    EmployeeName = emp.Name,
                    DepartmentName = emp.Department?.DepartmentName ?? "General",
                    Designation = emp.Designation,
                    Role = emp.Role,
                    Email = emp.Email,
                    ProfileImagePath = emp.ProfileImagePath,
                    Year = record.Year,
                    Month = record.Month,
                    MonthName = dt.ToString("MMM yyyy"),
                    TasksCompleted = record.TasksCompleted,
                    LeavesTaken = record.LeavesTaken,
                    ProductivityScore = record.Score,
                    Rating = rating,
                    Status = status,
                    ScoreDelta = prevVm != null ? record.Score - prevVm.ProductivityScore : 0
                };

                result.Add(vm);
                prevVm = vm;
            }

            if (result.Any())
            {
                var latest = result.Last();
                ViewBag.LatestPerformance = latest;
                ViewBag.AverageScore = Math.Round(result.Average(x => x.ProductivityScore), 1);
                ViewBag.TotalTasks = result.Sum(x => x.TasksCompleted);
                ViewBag.TotalLeaves = result.Sum(x => x.LeavesTaken);
                ViewBag.HighestScore = result.Max(x => x.ProductivityScore);
                ViewBag.LatestRating = latest.Rating;
                ViewBag.LatestStatus = latest.Status;
            }

            ViewBag.MonthlyData = result;

            return View(result);
        }
    }
}