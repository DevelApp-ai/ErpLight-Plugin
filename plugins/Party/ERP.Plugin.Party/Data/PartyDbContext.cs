using ERP.Plugin.Party.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Party.Data;

// NOTE: the base entity is referenced as Entities.Party below - the simple
// name "Party" would resolve to the enclosing ERP.Plugin.Party namespace.

/// <summary>
/// Persistence context of the Party plugin (TDS v2.0 §4.3, milestone M7):
/// one PostgreSQL schema (<c>party</c>) owned by the plugin, table-per-hierarchy
/// for the Party base type, and Restrict delete behavior on the party foreign
/// keys so cascades never fan out through the shared Party principal.
/// </summary>
public class PartyDbContext : DbContext
{
    public PartyDbContext(DbContextOptions<PartyDbContext> options)
        : base(options)
    {
    }

    public DbSet<Person> Persons => Set<Person>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<PartyRole> PartyRoles => Set<PartyRole>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<PostalAddress> PostalAddresses => Set<PostalAddress>();
    public DbSet<ContactMechanism> ContactMechanisms => Set<ContactMechanism>();
    public DbSet<CommunicationEvent> CommunicationEvents => Set<CommunicationEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("party");

        modelBuilder.Entity<Entities.Party>(entity =>
        {
            entity.ToTable("Party");
            entity.Property(party => party.PartyNumber).HasMaxLength(32);
            entity.HasIndex(party => party.PartyNumber).IsUnique();
            entity.Property(party => party.Notes).HasMaxLength(2000);
        });

        modelBuilder.Entity<Person>(entity =>
        {
            entity.Property(person => person.FirstName).HasMaxLength(100);
            entity.Property(person => person.LastName).HasMaxLength(100);
        });

        modelBuilder.Entity<Organization>(entity =>
        {
            entity.Property(organization => organization.LegalName).HasMaxLength(200);
            entity.Property(organization => organization.RegistrationNumber).HasMaxLength(50);
        });

        modelBuilder.Entity<PartyRole>(entity =>
        {
            entity.HasOne<Entities.Party>()
                .WithMany()
                .HasForeignKey(role => role.PartyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.Property(customer => customer.CustomerNumber).HasMaxLength(32);
            entity.HasIndex(customer => customer.CustomerNumber).IsUnique();
            entity.HasOne<Entities.Party>()
                .WithMany()
                .HasForeignKey(customer => customer.PartyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PostalAddress>(entity =>
        {
            entity.Property(address => address.Address1).HasMaxLength(200);
            entity.Property(address => address.Address2).HasMaxLength(200);
            entity.Property(address => address.PostalCode).HasMaxLength(16);
            entity.Property(address => address.City).HasMaxLength(100);
            entity.Property(address => address.CountryCode).HasMaxLength(2);
            entity.HasOne<Entities.Party>()
                .WithMany()
                .HasForeignKey(address => address.PartyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ContactMechanism>(entity =>
        {
            entity.Property(mechanism => mechanism.Value).HasMaxLength(320);
            entity.HasOne<Entities.Party>()
                .WithMany()
                .HasForeignKey(mechanism => mechanism.PartyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CommunicationEvent>(entity =>
        {
            entity.Property(communication => communication.Subject).HasMaxLength(200);
            entity.Property(communication => communication.Body).HasMaxLength(4000);
            entity.HasOne<Entities.Party>()
                .WithMany()
                .HasForeignKey(communication => communication.PartyId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
