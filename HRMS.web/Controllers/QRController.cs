using HRMS.BLL.Services;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.web.Controllers
{
    public class QRController : Controller
    {
        private readonly EmployeeService _employeeService;
        private readonly QRCodeService _qrService;

        public QRController(
            EmployeeService employeeService,
            QRCodeService qrService)
        {
            _employeeService = employeeService;
            _qrService = qrService;
        }

        public IActionResult Generate(int id)
        {
            var employee = _employeeService.GetEmployeeById(id);

            if (employee == null)
                return NotFound();

            string url = Url.Action(
                "Profile",
                "QR",
                new { id = employee.EmployeeId },
                Request.Scheme);

            byte[] qr = _qrService.GenerateQRCode(url);

            return File(qr, "image/png");
        }

        public IActionResult Profile(int id)
        {
            var employee = _employeeService.GetEmployeeById(id);

            if (employee == null)
                return NotFound();

            return View(employee);
        }
    }
}