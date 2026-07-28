using HRMS.BLL.Services;
using HRMS.Entities;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Web.Controllers
{
    public class MeetingController : Controller
    {
        private readonly IMeetingRoomService _meetingRoomService;

        public MeetingController(IMeetingRoomService meetingRoomService)
        {
            _meetingRoomService = meetingRoomService;
        }

        // List
        public async Task<IActionResult> Index()
        {
            var meetings = await _meetingRoomService.GetAllAsync();
            return View(meetings);
        }

        // Create
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MeetingRoom meetingRoom)
        {
            if (!ModelState.IsValid)
                return View(meetingRoom);

            meetingRoom.CreatedDate = DateTime.Now;
            meetingRoom.Status = "Scheduled";

            await _meetingRoomService.AddAsync(meetingRoom);

            TempData["Success"] = "Meeting created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Details
        public async Task<IActionResult> Details(int id)
        {
            var meeting = await _meetingRoomService.GetByIdAsync(id);

            if (meeting == null)
                return NotFound();

            return View(meeting);
        }

        // Edit
        public async Task<IActionResult> Edit(int id)
        {
            var meeting = await _meetingRoomService.GetByIdAsync(id);

            if (meeting == null)
                return NotFound();

            return View(meeting);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(MeetingRoom meetingRoom)
        {
            if (!ModelState.IsValid)
                return View(meetingRoom);

            await _meetingRoomService.UpdateAsync(meetingRoom);

            TempData["Success"] = "Meeting updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Delete
        public async Task<IActionResult> Delete(int id)
        {
            var meeting = await _meetingRoomService.GetByIdAsync(id);

            if (meeting == null)
                return NotFound();

            return View(meeting);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _meetingRoomService.DeleteAsync(id);

            TempData["Success"] = "Meeting deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}