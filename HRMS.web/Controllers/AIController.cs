using HRMS.BLL.AI;
using HRMS.DAL;
using Microsoft.AspNetCore.Mvc;

public class AIController : Controller
{
    private readonly INvidiaAIService _nvidiaAI;
    private readonly HRMSDbContext _context;

    public AIController(HRMSDbContext context, INvidiaAIService nvidiaAI)
    {
        _context = context;
        _nvidiaAI = nvidiaAI;
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Ask(string question)
    {
        string answer;

        try
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                answer = "Please enter a question.";
            }
            else
            {
                string q = question.ToLower();

                // Employee Count
                if (q.Contains("how many employees") ||
                    q.Contains("employee count"))
                {
                    answer = $"There are {_context.Employees.Count()} employees in the organization.";
                }

                // Department Count
                else if (q.Contains("how many departments") ||
                         q.Contains("department count"))
                {
                    answer = $"There are {_context.Departments.Count()} departments.";
                }

                // Attendance Count
                else if (q.Contains("attendance count"))
                {
                    answer = $"Total attendance records: {_context.Attendances.Count()}";
                }

                // Leave Count
                else if (q.Contains("leave count") ||
                         q.Contains("leave requests"))
                {
                    answer = $"Total leave requests: {_context.LeaveRequests.Count()}";
                }

                // Job Count
                else if (q.Contains("job count"))
                {
                    answer = $"Total jobs posted: {_context.Jobs.Count()}";
                }

                // Candidate Count
                else if (q.Contains("candidate count"))
                {
                    answer = $"Total candidates: {_context.Candidates.Count()}";
                }

                // Holiday Count
                else if (q.Contains("holiday count"))
                {
                    answer = $"Total holidays: {_context.Holidays.Count()}";
                }

                // Employee List
                else if (q.Contains("show employees"))
                {
                    var employees = _context.Employees
                        .Take(10)
                        .Select(e => e.Name)
                        .ToList();

                    answer = "Employees: " + string.Join(", ", employees);
                }

                // Department List
                else if (q.Contains("show departments"))
                {
                    var departments = _context.Departments
                        .Select(d => d.DepartmentName)
                        .ToList();

                    answer = "Departments: " + string.Join(", ", departments);
                }
                // Holiday List
                else if (q.Contains("upcoming holidays"))
                {
                    var holidays = _context.Holidays
                        .OrderBy(h => h.HolidayDate)
                        .Take(10)
                        .Select(h => $"{h.HolidayName} ({h.HolidayDate:dd-MMM-yyyy})")
                        .ToList();

                    answer = string.Join("<br/>", holidays);
                }

                // Fallback to NVIDIA AI
                else
                {
                    answer = await _nvidiaAI.AskAsync(question);
                }
            }
        }
        catch (Exception ex)
        {
            answer = $"Error: {ex.Message}";
        }

        ViewBag.Question = question;
        ViewBag.Answer = answer;

        return View("Index");
    }
}