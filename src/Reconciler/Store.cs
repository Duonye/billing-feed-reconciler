using Microsoft.EntityFrameworkCore;

namespace Billing;
public class Batch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Hash { get; set; } = "";
    public string Csv { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
public class Attempt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BatchId { get; set; }
    public string CorrelationId { get; set; } = "";
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? FinishedAt { get; set; }
    public string Status { get; set; } = "Started";
    public string? FailureCode { get; set; }
    public string? DetailsJson { get; set; }
}
public class StoredPayment
{
    public string PaymentId { get; set; } = "";
    public string InvoiceId { get; set; } = "";
    public string Currency { get; set; } = "";
    public decimal Amount { get; set; }
}
public class StoredFinding
{
    public long Id { get; set; }
    public Guid AttemptId { get; set; }
    public string InvoiceId { get; set; } = "";
    public string Classification { get; set; } = "";
    public string Detail { get; set; } = "";
}
public class Store(DbContextOptions<Store> options) : DbContext(options)
{
    public DbSet<Batch> Batches => Set<Batch>();
    public DbSet<Attempt> Attempts => Set<Attempt>();
    public DbSet<StoredPayment> Payments => Set<StoredPayment>();
    public DbSet<StoredFinding> Findings => Set<StoredFinding>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Batch>().HasIndex(x => x.Hash).IsUnique();
        b.Entity<Batch>().Property(x => x.Hash).HasMaxLength(64);
        b.Entity<Attempt>().HasOne<Batch>().WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Attempt>().Property(x => x.CorrelationId).HasMaxLength(64);
        b.Entity<Attempt>().Property(x => x.Status).HasMaxLength(20);
        b.Entity<StoredFinding>().HasOne<Attempt>().WithMany().HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<StoredPayment>().HasKey(x => x.PaymentId);
        b.Entity<StoredPayment>().Property(x => x.PaymentId).HasMaxLength(64).UseCollation("Latin1_General_100_BIN2");
        b.Entity<StoredPayment>().Property(x => x.InvoiceId).HasMaxLength(64).UseCollation("Latin1_General_100_BIN2");
        b.Entity<StoredPayment>().Property(x => x.Currency).HasMaxLength(3);
        b.Entity<StoredPayment>().Property(x => x.Amount).HasPrecision(14,2);
        b.Entity<StoredPayment>().ToTable(t => t.HasCheckConstraint("CK_Payments_AmountCurrency", "[Amount] > 0 AND [Currency] COLLATE Latin1_General_100_BIN2 IN ('CAD','USD')"));
    }
    public async Task Lock(CancellationToken ct) => await Database.ExecuteSqlRawAsync("DECLARE @r int; EXEC @r = sp_getapplock @Resource='billing-ledger-v1', @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=30000; IF @r < 0 THROW 51000, 'Ledger lock unavailable', 1;", ct);
}
