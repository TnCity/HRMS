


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
                Text = $" {e.Name} - ({e.EmployeeId})"
            })
            .ToList()
        };

        return View(vm);
    }

    // AUTO-FILL SALARY DETAILS

   
    [HttpGet]
    public async Task<IActionResult> GetEmployeeSalary(int id)
    {
        var emp = await _context.Employees
            .Where(e => e.EmployeeId == id)
            .Select(e => new
            {
                basicSalary = e.Salary * 0.60m,
                hra = e.Salary * 0.20m,
                da = e.Salary * 0.10m,
                pf = e.Salary * 0.05m,
                tax = e.Salary * 0.05m,
                otherAllowances = 0m,
                totalSalary = e.Salary
            })
            .FirstOrDefaultAsync();

        if (emp == null)
            return NotFound();

        return Json(emp);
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
                Text = $"{e.EmployeeId} - {e.Name}"
            })
            .ToList();

        return View(vm);
    }

    
}