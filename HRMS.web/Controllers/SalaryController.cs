


using HRMS.DAL;
using HRMS.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

public class SalaryController : Controller
{
    private readonly HRMSDbContext _context;

    public SalaryController(HRMSDbContext context)
    {
        _context = context;
    }

    private bool IsAdminLoggedIn()
    {
        return HttpContext.Session.GetString("Admin") != null;
    }

    // LIST
    public async Task<IActionResult> Index()
    {
        if (!IsAdminLoggedIn())
            return RedirectToAction("Login", "Admin");

        var data = await _context.SalaryStructures
            .Include(s => s.Employee)
            .ToListAsync();

        return View(data);
    }

    // CREATE - GET
    [HttpGet]
    public IActionResult Create()
    {
        if (!IsAdminLoggedIn())
            return RedirectToAction("Login", "Admin");

        var vm = new SalaryVM
        {
            Employees = _context.Employees
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeId.ToString(),
                    Text = e.Name
                })
                .ToList()
        };

        return View(vm);
    }

    // CREATE - POST
    [HttpPost]
    public async Task<IActionResult> Create(SalaryVM vm)
    {
        if (!IsAdminLoggedIn())
            return RedirectToAction("Login", "Admin");

        ModelState.Remove("Salary.Employee");

        if (vm.Salary.EmployeeId == 0)
        {
            ModelState.AddModelError("Salary.EmployeeId", "Please select employee");
        }

        if (ModelState.IsValid)
        {
            _context.SalaryStructures.Add(vm.Salary);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Create));
        }

        vm.Employees = _context.Employees
            .Select(e => new SelectListItem
            {
                Value = e.EmployeeId.ToString(),
                Text = e.Name
            })
            .ToList();

        return View(vm);
    }

    // AUTO-FILL SALARY DETAILS
    [HttpGet]
    public async Task<IActionResult> GetEmployeeSalary(int id)
    {
        if (!IsAdminLoggedIn())
            return RedirectToAction("Login", "Admin");

        var emp = await _context.Employees
            .Where(e => e.EmployeeId == id)
            .Select(e => new
            {
                basicSalary = e.Salary * 0.60m,   // 60%
                hra = e.Salary * 0.20m,           // 20%
                da = e.Salary * 0.10m,            // 10%
                pf = e.Salary * 0.05m,            // 5%
                tax = e.Salary * 0.05m,           // 5%
            })
            .FirstOrDefaultAsync();

        if (emp == null)
            return NotFound();

        return Json(emp);
    }
}