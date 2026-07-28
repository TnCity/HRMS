using Microsoft.AspNetCore.Mvc;

namespace HRMS.web.Controllers
{
    public class MeetingApiController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
