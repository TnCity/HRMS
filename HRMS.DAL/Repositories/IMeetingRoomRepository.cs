using HRMS.Entities;

namespace HRMS.DAL.Repositories
{
    public interface IMeetingRoomRepository
    {
        Task<List<MeetingRoom>> GetAllAsync();
        Task<MeetingRoom?> GetByIdAsync(int id);
        Task AddAsync(MeetingRoom meetingRoom);
        Task UpdateAsync(MeetingRoom meetingRoom);
        Task DeleteAsync(int id);
    }
}