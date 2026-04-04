using FastFood.Core.Enums;

namespace FastFood.Tests;

public class PricingServiceTests
{
    [Fact]
    public void CalculateDeliveryFee_SmallOrder_AddsFee()
    {
        var service = new PricingService();
        var orderTime = new DateTime(2026, 4, 3, 10, 0, 0);

        var fee = service.CalculateDeliveryFee(baseFee: 100m, orderTotal: 400m, orderTime);

        Assert.Equal(200m, fee);
    }

    [Fact]
    public void CalculateDeliveryFee_PeakHour_AppliesMultiplier()
    {
        var service = new PricingService();
        var orderTime = new DateTime(2026, 4, 3, 13, 0, 0);

        var fee = service.CalculateDeliveryFee(baseFee: 100m, orderTotal: 1000m, orderTime);

        Assert.Equal(150m, fee);
    }

    [Fact]
    public void CalculateTip_InvalidPercentage_ThrowsException()
    {
        var service = new PricingService();

        Assert.Throws<ArgumentException>(() => service.CalculateTip(1000m, -1m));
        Assert.Throws<ArgumentException>(() => service.CalculateTip(1000m, 31m));
    }

    [Fact]
    public void GetDiscountByTier_Platinum_Returns15Percent()
    {
        var service = new PricingService();

        var discount = service.GetDiscountByTier(CustomerTier.Platinum, 1000m);

        Assert.Equal(150m, discount);
    }
}