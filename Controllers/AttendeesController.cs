using Assignment1.Data;
using Assignment1.Hubs;
using Assignment1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Assignment1.Controllers;

[Authorize]
[Route("events/{eventId:int}/attendees")]
public class AttendeesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IHubContext<EventHub> _hubContext;
    private readonly UserManager<IdentityUser> _userManager;

    public AttendeesController(
        ApplicationDbContext context,
        IHubContext<EventHub> hubContext,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _hubContext = hubContext;
        _userManager = userManager;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int eventId)
    {
        var selectedEvent = await _context.Events
            .Include(e => e.Attendees)
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (selectedEvent == null)
        {
            return NotFound();
        }

        return View(selectedEvent);
    }

    [HttpPost("register")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        int eventId,
        string? name)
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (userId == null)
        {
            return Challenge();
        }

        var selectedEvent = await _context.Events
            .FindAsync(eventId);

        if (selectedEvent == null)
        {
            return NotFound();
        }

        var alreadyRegistered = await _context.Attendees
            .AnyAsync(a =>
                a.EventId == eventId &&
                a.UserId == userId);

        if (alreadyRegistered)
        {
            TempData["Error"] =
                "You are already registered for this event.";

            return RedirectToAction(
                "Details", "Event", new { id = eventId });
        }

        if (string.IsNullOrWhiteSpace(name) ||
            name.Trim().Length > 100)
        {
            TempData["Error"] =
                "Please enter a valid name.";

            return RedirectToAction(
                "Details", "Event", new { id = eventId });
        }

        var user = await _userManager.GetUserAsync(User);

        if (user == null || string.IsNullOrWhiteSpace(user.Email))
        {
            return BadRequest("User email not found.");
        }

        var attendee = new Attendee
        {
            Name = name.Trim(),
            Email = user.Email,
            UserId = userId,
            EventId = eventId
        };

        _context.Attendees.Add(attendee);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqlException sqlException &&
            (sqlException.Number == 2601 ||
             sqlException.Number == 2627))
        {
            TempData["Error"] =
                "You are already registered for this event.";

            return RedirectToAction(
                "Details", "Event", new { id = eventId });
        }

        await BroadcastAttendeesAsync(
            eventId, attendee.Name);

        if (!string.IsNullOrEmpty(selectedEvent.OrganizerUserId))
        {
            await _hubContext.Clients
                .User(selectedEvent.OrganizerUserId)
                .SendAsync(
                    "OrganizerNotification",
                    $"{attendee.Email} just registered for your {selectedEvent.Title}.");
        }

        TempData["Success"] =
            "You have successfully registered.";

        return RedirectToAction(
            "Details", "Event", new { id = eventId });
    }

    [HttpPost("unregister")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unregister(int eventId)
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (userId == null)
        {
            return Challenge();
        }

        var attendee = await _context.Attendees
            .FirstOrDefaultAsync(a =>
                a.EventId == eventId &&
                a.UserId == userId);

        if (attendee == null)
        {
            return NotFound();
        }

        _context.Attendees.Remove(attendee);
        await _context.SaveChangesAsync();

        await BroadcastAttendeesAsync(eventId);

        TempData["Success"] =
            "You have successfully unregistered.";

        return RedirectToAction(
            "Details", "Event", new { id = eventId });
    }

    [Authorize(Roles = "Organizer")]
    [HttpGet("create")]
    public async Task<IActionResult> Create(int eventId)
    {
        var selectedEvent = await _context.Events
            .FindAsync(eventId);

        if (selectedEvent == null)
        {
            return NotFound();
        }

        ViewBag.EventId = eventId;
        ViewBag.EventTitle = selectedEvent.Title;

        return View();
    }

    [Authorize(Roles = "Organizer")]
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int eventId,
        [Bind("Name,Email")] Attendee attendee)
    {
        var selectedEvent = await _context.Events
            .FindAsync(eventId);

        if (selectedEvent == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.EventId = eventId;
            ViewBag.EventTitle = selectedEvent.Title;

            return View(attendee);
        }

        attendee.Id = Guid.NewGuid().ToString();
        attendee.EventId = eventId;

        _context.Attendees.Add(attendee);
        await _context.SaveChangesAsync();

        await BroadcastAttendeesAsync(
            eventId, attendee.Name);

        return RedirectToAction(nameof(Index), new { eventId });
    }

    [Authorize(Roles = "Organizer")]
    [HttpGet("{id}/edit")]
    public async Task<IActionResult> Edit(
        int eventId,
        string id)
    {
        var attendee = await _context.Attendees
            .FirstOrDefaultAsync(a =>
                a.Id == id &&
                a.EventId == eventId);

        if (attendee == null)
        {
            return NotFound();
        }

        return View(attendee);
    }

    [Authorize(Roles = "Organizer")]
    [HttpPost("{id}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int eventId,
        string id,
        [Bind("Name,Email")] Attendee attendee)
    {
        var existingAttendee = await _context.Attendees
            .FirstOrDefaultAsync(a =>
                a.Id == id &&
                a.EventId == eventId);

        if (existingAttendee == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            attendee.Id = id;
            attendee.EventId = eventId;

            return View(attendee);
        }

        existingAttendee.Name = attendee.Name;
        existingAttendee.Email = attendee.Email;

        await _context.SaveChangesAsync();

        await BroadcastAttendeesAsync(eventId);

        return RedirectToAction(nameof(Index), new { eventId });
    }

    [Authorize(Roles = "Organizer")]
    [HttpGet("{id}/delete")]
    public async Task<IActionResult> Delete(
        int eventId,
        string id)
    {
        var attendee = await _context.Attendees
            .FirstOrDefaultAsync(a =>
                a.Id == id &&
                a.EventId == eventId);

        if (attendee == null)
        {
            return NotFound();
        }

        return View(attendee);
    }

    [Authorize(Roles = "Organizer")]
    [HttpPost("{id}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(
        int eventId,
        string id)
    {
        var attendee = await _context.Attendees
            .FirstOrDefaultAsync(a =>
                a.Id == id &&
                a.EventId == eventId);

        if (attendee == null)
        {
            return NotFound();
        }

        _context.Attendees.Remove(attendee);
        await _context.SaveChangesAsync();

        await BroadcastAttendeesAsync(eventId);

        return RedirectToAction(nameof(Index), new { eventId });
    }

    private async Task BroadcastAttendeesAsync(
        int eventId,
        string? newAttendeeName = null)
    {
        var attendees = await _context.Attendees
            .Where(a => a.EventId == eventId)
            .OrderBy(a => a.Name)
            .Select(a => a.Name)
            .ToListAsync();

        await _hubContext.Clients
            .Group($"event-{eventId}")
            .SendAsync(
                "AttendeesUpdated",
                attendees.Count,
                newAttendeeName,
                attendees);
    }
}
