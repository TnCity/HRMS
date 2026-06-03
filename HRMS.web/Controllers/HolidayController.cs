using HRMS.DAL;
using HRMS.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace HRMS.web.Controllers
{
    public class HolidayController : Controller
    {
        private readonly HRMSDbContext _context;

        public HolidayController(HRMSDbContext context)
        {
            _context = context;
        }
        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("Admin") != null;
        }

        private bool IsEmployee()
        {
            return HttpContext.Session.GetInt32("EmployeeId") != null;
        }

        //  -------------------  View Holiday List  -------------------------
        public IActionResult HolidayList()
        {
            if (!IsAdmin() && !IsEmployee())
            {
                return RedirectToAction("Index", "Home");
            }

            var holidays = _context.Holidays
                                   .OrderBy(h => h.HolidayDate)
                                   .ToList();

            return View(holidays);
        }

        // Holiday Controll
        public IActionResult EditHoliday(int id)
        {
            var holiday = _context.Holidays
                                  .FirstOrDefault(h => h.HolidayId == id);

            if (holiday == null)
            {
                return NotFound();
            }

            return View(holiday);
        }

        [HttpPost]
        public IActionResult EditHoliday(Holiday holiday)
        {
            if (ModelState.IsValid)
            {
                _context.Holidays.Update(holiday);
                _context.SaveChanges();

                return RedirectToAction("HolidayList", "Holiday");
            }

            return View(holiday);
        }

        public async Task<IActionResult> DeleteHoliday(int id)
        {
            var holiday = await _context.Holidays
                                        .FirstOrDefaultAsync(h => h.HolidayId == id);

            if (holiday == null)
            {
                return NotFound();
            }

            _context.Holidays.Remove(holiday);
            await _context.SaveChangesAsync();

            return RedirectToAction("HolidayList", "Holiday");
        }
    }
}
