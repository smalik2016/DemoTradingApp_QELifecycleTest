namespace Trading.Api.Domain;

public static class OrderRules
{
    public static string? ValidateQuantityAndPrice(decimal quantity, decimal price, int quantityDecimals, int priceDecimals)
    {
        if (quantity <= 0 || decimal.Round(quantity, quantityDecimals) != quantity)
            return "Quantity must be positive and use the instrument precision.";
        if (price <= 0 || decimal.Round(price, priceDecimals) != price)
            return "Price must be positive and use the instrument precision.";
        return null;
    }

    public static string? ValidateAmendment(TradingOrder order, decimal quantity, decimal price, Instrument instrument, TradingLimit limit)
    {
        if (quantity <= order.FilledQuantity || price <= 0)
            return "Total quantity must exceed filled quantity and price must be positive.";
        if (decimal.Round(quantity, instrument.QuantityDecimals) != quantity || decimal.Round(price, instrument.PriceDecimals) != price)
            return "Quantity or price exceeds instrument precision.";
        if (quantity > limit.MaxOrderQuantity || quantity * price > limit.MaxOrderNotional)
            return "Trading limit exceeded.";
        return null;
    }

    public static string? ValidateFill(OrderSide side, decimal quantity, decimal remainingQuantity, decimal price, decimal limitPrice, Instrument instrument)
    {
        if (quantity <= 0 || quantity > remainingQuantity || price <= 0)
            return "Fill quantity must be positive and no greater than remaining quantity; price must be positive.";
        if (decimal.Round(quantity, instrument.QuantityDecimals) != quantity || decimal.Round(price, instrument.PriceDecimals) != price)
            return "Fill quantity or price exceeds instrument precision.";
        if ((side == OrderSide.Buy && price > limitPrice) || (side == OrderSide.Sell && price < limitPrice))
            return "Fill price violates the limit order price.";
        return null;
    }
}
