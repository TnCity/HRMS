using HRMS.BLL.Services;
using HRMS.Entities;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Web.Controllers
{
    public class MeetingController : Controller
    {
        private readonly IMeetingRoomService _meetingRoomService;
        private readonly IZoomService _zoomService;

        public MeetingController(
            IMeetingRoomService meetingRoomService,
            IZoomService zoomService)
        {
            _meetingRoomService = meetingRoomService;
            _zoomService = zoomService;
        }
        private bool IsAdminLogin()
        {
            return HttpContext.Session.GetString("Admin") != null;
        }

        // List
        public async Task<IActionResult> Index()
        {
            if (!IsAdminLogin())
            {
                return RedirectToAction("Login", "Admin");
            }

            var meetings = await _meetingRoomService.GetAllAsync();
            return View(meetings);
        }

        // Create
        public IActionResult Create()
        {
            if (!IsAdminLogin())
            {
                return RedirectToAction("Login", "Admin");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MeetingRoom meetingRoom)
        {
            if (!IsAdminLogin())
            {
                return RedirectToAction("Login", "Admin");
            }
            if (!ModelState.IsValid)
                return View(meetingRoom);

            meetingRoom.CreatedDate = DateTime.Now;
            meetingRoom.Status = "Scheduled";

            await _meetingRoomService.AddAsync(meetingRoom);

            TempData["Success"] = "Meeting created successfully.";

            return RedirectToAction(nameof(Index));
        }
        public async Task<IActionResult> StartMeeting(int id)
        {
            var meeting = await _meetingRoomService.GetByIdAsync(id);

            if (meeting == null)
                return NotFound();

            // If Zoom meeting already exists, don't create another one
            if (!string.IsNullOrWhiteSpace(meeting.MeetingId))
            {
                TempData["Info"] = "Zoom meeting has already been created.";
                return RedirectToAction(nameof(Index));
            }

            var request = new CreateMeetingRequest
            {
                Topic = meeting.Title ?? "HRMS Meeting",
                StartTime = meeting.MeetingDate.Date.Add(meeting.StartTime),
                DurationMinutes = (int)(meeting.EndTime - meeting.StartTime).TotalMinutes,
                TimeZone = "Asia/Kolkata"
            };

            var zoomMeeting = await _zoomService.CreateMeetingAsync(request);

            meeting.MeetingId = zoomMeeting.Id.ToString();
            meeting.MeetingPassword = zoomMeeting.Password;
            meeting.JoinUrl = zoomMeeting.JoinUrl;
            meeting.StartUrl = zoomMeeting.StartUrl;
            meeting.Status = "Started";

            await _meetingRoomService.UpdateAsync(meeting);

            TempData["Success"] = "Zoom Meeting created successfully.";

            return RedirectToAction(nameof(Index));
        }
        //    Join Meeting  //
        public async Task<IActionResult> JoinMeeting(int id)
        {
            var meeting = await _meetingRoomService.GetByIdAsync(id);

            if (meeting == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(meeting.JoinUrl))
            {
                TempData["Error"] = "Meeting has not been started yet.";
                return RedirectToAction(nameof(Index));
            }

            return RedirectToAction(nameof(MeetingRoom), new { id });
        }


        // ----------------------------------------- meetingroom -----------------------------------------
        // -----------------------------------------------------------------------------------------------
        public async Task<IActionResult> MeetingRoom(int id)
        {
            var meeting = await _meetingRoomService.GetByIdAsync(id);

            if (meeting == null)
                return NotFound();

            return View(meeting);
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