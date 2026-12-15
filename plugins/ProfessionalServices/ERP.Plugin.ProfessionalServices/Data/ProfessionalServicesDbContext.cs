using ERP.Plugin.ProfessionalServices.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.ProfessionalServices.Data;

/// <summary>
/// Persistence context of the Professional Services plugin (TDS v3.0
/// section 7, milestone M19): one PostgreSQL schema
/// (<c>professionalservices</c>) owned by the plugin, covering the
/// expense, billing-rate and engagement-invoice entities of the
/// professional-services time/expense/billing model. Cross-plugin
/// references (Projects work efforts and time entries, Party parties)
/// are logical Guids, never FKs across schemas; the only schema-internal
/// FK is the invoice line to its engagement invoice, with Restrict
/// delete behavior so an invoice never deletes out from under its lines.
/// </summary>
public class ProfessionalServicesDbContext : DbContext
{
    public ProfessionalServicesDbContext(DbContextOptions<ProfessionalServicesDbContext> options)
        : base(options)
    {
    }

    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<BillingRate> BillingRates => Set<BillingRate>();
    public DbSet<EngagementInvoice> EngagementInvoices => Set<EngagementInvoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("professionalservices");

        modelBuilder.Entity<Expense>(entity =>
        {
            entity.ToTable("Expense");
            entity.Property(expense => expense.ExpenseNumber).HasMaxLength(32);
            entity.HasIndex(expense => expense.ExpenseNumber).IsUnique();
            entity.Property(expense => expense.Category).HasMaxLength(64);
            entity.Property(expense => expense.Currency).HasMaxLength(3);
            entity.Property(expense => expense.Description).HasMaxLength(2000);
        });

        modelBuilder.Entity<BillingRate>(entity =>
        {
            entity.ToTable("BillingRate");
            entity.Property(rate => rate.Currency).HasMaxLength(3);
            entity.HasIndex(rate => rate.PartyId);
        });

        modelBuilder.Entity<EngagementInvoice>(entity =>
        {
            entity.ToTable("EngagementInvoice");
            entity.Property(invoice => invoice.InvoiceNumber).HasMaxLength(32);
            entity.HasIndex(invoice => invoice.InvoiceNumber).IsUnique();
        });

        modelBuilder.Entity<InvoiceLine>(entity =>
        {
            entity.ToTable("InvoiceLine");
            entity.Property(line => line.Description).HasMaxLength(2000);
            entity.HasIndex(line => line.EngagementInvoiceId);
            entity.HasOne<EngagementInvoice>()
                .WithMany()
                .HasForeignKey(line => line.EngagementInvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
