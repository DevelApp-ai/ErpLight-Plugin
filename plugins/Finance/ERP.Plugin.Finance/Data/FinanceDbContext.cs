using ERP.Plugin.Finance.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Finance.Data;

/// <summary>
/// Persistence context of the Finance plugin (TDS v2.0 §4.3, milestone M8):
/// one PostgreSQL schema (<c>finance</c>) owned by the plugin, covering the
/// invoicing (DMR 7-x) and accounting (DMR 8-x) entities. Restrict delete
/// behavior on shared principals; Cascade only for dependent line items.
/// Cross-plugin references (party, products) are logical Guids, never FKs
/// across schemas.
/// </summary>
public class FinanceDbContext : DbContext
{
    public FinanceDbContext(DbContextOptions<FinanceDbContext> options)
        : base(options)
    {
    }

    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentApplication> PaymentApplications => Set<PaymentApplication>();
    public DbSet<BillingAccount> BillingAccounts => Set<BillingAccount>();
    public DbSet<GlAccount> GlAccounts => Set<GlAccount>();
    public DbSet<AccountingTransaction> AccountingTransactions => Set<AccountingTransaction>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<Depreciation> Depreciations => Set<Depreciation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("finance");

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.Property(invoice => invoice.InvoiceNumber).HasMaxLength(32);
            entity.HasIndex(invoice => invoice.InvoiceNumber).IsUnique();
            entity.Property(invoice => invoice.CurrencyCode).HasMaxLength(3);
            entity.Property(invoice => invoice.Description).HasMaxLength(2000);
            entity.HasOne<BillingAccount>()
                .WithMany()
                .HasForeignKey(invoice => invoice.BillingAccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Line items cascade with their invoice.
        modelBuilder.Entity<InvoiceItem>(entity =>
        {
            entity.HasOne<Invoice>()
                .WithMany()
                .HasForeignKey(item => item.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Property(item => item.Description).HasMaxLength(2000);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.Property(payment => payment.PaymentNumber).HasMaxLength(32);
            entity.HasIndex(payment => payment.PaymentNumber).IsUnique();
            entity.Property(payment => payment.CurrencyCode).HasMaxLength(3);
            entity.Property(payment => payment.Reference).HasMaxLength(100);
        });

        modelBuilder.Entity<PaymentApplication>(entity =>
        {
            // An application dies with its payment, but never takes the
            // settled invoice with it.
            entity.HasOne<Payment>()
                .WithMany()
                .HasForeignKey(application => application.PaymentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Invoice>()
                .WithMany()
                .HasForeignKey(application => application.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BillingAccount>(entity =>
        {
            entity.Property(account => account.AccountNumber).HasMaxLength(32);
            entity.HasIndex(account => account.AccountNumber).IsUnique();
            entity.Property(account => account.Description).HasMaxLength(2000);
        });

        modelBuilder.Entity<GlAccount>(entity =>
        {
            entity.Property(account => account.AccountCode).HasMaxLength(20);
            entity.HasIndex(account => account.AccountCode).IsUnique();
            entity.Property(account => account.AccountName).HasMaxLength(100);
            entity.HasOne<GlAccount>()
                .WithMany()
                .HasForeignKey(account => account.ParentAccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AccountingTransaction>(entity =>
        {
            entity.Property(transaction => transaction.TransactionNumber).HasMaxLength(32);
            entity.HasIndex(transaction => transaction.TransactionNumber).IsUnique();
            entity.Property(transaction => transaction.Description).HasMaxLength(2000);
        });

        modelBuilder.Entity<Budget>(entity =>
        {
            entity.Property(budget => budget.Name).HasMaxLength(100);
            entity.Property(budget => budget.Description).HasMaxLength(2000);
            entity.HasOne<GlAccount>()
                .WithMany()
                .HasForeignKey(budget => budget.GlAccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Depreciation>(entity =>
        {
            entity.Property(depreciation => depreciation.Description).HasMaxLength(2000);
            entity.HasOne<GlAccount>()
                .WithMany()
                .HasForeignKey(depreciation => depreciation.GlAccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
