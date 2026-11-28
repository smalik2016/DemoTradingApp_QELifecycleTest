using Trading.Api.Domain;

namespace Trading.Tests;

public sealed class OrderRulesTests
{
    private static readonly Instrument Demo = new() { Symbol = "DEMO", QuantityDecimals = 4, PriceDecimals = 2 };
    private static readonly TradingLimit Limit = new() { AccountId = "demo", MaxOrderQuantity = 1000, MaxOrderNotional = 100_000 };

    [Theory]
    [InlineData(0, 100)]
    [InlineData(-1, 100)]
    [InlineData(1.00001, 100)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    [InlineData(1, 100.001)]
    public void NewOrderRejectsNonpositiveOrOverPrecisionValues(decimal quantity, decimal price)
    {
        Assert.NotNull(OrderRules.ValidateQuantityAndPrice(quantity, price, Demo.QuantityDecimals, Demo.PriceDecimals));
    }

    [Fact]
    public void NewOrderAcceptsPositiveValuesAtInstrumentPrecision()
    {
        Assert.Null(OrderRules.ValidateQuantityAndPrice(2.125m, 100.25m, Demo.QuantityDecimals, Demo.PriceDecimals));
    }

    [Theory]
    [InlineData(4, 50, 100, 50)]
    [InlineData(5, 50, 100, 50)]
    [InlineData(2, 50.001, 100, 50)]
    [InlineData(2, 50, 100, 25)]
    public void AmendmentRejectsBelowFilledPrecisionAndLimit(decimal quantity, decimal price, decimal filled, decimal maxQuantity)
    {
        var order = new TradingOrder { Quantity = 10, FilledQuantity = filled, LimitPrice = 50 };
        var limit = new TradingLimit { MaxOrderQuantity = maxQuantity, MaxOrderNotional = 100_000 };
        Assert.NotNull(OrderRules.ValidateAmendment(order, quantity, price, Demo, limit));
    }

    [Fact]
    public void AmendmentAcceptsAValidRemainingOrder()
    {
        var order = new TradingOrder { Quantity = 10, FilledQuantity = 2, LimitPrice = 50 };
        Assert.Null(OrderRules.ValidateAmendment(order, 12, 49.50m, Demo, Limit));
    }

    [Theory]
    [InlineData(OrderSide.Buy, 101, 100)]
    [InlineData(OrderSide.Sell, 49, 50)]
    [InlineData(OrderSide.Buy, 0, 100)]
    [InlineData(OrderSide.Buy, 11, 100)]
    [InlineData(OrderSide.Buy, 0.00001, 100)]
    public void FillRejectsInvalidQuantityOrWorseThanLimit(OrderSide side, decimal quantity, decimal price)
    {
        Assert.NotNull(OrderRules.ValidateFill(side, quantity, 10, price, 100, Demo));
    }

    [Theory]
    [InlineData(OrderSide.Buy, 2, 99.50)]
    [InlineData(OrderSide.Sell, 2, 100.50)]
    public void FillAcceptsPricesThatRespectTheLimit(OrderSide side, decimal quantity, decimal price)
    {
        Assert.Null(OrderRules.ValidateFill(side, quantity, 10, price, 100, Demo));
    }
}
