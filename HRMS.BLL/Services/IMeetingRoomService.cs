using HRMS.Entities;

namespace HRMS.BLL.Services
{
    public interface IMeetingRoomService
    {
        Task<List<MeetingRoom>> GetAllAsync();

        Task<MeetingRoom?> GetByIdAsync(int id);

        Task AddAsync(MeetingRoom meetingRoom);

        Task UpdateAsync(MeetingRoom meetingRoom);

        Task DeleteAsync(int id);
    }
}