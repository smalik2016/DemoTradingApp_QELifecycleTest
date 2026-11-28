using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Trading.Api.Contracts;
using Trading.Api.Data;
using Trading.Api.Domain;

namespace Trading.Api.Services;

public sealed record ServiceResult<T>(T? Value, string? Code = null, string? Error = null, int StatusCode = 200)
{
    public bool Succeeded => Error is null;
    public static ServiceResult<T> Ok(T value) => new(value);
    public static ServiceResult<T> Fail(string code, string error, int status = 400) => new(default, code, error, status);
}

public sealed class TradingService(TradingDbContext db, ILogger<TradingService> logger)
{
    private const string DemoAccount = "demo";

    public async Task<ServiceResult<TradingOrder>> CreateOrder(CreateOrderRequest request, string correlationId)
    {
        var symbol = request.Symbol?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(symbol))
            return await Reject<TradingOrder>("order.create", "order", "", "Instrument symbol is required.", correlationId);
        var instrument = await db.Instruments.SingleOrDefaultAsync(x => x.Symbol == symbol && x.Enabled);
        if (instrument is null) return await Reject<TradingOrder>("order.create", "instrument", symbol, "Instrument is unavailable.", correlationId);
        if (request.Side is null || !Enum.IsDefined(request.Side.Value)) return await Reject<TradingOrder>("order.create", "order", "", "Side must be Buy or Sell.", correlationId);
        var validationError = OrderRules.ValidateQuantityAndPrice(request.Quantity, request.LimitPrice, instrument.QuantityDecimals, instrument.PriceDecimals);
        if (validationError is not null) return await Reject<TradingOrder>("order.create", "order", "", validationError, correlationId);

        var limit = await db.TradingLimits.SingleAsync(x => x.AccountId == DemoAccount);
        var notional = request.Quantity * request.LimitPrice;
        if (request.Quantity > limit.MaxOrderQuantity || notional > limit.MaxOrderNotional)
            return await Reject<TradingOrder>("order.create", "order", "", $"Trading limit exceeded (quantity {request.Quantity}, notional {notional}).", correlationId);

