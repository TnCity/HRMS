using HRMS.Entities;

namespace HRMS.BLL.Services
{
    public interface IZoomService
    {
        // Get Server-to-Server OAuth access token
        Task<string> GetAccessTokenAsync();

        // Create a Zoom Meeting
        Task<ZoomMeetingResponse> CreateMeetingAsync(CreateMeetingRequest request);

        // Generate Meeting SDK Signature
        Task<string> GenerateSdkSignatureAsync(long meetingNumber, int role);
    }
}