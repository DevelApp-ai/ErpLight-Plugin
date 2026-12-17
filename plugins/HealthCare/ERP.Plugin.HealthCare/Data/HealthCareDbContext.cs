using ERP.Plugin.HealthCare.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.HealthCare.Data;

/// <summary>
/// Persistence context of the Health Care plugin (TDS v3.0 section 7,
/// milestone M21): one PostgreSQL schema (<c>healthcare</c>) owned by
/// the plugin, covering the FHIR-anchored patient, practitioner,
/// organization, observation and encounter entities. Cross-plugin
/// references (Party parties and persons) are logical Guids, never FKs
/// across schemas; the schema-internal FKs are the observation to its
/// patient, and the encounter to its patient and practitioner, all
/// with Restrict delete behavior so no parent row ever deletes out from
/// under its children.
/// </summary>
public class HealthCareDbContext : DbContext
{
    public HealthCareDbContext(DbContextOptions<HealthCareDbContext> options)
        : base(options)
    {
    }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Practitioner> Practitioners => Set<Practitioner>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Observation> Observations => Set<Observation>();
    public DbSet<Encounter> Encounters => Set<Encounter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("healthcare");

        modelBuilder.Entity<Patient>(entity =>
        {
            entity.ToTable("Patient");
            entity.Property(patient => patient.PatientNumber).HasMaxLength(32);
            entity.HasIndex(patient => patient.PatientNumber).IsUnique();
            entity.Property(patient => patient.FamilyName).HasMaxLength(200);
            entity.Property(patient => patient.GivenName).HasMaxLength(200);
            entity.Property(patient => patient.Gender).HasMaxLength(32);
        });

        modelBuilder.Entity<Practitioner>(entity =>
        {
            entity.ToTable("Practitioner");
            entity.Property(practitioner => practitioner.PractitionerNumber).HasMaxLength(32);
            entity.HasIndex(practitioner => practitioner.PractitionerNumber).IsUnique();
            entity.Property(practitioner => practitioner.FamilyName).HasMaxLength(200);
            entity.Property(practitioner => practitioner.GivenName).HasMaxLength(200);
        });

        modelBuilder.Entity<Organization>(entity =>
        {
            entity.ToTable("Organization");
            entity.Property(organization => organization.OrganizationNumber).HasMaxLength(32);
            entity.HasIndex(organization => organization.OrganizationNumber).IsUnique();
            entity.Property(organization => organization.LegalName).HasMaxLength(200);
            entity.Property(organization => organization.RegistrationNumber).HasMaxLength(64);
        });

        modelBuilder.Entity<Observation>(entity =>
        {
            entity.ToTable("Observation");
            entity.Property(observation => observation.Code).HasMaxLength(64);
            entity.Property(observation => observation.Unit).HasMaxLength(64);
            entity.HasIndex(observation => observation.PatientId);
            entity.HasOne<Patient>()
                .WithMany()
                .HasForeignKey(observation => observation.PatientId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Encounter>(entity =>
        {
            entity.ToTable("Encounter");
            entity.Property(encounter => encounter.EncounterNumber).HasMaxLength(32);
            entity.HasIndex(encounter => encounter.EncounterNumber).IsUnique();
            entity.HasIndex(encounter => encounter.PatientId);
            entity.HasIndex(encounter => encounter.PractitionerId);
            entity.HasOne<Patient>()
                .WithMany()
                .HasForeignKey(encounter => encounter.PatientId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Practitioner>()
                .WithMany()
                .HasForeignKey(encounter => encounter.PractitionerId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