        var order = new TradingOrder { AccountId = DemoAccount, Symbol = symbol, Side = request.Side.Value, Quantity = request.Quantity, LimitPrice = request.LimitPrice };
        db.Orders.Add(order);
        AddAudit("order.created", "Accepted", "Order", order.Id.ToString(), correlationId,
            new { order.Symbol, order.Side, order.Quantity, order.LimitPrice });
        await db.SaveChangesAsync();
        logger.LogInformation("Order {OrderId} accepted for {Symbol} {Side} {Quantity} at {LimitPrice}", order.Id, order.Symbol, order.Side, order.Quantity, order.LimitPrice);
        return ServiceResult<TradingOrder>.Ok(order);
    }

    public async Task<ServiceResult<TradingOrder>> AmendOrder(Guid id, AmendOrderRequest request, string correlationId)
    {
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == id && x.AccountId == DemoAccount);
        if (order is null) return ServiceResult<TradingOrder>.Fail("not_found", "Order was not found.", 404);
        if (order.Status is not (OrderStatus.Open or OrderStatus.PartiallyFilled))
            return await Reject<TradingOrder>("order.amended", "Order", id.ToString(), "Only open or partially filled orders may be amended.", correlationId, 409);
        var instrument = await db.Instruments.SingleAsync(x => x.Symbol == order.Symbol);
        var limit = await db.TradingLimits.SingleAsync(x => x.AccountId == order.AccountId);
        var validationError = OrderRules.ValidateAmendment(order, request.Quantity, request.LimitPrice, instrument, limit);
        if (validationError is not null) return await Reject<TradingOrder>("order.amended", "Order", id.ToString(), validationError, correlationId);

        var before = new { order.Quantity, order.LimitPrice };
        order.Quantity = request.Quantity;
        order.LimitPrice = request.LimitPrice;
        order.UpdatedAt = DateTimeOffset.UtcNow;
        AddAudit("order.amended", "Accepted", "Order", id.ToString(), correlationId, new { before, after = new { order.Quantity, order.LimitPrice } });
        await db.SaveChangesAsync();
        logger.LogInformation("Order {OrderId} amended", id);
        return ServiceResult<TradingOrder>.Ok(order);
    }

    public async Task<ServiceResult<TradingOrder>> CancelOrder(Guid id, string correlationId)
    {
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == id && x.AccountId == DemoAccount);
        if (order is null) return ServiceResult<TradingOrder>.Fail("not_found", "Order was not found.", 404);
        if (order.Status is not (OrderStatus.Open or OrderStatus.PartiallyFilled))
            return await Reject<TradingOrder>("order.cancelled", "Order", id.ToString(), "Only open or partially filled orders may be cancelled.", correlationId, 409);
        order.Status = OrderStatus.Cancelled;
        order.UpdatedAt = DateTimeOffset.UtcNow;
        AddAudit("order.cancelled", "Accepted", "Order", id.ToString(), correlationId, new { order.FilledQuantity, order.RemainingQuantity });
        await db.SaveChangesAsync();
        logger.LogInformation("Order {OrderId} cancelled with {RemainingQuantity} remaining", id, order.RemainingQuantity);
        return ServiceResult<TradingOrder>.Ok(order);
    }

    public async Task<ServiceResult<TradeFill>> SimulateFill(Guid id, SimulateFillRequest request, string correlationId)
    {
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
            return ServiceResult<TradeFill>.Fail("idempotency_required", "An idempotency key is required.");
        var idempotencyKey = request.IdempotencyKey.Trim();
        var prior = await db.Fills.SingleOrDefaultAsync(x => x.IdempotencyKey == idempotencyKey);
        if (prior is not null)
            return prior.OrderId == id ? ServiceResult<TradeFill>.Ok(prior) : ServiceResult<TradeFill>.Fail("idempotency_conflict", "Idempotency key was used for another order.", 409);

        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == id && x.AccountId == DemoAccount);
        if (order is null) return ServiceResult<TradeFill>.Fail("not_found", "Order was not found.", 404);
        if (order.Status is not (OrderStatus.Open or OrderStatus.PartiallyFilled))
            return await Reject<TradeFill>("order.fill", "Order", id.ToString(), "Only open or partially filled orders may be filled.", correlationId, 409);
        var price = request.Price ?? order.LimitPrice;
        var instrument = await db.Instruments.SingleAsync(x => x.Symbol == order.Symbol);
        var validationError = OrderRules.ValidateFill(order.Side, request.Quantity, order.RemainingQuantity, price, order.LimitPrice, instrument);
        if (validationError is not null) return await Reject<TradeFill>("order.fill", "Order", id.ToString(), validationError, correlationId);

        await using var transaction = await db.Database.BeginTransactionAsync();
        var fill = new TradeFill
        {
            OrderId = id, AccountId = order.AccountId, Symbol = order.Symbol, Side = order.Side,
            Quantity = request.Quantity, Price = price, IdempotencyKey = idempotencyKey
        };
        order.FilledQuantity += fill.Quantity;
        order.Status = order.RemainingQuantity == 0 ? OrderStatus.Filled : OrderStatus.PartiallyFilled;
        order.UpdatedAt = DateTimeOffset.UtcNow;
        var position = await db.Positions.SingleOrDefaultAsync(x => x.AccountId == order.AccountId && x.Symbol == order.Symbol);
        if (position is null)
        {
            position = new Position { AccountId = order.AccountId, Symbol = order.Symbol };
            db.Positions.Add(position);
        }
        position.NetQuantity += order.Side == OrderSide.Buy ? fill.Quantity : -fill.Quantity;
        position.UpdatedAt = DateTimeOffset.UtcNow;
        db.Fills.Add(fill);
        AddAudit("order.fill", "Accepted", "Order", id.ToString(), correlationId, new { fill.Id, fill.Quantity, fill.Price, order.Status, position.NetQuantity });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        logger.LogInformation("Simulated fill {FillId} for order {OrderId}: {Quantity} at {Price}; status {Status}", fill.Id, id, fill.Quantity, fill.Price, order.Status);
        return ServiceResult<TradeFill>.Ok(fill);
    }

    private async Task<ServiceResult<T>> Reject<T>(string action, string entityType, string entityId, string reason, string correlationId, int status = 400)
    {
        AddAudit(action, "Rejected", entityType, entityId, correlationId, new { reason });
        await db.SaveChangesAsync();
        logger.LogWarning("Trading action {Action} rejected for {EntityType} {EntityId}: {Reason}", action, entityType, entityId, reason);
        return ServiceResult<T>.Fail("business_rule_violation", reason, status);
    }

    private void AddAudit(string action, string outcome, string entityType, string entityId, string correlationId, object details) =>
        db.AuditEvents.Add(new AuditEvent
        {
            AccountId = DemoAccount, Action = action, Outcome = outcome, EntityType = entityType,
            EntityId = entityId, CorrelationId = correlationId,
            DetailsJson = JsonSerializer.Serialize(details), OccurredAt = DateTimeOffset.UtcNow
        });
}
