using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SM.Domain.Entities;
using SM.Infrastructure.Identity;

namespace SM.Infrastructure.Persistence;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<VenueSlot> VenueSlots => Set<VenueSlot>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<SwapRequest> SwapRequests => Set<SwapRequest>();
    public DbSet<BookingRestriction> BookingRestrictions => Set<BookingRestriction>();
    public DbSet<ViolationRecord> ViolationRecords => Set<ViolationRecord>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(b =>
        {
            b.Property(u => u.DisplayName).HasMaxLength(64).IsRequired();
        });

        builder.Entity<Venue>(b =>
        {
            b.ToTable("Venues");
            b.HasKey(v => v.Id);
            b.Property(v => v.Name).HasMaxLength(100).IsRequired();
            b.Property(v => v.Type).HasMaxLength(50).IsRequired();
            b.Property(v => v.Location).HasMaxLength(200).IsRequired();
            b.Property(v => v.IsActive).IsRequired();
        });

        builder.Entity<VenueSlot>(b =>
        {
            b.ToTable("VenueSlots");
            b.HasKey(s => s.Id);
            b.Property(s => s.StartTime).IsRequired();
            b.Property(s => s.EndTime).IsRequired();
            b.Property(s => s.Capacity).IsRequired();
            b.Property(s => s.OccupiedCount).IsRequired();
            b.Property(s => s.RowVersion).IsRowVersion();
            b.HasIndex(s => new { s.VenueId, s.StartTime }).IsUnique();
            b.HasOne(s => s.Venue)
                .WithMany()
                .HasForeignKey(s => s.VenueId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Reservation>(b =>
        {
            b.ToTable("Reservations");
            b.HasKey(r => r.Id);
            b.Property(r => r.RequesterId).HasMaxLength(450).IsRequired();
            b.Property(r => r.Status).IsRequired();
            b.Property(r => r.RowVersion).IsRowVersion();
            b.Property(r => r.CancelReason).HasMaxLength(300);
            b.HasOne(r => r.VenueSlot)
                .WithMany()
                .HasForeignKey(r => r.VenueSlotId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(r => r.RequesterId)
                .OnDelete(DeleteBehavior.Restrict);
            b.OwnsMany(r => r.Participants, p =>
            {
                p.ToJson("Participants");
                p.Property(x => x.UserId).HasJsonPropertyName("userId").HasMaxLength(450).IsRequired();
                p.Property(x => x.DisplayName).HasJsonPropertyName("displayName").HasMaxLength(64).IsRequired();
                p.Property(x => x.JoinedAt).HasJsonPropertyName("joinedAt").IsRequired();
                p.Property(x => x.IsInitiator).HasJsonPropertyName("isInitiator").IsRequired();
            });
        });

        builder.Entity<SwapRequest>(b =>
        {
            b.ToTable("SwapRequests");
            b.HasKey(s => s.Id);
            b.Property(s => s.RequesterId).HasMaxLength(450).IsRequired();
            b.Property(s => s.Status).IsRequired();
            b.Property(s => s.Reason).HasMaxLength(300);
            b.Property(s => s.RowVersion).IsRowVersion();
            b.HasOne(s => s.SourceReservation)
                .WithMany()
                .HasForeignKey(s => s.SourceReservationId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(s => s.TargetReservation)
                .WithMany()
                .HasForeignKey(s => s.TargetReservationId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(s => s.RequesterId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<BookingRestriction>(b =>
        {
            b.ToTable("BookingRestrictions");
            b.HasKey(x => x.UserId);
            b.Property(x => x.UserId).HasMaxLength(450);
            b.Property(x => x.RowVersion).IsRowVersion();
            b.HasOne<ApplicationUser>()
                .WithOne()
                .HasForeignKey<BookingRestriction>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ViolationRecord>(b =>
        {
            b.ToTable("ViolationRecords");
            b.HasKey(x => x.Id);
            b.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            b.Property(x => x.Reason).HasMaxLength(300).IsRequired();
            b.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AuditLog>(b =>
        {
            b.ToTable("AuditLogs");
            b.HasKey(x => x.Id);
            b.Property(x => x.ActorId).HasMaxLength(450).IsRequired();
            b.Property(x => x.Action).HasMaxLength(100).IsRequired();
            b.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
            b.Property(x => x.Reason).HasMaxLength(300);
            b.Property(x => x.Result).HasMaxLength(50);
            b.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(x => x.ActorId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
