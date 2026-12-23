using ERP.Plugin.Travel.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Travel.Data;

/// <summary>
/// Persistence context of the Travel plugin (TDS v3.0 section 7,
/// milestone M23): one PostgreSQL schema (<c>travel</c>) owned by the
/// plugin, covering the SCRDM-shaped booking, touchpoint and leg
/// entities. Cross-plugin references (the traveling customer Party)
/// are logical Guids, never FKs across schemas; the schema-internal
/// FKs are the leg to its booking and to its from and to
/// touchpoints, all with Restrict delete behavior so no parent row
/// ever deletes out from under its children.
/// </summary>
public class TravelDbContext : DbContext
{
    public TravelDbContext(DbContextOptions<TravelDbContext> options)
        : base(options)
    {
    }

    public DbSet<TravelBooking> TravelBookings => Set<TravelBooking>();
    public DbSet<Touchpoint> Touchpoints => Set<Touchpoint>();
    public DbSet<BookingLeg> BookingLegs => Set<BookingLeg>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("travel");

        modelBuilder.Entity<TravelBooking>(entity =>
        {
            entity.ToTable("TravelBooking");
            entity.Property(booking => booking.BookingNumber).HasMaxLength(32);
            entity.HasIndex(booking => booking.BookingNumber).IsUnique();
            entity.HasIndex(booking => booking.CustomerPartyId);
        });

        modelBuilder.Entity<Touchpoint>(entity =>
        {
            entity.ToTable("Touchpoint");
            entity.Property(touchpoint => touchpoint.TouchpointNumber).HasMaxLength(32);
            entity.HasIndex(touchpoint => touchpoint.TouchpointNumber).IsUnique();
            entity.Property(touchpoint => touchpoint.Name).HasMaxLength(200);
            entity.Property(touchpoint => touchpoint.CountryCode).HasMaxLength(2);
        });

        modelBuilder.Entity<BookingLeg>(entity =>
        {
            entity.ToTable("BookingLeg");
            entity.HasIndex(leg => leg.BookingId);
            entity.HasIndex(leg => leg.FromTouchpointId);
            entity.HasIndex(leg => leg.ToTouchpointId);
            entity.HasOne<TravelBooking>()
                .WithMany()
                .HasForeignKey(leg => leg.BookingId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Touchpoint>()
                .WithMany()
                .HasForeignKey(leg => leg.FromTouchpointId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Touchpoint>()
                .WithMany()
                .HasForeignKey(leg => leg.ToTouchpointId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
