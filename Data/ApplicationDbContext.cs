using Assignment1.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Assignment1.Data;

public class ApplicationDbContext : IdentityDbContext<IdentityUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Event> Events { get; set; }

    public DbSet<Attendee> Attendees { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Attendee>()
            .Property(a => a.UserId)
            .HasMaxLength(450);

        builder.Entity<Attendee>()
            .HasIndex(a => new { a.EventId, a.UserId })
            .IsUnique()
            .HasFilter("[UserId] IS NOT NULL");

        builder.Entity<Event>()
            .Property(e => e.OrganizerUserId)
            .HasMaxLength(450);
    }
}
