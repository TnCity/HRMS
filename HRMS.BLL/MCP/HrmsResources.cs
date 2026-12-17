using System.ComponentModel;
using System.Text.Json;
using HRMS.DAL;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;

namespace HRMS.BLL.MCP
{
    [McpServerResourceType]
    public sealed class HrmsResources
    {
        private readonly HRMSDbContext _context;

        public HrmsResources(HRMSDbContext context)
        {
            _context = context;
        }

        [McpServerResource(UriTemplate = "hrms://org/departments", Name = "HRMS Departments", MimeType = "application/json")]
        [Description("Department directory with employee headcounts.")]
        public async Task<string> GetDepartmentsResourceAsync(CancellationToken cancellationToken = default)
        {
            var data = await _context.Departments
                .AsNoTracking()
                .Select(d => new
                {
                    d.DepartmentId,
                    d.DepartmentName,
                    EmployeeCount = _context.Employees.Count(e => e.DepartmentId == d.DepartmentId)
                })
                .OrderBy(d => d.DepartmentName)
                .ToListAsync(cancellationToken);

            return JsonSerializer.Serialize(data);
        }

        [McpServerResource(UriTemplate = "hrms://calendar/holidays", Name = "HRMS Holidays", MimeType = "application/json")]
        [Description("Company holiday calendar.")]
        public async Task<string> GetHolidaysResourceAsync(CancellationToken cancellationToken = default)
        {
            var data = await _context.Holidays
                .AsNoTracking()
                .OrderBy(h => h.HolidayDate)
                .Select(h => new
                {
                    h.HolidayId,
                    h.HolidayName,
                    HolidayDate = h.HolidayDate.ToString("yyyy-MM-dd"),
                    h.Description
                })
                .ToListAsync(cancellationToken);

            return JsonSerializer.Serialize(data);
        }
    }
}

