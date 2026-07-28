using HRMS.DAL.Repositories;
using HRMS.Entities;

namespace HRMS.BLL.Services
{
    public class MeetingRoomService : IMeetingRoomService
    {
        private readonly IMeetingRoomRepository _repository;

        public MeetingRoomService(IMeetingRoomRepository repository)
        {
            _repository = repository;
        }

        public async Task<List<MeetingRoom>> GetAllAsync()
        {
            return await _repository.GetAllAsync();
        }

        public async Task<MeetingRoom?> GetByIdAsync(int id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task AddAsync(MeetingRoom meetingRoom)
        {
            await _repository.AddAsync(meetingRoom);
        }

        public async Task UpdateAsync(MeetingRoom meetingRoom)
        {
            await _repository.UpdateAsync(meetingRoom);
        }

        public async Task DeleteAsync(int id)
        {
            await _repository.DeleteAsync(id);
        }
    }
}