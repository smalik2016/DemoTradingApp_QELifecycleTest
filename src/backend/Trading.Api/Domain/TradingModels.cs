namespace Trading.Api.Domain;

public enum OrderSide { Buy, Sell }
public enum OrderStatus { Open, PartiallyFilled, Filled, Cancelled }

public sealed class Account
{
    public string Id { get; set; } = "demo";
    public string DisplayName { get; set; } = "Demo Trading Account";
}

public sealed class Instrument
{
    public string Symbol { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public int QuantityDecimals { get; set; } = 4;
    public int PriceDecimals { get; set; } = 2;
}

public sealed class TradingLimit
{
    public string AccountId { get; set; } = "demo";
    public decimal MaxOrderQuantity { get; set; }
    public decimal MaxOrderNotional { get; set; }
}

public sealed class TradingOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string AccountId { get; set; } = "demo";
    public string Symbol { get; set; } = "";
    public OrderSide Side { get; set; }
    public decimal Quantity { get; set; }
    public decimal FilledQuantity { get; set; }
    public decimal LimitPrice { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Open;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public decimal RemainingQuantity => Quantity - FilledQuantity;
}

public sealed class TradeFill
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public string AccountId { get; set; } = "demo";
    public string Symbol { get; set; } = "";
    public OrderSide Side { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public string IdempotencyKey { get; set; } = "";
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Position
{
    public string AccountId { get; set; } = "demo";
    public string Symbol { get; set; } = "";
    public decimal NetQuantity { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class AuditEvent
{
    public long Id { get; set; }
    public string AccountId { get; set; } = "demo";
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    public string Actor { get; set; } = "demo-user";
    public string Action { get; set; } = "";
    public string Outcome { get; set; } = "Accepted";
    public string EntityType { get; set; } = "";
    public string EntityId { get; set; } = "";
    public string CorrelationId { get; set; } = "";
    public string DetailsJson { get; set; } = "{}";
}
