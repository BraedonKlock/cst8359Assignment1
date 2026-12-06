using Assignment1.Data;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Assignment1.Hubs;

public class EventHub : Hub
{
    private readonly ApplicationDbContext _context;

    public EventHub(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<string>> JoinEvent(int eventId)
    {
        if (!await _context.Events.AnyAsync(e => e.Id == eventId))
        {
            throw new HubException("Event not found.");
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            $"event-{eventId}");

        return await _context.Attendees
            .Where(a => a.EventId == eventId)
            .OrderBy(a => a.Name)
            .Select(a => a.Name)
            .ToListAsync();
    }

    public async Task LeaveEvent(int eventId)
    {
        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            $"event-{eventId}");
    }
}
