using Assignment1.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Assignment1.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();

        await context.Database.MigrateAsync();

        string[] roles = { "Organizer", "Attendee" };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(
                    new IdentityRole(role));

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        string.Join("; ", result.Errors.Select(e => e.Description)));
                }
            }
        }

        await SeedUserAsync(
            userManager,
            "organizer@lab6.local",
            configuration["SeedUsers:OrganizerPassword"],
            "Organizer");

        await SeedUserAsync(
            userManager,
            "attendee@lab6.local",
            configuration["SeedUsers:AttendeePassword"],
            "Attendee");

        var organizer = await userManager.FindByEmailAsync(
            "organizer@lab6.local");

        if (organizer == null)
        {
            throw new InvalidOperationException("Organizer not found.");
        }

        var existingEvents = await context.Events
            .Where(e => e.OrganizerUserId == null ||
                        e.OrganizerUserId == "")
            .ToListAsync();

        foreach (var eventItem in existingEvents)
        {
            eventItem.OrganizerUserId = organizer.Id;
        }

        await context.SaveChangesAsync();

        if (await context.Events.AnyAsync())
        {
            return;
        }

        var events = new List<Event>
        {
            new Event
            {
                Title = "Career Fair",
                Description = "Meet employers and explore career opportunities.",
                Date = new DateTime(2026, 12, 1),
                Location = "Gym",
                OrganizerUserId = organizer.Id,
                Attendees = new List<Attendee>
                {
                    new Attendee
                    {
                        Name = "John Smith",
                        Email = "john@example.com"
                    },
                    new Attendee
                    {
                        Name = "Jane Doe",
                        Email = "jane@example.com"
                    }
                }
            },
            new Event
            {
                Title = "Tech Talk",
                Description = "Learn about current trends in technology.",
                Date = new DateTime(2026, 12, 8),
                Location = "Auditorium",
                OrganizerUserId = organizer.Id,
                Attendees = new List<Attendee>
                {
                    new Attendee
                    {
                        Name = "Alice Brown",
                        Email = "alice@example.com"
                    },
                    new Attendee
                    {
                        Name = "Bob Wilson",
                        Email = "bob@example.com"
                    }
                }
            },
            new Event
            {
                Title = "Hack Night",
                Description = "Collaborate on programming projects.",
                Date = new DateTime(2026, 12, 15),
                Location = "Library",
                OrganizerUserId = organizer.Id,
                Attendees = new List<Attendee>
                {
                    new Attendee
                    {
                        Name = "Charlie Davis",
                        Email = "charlie@example.com"
                    },
                    new Attendee
                    {
                        Name = "Emma Taylor",
                        Email = "emma@example.com"
                    }
                }
            }
        };

        await context.Events.AddRangeAsync(events);
        await context.SaveChangesAsync();
    }

    private static async Task SeedUserAsync(
        UserManager<IdentityUser> userManager,
        string email,
        string? password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user == null)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    $"Missing seed password for {email}.");
            }

            user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var result = await userManager.AddToRoleAsync(user, role);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }
    }
}
