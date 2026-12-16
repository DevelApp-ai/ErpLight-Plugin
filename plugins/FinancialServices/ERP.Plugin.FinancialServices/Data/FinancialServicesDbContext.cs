using ERP.Plugin.FinancialServices.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.FinancialServices.Data;

/// <summary>
/// Persistence context of the Financial Services plugin (TDS v3.0
/// section 7, milestone M20): one PostgreSQL schema
/// (<c>financialservices</c>) owned by the plugin, covering the
/// payment instruction, credit transfer and payment return entities
/// of the payment model. Cross-plugin references (Party parties) are
/// logical Guids, never FKs across schemas; the schema-internal FKs
/// are the credit transfer to its instruction and the payment return
/// to its transfer, both with Restrict delete behavior so no parent
/// row ever deletes out from under its children.
/// </summary>
public class FinancialServicesDbContext : DbContext
{
    public FinancialServicesDbContext(DbContextOptions<FinancialServicesDbContext> options)
        : base(options)
    {
    }

    public DbSet<PaymentInstruction> PaymentInstructions => Set<PaymentInstruction>();
    public DbSet<CreditTransfer> CreditTransfers => Set<CreditTransfer>();
    public DbSet<PaymentReturn> PaymentReturns => Set<PaymentReturn>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("financialservices");

        modelBuilder.Entity<PaymentInstruction>(entity =>
        {
            entity.ToTable("PaymentInstruction");
            entity.Property(instruction => instruction.InstructionNumber).HasMaxLength(32);
            entity.HasIndex(instruction => instruction.InstructionNumber).IsUnique();
        });

        modelBuilder.Entity<CreditTransfer>(entity =>
        {
            entity.ToTable("CreditTransfer");
            entity.Property(transfer => transfer.EndToEndId).HasMaxLength(35);
            // The end-to-end id identifies one transfer inside its
            // instruction, so the pair is unique.
            entity.HasIndex(transfer => new { transfer.PaymentInstructionId, transfer.EndToEndId }).IsUnique();
            entity.Property(transfer => transfer.Currency).HasMaxLength(3);
            entity.Property(transfer => transfer.RemittanceInformation).HasMaxLength(2000);
            entity.HasOne<PaymentInstruction>()
                .WithMany()
                .HasForeignKey(transfer => transfer.PaymentInstructionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentReturn>(entity =>
        {
            entity.ToTable("PaymentReturn");
            entity.Property(paymentReturn => paymentReturn.ReasonCode).HasMaxLength(50);
            entity.HasIndex(paymentReturn => paymentReturn.CreditTransferId);
            entity.HasOne<CreditTransfer>()
                .WithMany()
                .HasForeignKey(paymentReturn => paymentReturn.CreditTransferId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
