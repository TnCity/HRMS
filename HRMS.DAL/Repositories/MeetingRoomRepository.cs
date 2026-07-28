using HRMS.Entities;
using Microsoft.EntityFrameworkCore;

namespace HRMS.DAL.Repositories
{
    public class MeetingRoomRepository : IMeetingRoomRepository
    {
        private readonly HRMSDbContext _context;

        public MeetingRoomRepository(HRMSDbContext context)
        {
            _context = context;
        }

        // Get All Meetings
        public async Task<List<MeetingRoom>> GetAllAsync()
        {
            return await _context.Meetings
                .Include(m => m.CreatedByEmployee)
                .OrderByDescending(m => m.MeetingDate)
                .ToListAsync();
        }

        // Get Meeting By Id
        public async Task<MeetingRoom?> GetByIdAsync(int id)
        {
            return await _context.Meetings
                .Include(m => m.CreatedByEmployee)
                .FirstOrDefaultAsync(m => m.MeetingRoomId == id);
        }

        // Add Meeting
        public async Task AddAsync(MeetingRoom meetingRoom)
        {
            _context.Meetings.Add(meetingRoom);
            await _context.SaveChangesAsync();
        }

        // Update Meeting
        public async Task UpdateAsync(MeetingRoom meetingRoom)
        {
            _context.Meetings.Update(meetingRoom);
            await _context.SaveChangesAsync();
        }

        // Delete Meeting
        public async Task DeleteAsync(int id)
        {
            var meeting = await _context.Meetings.FindAsync(id);

            if (meeting != null)
            {
                _context.Meetings.Remove(meeting);
                await _context.SaveChangesAsync();
            }
        }
    }
}