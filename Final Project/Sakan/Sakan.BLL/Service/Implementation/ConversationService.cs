using Microsoft.EntityFrameworkCore;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;

namespace Sakan.BLL.Service.Implementation
{
    internal class ConversationService : IConversationService
    {
        private readonly ApplicationDbContext _context;

        public ConversationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<(bool Success, string Message, int? Data)> CreateForBooking(int bookingId)
        {
            if (bookingId <= 0)
                return (false, "Booking id is required", null);

            var existingId = await _context.Conversations
                .AsNoTracking()
                .Where(c => c.BookingId == bookingId)
                .Select(c => (int?)c.Id)
                .FirstOrDefaultAsync();

            if (existingId.HasValue)
                return (true, "OK", existingId.Value);

            var conversation = new Conversation
            {
                BookingId = bookingId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Conversations.Add(conversation);
            await _context.SaveChangesAsync();

            return (true, "OK", conversation.Id);
        }
    }
}