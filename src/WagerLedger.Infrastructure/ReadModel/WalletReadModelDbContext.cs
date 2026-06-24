using Microsoft.EntityFrameworkCore;

namespace WagerLedger.Infrastructure;

/// <summary>One row per player holding the current projected balance.</summary>
public sealed class WalletBalanceRow
{
    public Guid PlayerId { get; set; }

    public decimal Balance { get; set; }
}

/// <summary>One statement line per money-moving event, in projection order.</summary>
public sealed class StatementEntryRow
{
    public long Sequence { get; set; }

    public Guid PlayerId { get; set; }

    public string Kind { get; set; } = string.Empty;

    public decimal Amount { get; set; }
}

/// <summary>EF Core context for the wallet read model (Microsoft SQL Server in production).</summary>
public sealed class WalletReadModelDbContext : DbContext
{
    public WalletReadModelDbContext(DbContextOptions<WalletReadModelDbContext> options)
        : base(options)
    {
    }

    public DbSet<WalletBalanceRow> WalletBalances => Set<WalletBalanceRow>();

    public DbSet<StatementEntryRow> StatementEntries => Set<StatementEntryRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WalletBalanceRow>(entity =>
        {
            entity.HasKey(row => row.PlayerId);
            entity.Property(row => row.Balance).HasPrecision(18, 2);
        });

        modelBuilder.Entity<StatementEntryRow>(entity =>
        {
            entity.HasKey(row => row.Sequence);
            entity.Property(row => row.Sequence).ValueGeneratedOnAdd();
            entity.Property(row => row.Amount).HasPrecision(18, 2);
            entity.Property(row => row.Kind).HasMaxLength(32);
            entity.HasIndex(row => row.PlayerId);
        });
    }
}
