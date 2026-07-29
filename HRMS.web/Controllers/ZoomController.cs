using HRMS.BLL.Services;
using HRMS.Entities;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ZoomController : ControllerBase
    {
        private readonly IZoomService _zoomService;

        public ZoomController(IZoomService zoomService)
        {
            _zoomService = zoomService;
        }

        /// <summary>
        /// Test Zoom Authentication
        /// GET: /api/zoom/token
        /// </summary>
        [HttpGet("token")]
        public async Task<IActionResult> GetAccessToken()
        {
            try
            {
                var token = await _zoomService.GetAccessTokenAsync();

                return Ok(new
                {
                    Success = true,
                    AccessToken = token
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        /// <summary>
        /// Create Zoom Meeting
        /// POST: /api/zoom/create
        /// </summary>
        [HttpPost("create")]
        public async Task<IActionResult> CreateMeeting()
        {
            try
            {
                var request = new CreateMeetingRequest
                {
                    Topic = "HRMS Virtual Meeting",
                    StartTime = DateTime.Now.AddMinutes(5),
                    DurationMinutes = 60,
                    TimeZone = "Asia/Kolkata"
                };

                var meeting = await _zoomService.CreateMeetingAsync(request);

                return Ok(new
                {
                    Success = true,
                    MeetingId = meeting.Id,
                    Topic = meeting.Topic,
                    JoinUrl = meeting.JoinUrl,
                    StartUrl = meeting.StartUrl,
                    Password = meeting.Password,
                    HostEmail = meeting.HostEmail
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        /// <summary>
        /// Create Custom Meeting
        /// POST: /api/zoom/create-custom
        /// </summary>
        [HttpPost("create-custom")]
        public async Task<IActionResult> CreateCustomMeeting([FromBody] CreateMeetingRequest request)
        {
            try
            {
                var meeting = await _zoomService.CreateMeetingAsync(request);

                return Ok(new
                {
                    Success = true,
                    MeetingId = meeting.Id,
                    Topic = meeting.Topic,
                    JoinUrl = meeting.JoinUrl,
                    StartUrl = meeting.StartUrl,
                    Password = meeting.Password,
                    HostEmail = meeting.HostEmail
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        /// <summary>
        /// Generate SDK Signature
        /// GET: /api/zoom/signature/{meetingNumber}
        /// </summary>
        [HttpGet("signature/{meetingNumber}")]
        public async Task<IActionResult> GetSignature(long meetingNumber, int role = 0)
        {
            try
            {
                var signature = await _zoomService.GenerateSdkSignatureAsync(meetingNumber, role);

                return Ok(new
                {
                    success = true,
                    signature = signature
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }
}