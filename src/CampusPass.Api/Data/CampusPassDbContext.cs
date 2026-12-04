using CampusPass.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusPass.Api.Data;

public class CampusPassDbContext : DbContext
{
    /// <summary>
    /// Имя частичного уникального индекса D-04: не более одной активной
    /// регистрации пользователя на мероприятие.
    /// </summary>
    public const string ActiveRegistrationIndexName = "ux_registrations_active_event_user";

    public CampusPassDbContext(DbContextOptions<CampusPassDbContext> options)
        : base(options)
    {
    }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Registration> Registrations => Set<Registration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Event>(entity =>
        {
            entity.ToTable("events", table =>
            {
                // Последняя линия защиты SR-05 независимо от кода приложения.
                table.HasCheckConstraint("ck_events_capacity_positive", "\"Capacity\" > 0");
                table.HasCheckConstraint(
                    "ck_events_registered_count_range",
                    "\"RegisteredCount\" >= 0 AND \"RegisteredCount\" <= \"Capacity\"");
            });
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Title)
                .HasMaxLength(Event.TitleMaxLength)
                .IsRequired();

            entity.Property(e => e.Description)
                .HasMaxLength(Event.DescriptionMaxLength)
                .IsRequired();

            entity.Property(e => e.StartsAt).IsRequired();
            entity.Property(e => e.Capacity).IsRequired();
            entity.Property(e => e.RegisteredCount).IsRequired();
            entity.Property(e => e.AuthorId).IsRequired();

            entity.Property(e => e.State)
                .HasConversion<string>()
                .IsRequired();

            entity.HasIndex(e => new { e.State, e.StartsAt });
            entity.HasIndex(e => e.AuthorId);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(u => u.Id);

            entity.Property(u => u.Login)
                .HasMaxLength(User.LoginMaxLength)
                .IsRequired();

            entity.Property(u => u.DisplayName)
                .HasMaxLength(User.DisplayNameMaxLength)
                .IsRequired();

            entity.HasIndex(u => u.Login).IsUnique();
        });

        modelBuilder.Entity<Registration>(entity =>
        {
            entity.ToTable("registrations");
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Status)
                .HasConversion<string>()
                .IsRequired();

            entity.Property(r => r.CreatedAt).IsRequired();

            entity.HasOne<Event>()
                .WithMany()
                .HasForeignKey(r => r.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // D-04: уникальность активной регистрации обеспечивает СУБД.
            entity.HasIndex(r => new { r.EventId, r.UserId })
                .IsUnique()
                .HasDatabaseName(ActiveRegistrationIndexName)
                .HasFilter("\"Status\" = 'Active'");

            entity.HasIndex(r => r.UserId);
        });
    }
}
