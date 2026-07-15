//using HRMS.DAL;
//using HRMS.Entities;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;

//namespace HRMS.web.Controllers
//{
//    public class LeaveController : Controller
//    {
//        private readonly HRMSDbContext _context;

//        public LeaveController(HRMSDbContext context)
//        {
//            _context = context;
//        }
//        private bool IsAdminLoggedIn()
//        {
//            return HttpContext.Session.GetString("Admin") != null;
//        }
//        public IActionResult Apply()
//        {

//            return View();
//        }

//        [HttpPost]
//        public IActionResult Apply(LeaveRequest leave)
//        {
//            var employeeId = HttpContext.Session.GetInt32("EmployeeId");

//            if (employeeId == null)
//            {
//                return RedirectToAction("Login", "Employee");
//            }

//            if (leave.FromDate > leave.ToDate)
//            {
//                ModelState.AddModelError("", "From Date cannot be later than To Date.");
//            }

//            if (!ModelState.IsValid)
//            {
//                return View(leave);
//            }

//            leave.EmployeeId = employeeId.Value; 
//            leave.Status = "Pending";
//            leave.AppliedOn = DateTime.Now;

//            _context.LeaveRequests.Add(leave);
//            _context.SaveChanges();

//            TempData["success"] = "Leave applied successfully!";

//            return RedirectToAction("MyLeaves");
//        }

//        //------------------------------------- Employee view ----------------------------------
//        public IActionResult MyLeaves()
//        {
//            var empId = HttpContext.Session.GetInt32("EmployeeId");

//            if (empId == null)
//                return RedirectToAction("Login", "Employee");

//            var leaves = _context.LeaveRequests
//                .Where(l => l.EmployeeId == empId)
//                .ToList();

//            return View(leaves);
//        }

//        //-------------------------------------- ✅ ADMIN VIEW -----------------------------------
//        public IActionResult Manage()        
//        {
//            if (!IsAdminLoggedIn())
//                return RedirectToAction("Login", "Admin");

//            var leaves = _context.LeaveRequests
//                .Include(l => l.Employee)
//                .ToList();

//            return View(leaves);
//        }

//        // ✅ APPROVE
//        public IActionResult Approve(int id)
//        {
//            var leave = _context.LeaveRequests.Find(id);

//            if (leave != null)
//            {
//                leave.Status = "Approved";
//                _context.SaveChanges();
//            }

//            return RedirectToAction("Manage");
//        }

//        // ✅ REJECT
//        public IActionResult Reject(int id)
//        {
//            var leave = _context.LeaveRequests.Find(id);

//            if (leave != null)
//            {
//                leave.Status = "Rejected";
//                _context.SaveChanges();
//            }

//            return RedirectToAction("Manage");
//        }
//    }
//}


using HRMS.DAL;
using HRMS.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Web.Controllers
{
    public class LeaveController : Controller
    {
        private readonly HRMSDbContext _context;

        public LeaveController(HRMSDbContext context)
        {
            _context = context;
        }

        //=========================
        // Session Checks
        //=========================

        private bool IsAdminLoggedIn()
        {
            return HttpContext.Session.GetString("Admin") != null;
        }

        private int? GetEmployeeId()
        {
            return HttpContext.Session.GetInt32("EmployeeId");
        }

        //=========================
        // Employee Apply Leave
        //=========================

        [HttpGet]
        public IActionResult Apply()
        {
            if (GetEmployeeId() == null)
                return RedirectToAction("Login", "Employee");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(LeaveRequest leave)
        {
            var employeeId = GetEmployeeId();

            if (employeeId == null)
                return RedirectToAction("Login", "Employee");

            if (leave.FromDate > leave.ToDate)
            {
                ModelState.AddModelError("", "From Date cannot be later than To Date.");
            }

            // Check overlapping leave
            bool overlap = await _context.LeaveRequests.AnyAsync(l =>
                l.EmployeeId == employeeId &&
                leave.FromDate <= l.ToDate &&
                leave.ToDate >= l.FromDate);

            if (overlap)
            {
                ModelState.AddModelError("", "You already have a leave request during these dates.");
            }

            if (!ModelState.IsValid)
                return View(leave);

            leave.EmployeeId = employeeId.Value;
            leave.Status = "Pending";
            leave.AppliedOn = DateTime.Now;

            // Optional (only if your model has TotalDays)
            // leave.TotalDays = (leave.ToDate - leave.FromDate).Days + 1;

            _context.LeaveRequests.Add(leave);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Leave applied successfully.";

            return RedirectToAction(nameof(MyLeaves));
        }

        //=========================
        // Employee Leave History
        //=========================

        public async Task<IActionResult> MyLeaves()
        {
            var employeeId = GetEmployeeId();

            if (employeeId == null)
                return RedirectToAction("Login", "Employee");

            var leaves = await _context.LeaveRequests
                .Where(l => l.EmployeeId == employeeId)
                .OrderByDescending(l => l.AppliedOn)
                .ToListAsync();

            return View(leaves);
        }

        //=========================
        // Admin Manage Leaves
        //=========================

        public async Task<IActionResult> Manage()
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Admin");

            var leaves = await _context.LeaveRequests
                .Include(l => l.Employee)
                .OrderByDescending(l => l.AppliedOn)
                .ToListAsync();

            return View(leaves);
        }

        //=========================
        // Approve Leave
        //=========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Admin");

            var leave = await _context.LeaveRequests.FindAsync(id);

            if (leave == null)
                return NotFound();

            if (leave.Status != "Pending")
            {
                TempData["Error"] = "This leave request has already been processed.";
                return RedirectToAction(nameof(Manage));
            }

            leave.Status = "Approved";

            await _context.SaveChangesAsync();

            TempData["Success"] = "Leave approved successfully.";

            return RedirectToAction(nameof(Manage));
        }

        //=========================
        // Reject Leave
        //=========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Admin");

            var leave = await _context.LeaveRequests.FindAsync(id);

            if (leave == null)
                return NotFound();

            if (leave.Status != "Pending")
            {
                TempData["Error"] = "This leave request has already been processed.";
                return RedirectToAction(nameof(Manage));
            }

            leave.Status = "Rejected";

            await _context.SaveChangesAsync();

            TempData["Success"] = "Leave rejected successfully.";

            return RedirectToAction(nameof(Manage));
        }
    }
}