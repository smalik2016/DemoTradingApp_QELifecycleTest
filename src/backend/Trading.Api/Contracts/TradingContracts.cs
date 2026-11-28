using Trading.Api.Domain;

namespace Trading.Api.Contracts;

public sealed record CreateOrderRequest(string? Symbol, OrderSide? Side, decimal Quantity, decimal LimitPrice);
public sealed record AmendOrderRequest(decimal Quantity, decimal LimitPrice);
public sealed record SimulateFillRequest(decimal Quantity, decimal? Price, string IdempotencyKey);
public sealed record ApiError(string Code, string Message);
