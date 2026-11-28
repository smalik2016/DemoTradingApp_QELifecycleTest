using Microsoft.Extensions.Logging;
using Trading.Api.Domain;

namespace Trading.Api.Diagnostics;

internal static partial class TradingLog
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Information, Message = "Order {OrderId} accepted for {Symbol} {Side} {Quantity} at {LimitPrice}")]
    internal static partial void OrderAccepted(ILogger logger, Guid orderId, string symbol, OrderSide side, decimal quantity, decimal limitPrice);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Information, Message = "Order {OrderId} amended")]
    internal static partial void OrderAmended(ILogger logger, Guid orderId);

    [LoggerMessage(EventId = 1003, Level = LogLevel.Information, Message = "Order {OrderId} cancelled with {RemainingQuantity} remaining")]
    internal static partial void OrderCancelled(ILogger logger, Guid orderId, decimal remainingQuantity);

    [LoggerMessage(EventId = 1004, Level = LogLevel.Information, Message = "Simulated fill {FillId} for order {OrderId}: {Quantity} at {Price}; status {Status}")]
    internal static partial void SimulatedFill(ILogger logger, Guid fillId, Guid orderId, decimal quantity, decimal price, OrderStatus status);

    [LoggerMessage(EventId = 1005, Level = LogLevel.Warning, Message = "Trading action {Action} rejected for {EntityType} {EntityId}: {Reason}")]
    internal static partial void ActionRejected(ILogger logger, string action, string entityType, string entityId, string reason);
}
