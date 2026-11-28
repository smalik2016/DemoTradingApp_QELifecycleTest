using Microsoft.EntityFrameworkCore;
using Trading.Api.Domain;

namespace Trading.Api.Data;

public sealed class TradingDbContext(DbContextOptions<TradingDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Instrument> Instruments => Set<Instrument>();
    public DbSet<TradingLimit> TradingLimits => Set<TradingLimit>();
    public DbSet<TradingOrder> Orders => Set<TradingOrder>();
    public DbSet<TradeFill> Fills => Set<TradeFill>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var model = modelBuilder;
        model.Entity<Account>().HasKey(x => x.Id);
        model.Entity<Instrument>().HasKey(x => x.Symbol);
        model.Entity<TradingLimit>().HasKey(x => x.AccountId);
        model.Entity<TradingLimit>().Property(x => x.MaxOrderQuantity).HasPrecision(18, 6);
        model.Entity<TradingLimit>().Property(x => x.MaxOrderNotional).HasPrecision(18, 6);
        model.Entity<TradingOrder>().HasKey(x => x.Id);
        model.Entity<TradingOrder>().Property(x => x.Side).HasConversion<string>().HasMaxLength(8);
        model.Entity<TradingOrder>().Property(x => x.Status).HasConversion<string>().HasMaxLength(24);
        model.Entity<TradingOrder>().Property(x => x.Quantity).HasPrecision(18, 6);
        model.Entity<TradingOrder>().Property(x => x.FilledQuantity).HasPrecision(18, 6);
        model.Entity<TradingOrder>().Property(x => x.LimitPrice).HasPrecision(18, 6);
        model.Entity<TradingOrder>().HasIndex(x => new { x.AccountId, x.CreatedAt });
        model.Entity<TradeFill>().HasKey(x => x.Id);
        model.Entity<TradeFill>().Property(x => x.Side).HasConversion<string>().HasMaxLength(8);
        model.Entity<TradeFill>().Property(x => x.Quantity).HasPrecision(18, 6);
        model.Entity<TradeFill>().Property(x => x.Price).HasPrecision(18, 6);
        model.Entity<TradeFill>().HasIndex(x => x.IdempotencyKey).IsUnique();
        model.Entity<Position>().HasKey(x => new { x.AccountId, x.Symbol });
        model.Entity<Position>().Property(x => x.NetQuantity).HasPrecision(18, 6);
        model.Entity<AuditEvent>().HasKey(x => x.Id);
        model.Entity<AuditEvent>().Property(x => x.DetailsJson).HasColumnType("nvarchar(max)");
        model.Entity<AuditEvent>().HasIndex(x => new { x.AccountId, x.OccurredAt });

        model.Entity<Account>().HasData(new Account { Id = "demo", DisplayName = "Demo Trading Account" });
        model.Entity<Instrument>().HasData(
            new Instrument { Symbol = "DEMO", Enabled = true, QuantityDecimals = 4, PriceDecimals = 2 },
            new Instrument { Symbol = "SAMPLE", Enabled = true, QuantityDecimals = 2, PriceDecimals = 2 });
        model.Entity<TradingLimit>().HasData(new TradingLimit
        {
            AccountId = "demo", MaxOrderQuantity = 1000m, MaxOrderNotional = 100000m
        });
    }
}
