using FastFood.Core.Enums;

public class PricingService : IPricingService
{
    private readonly decimal _smallOrderFee = 100m;
    private readonly decimal _smallOrderThreshold = 500m;
    private readonly decimal _peakHourMultiplier = 1.5m;
    private readonly TimeSpan _peakStart = TimeSpan.FromHours(12);
    private readonly TimeSpan _peakEnd = TimeSpan.FromHours(14);

    public decimal CalculateDeliveryFee(decimal baseFee, decimal orderTotal, DateTime orderTime)
    {
        var fee = baseFee;

        // Доплата за маленький заказ
        if (orderTotal < _smallOrderThreshold)
            fee += _smallOrderFee;

        // Увеличение в час пик
        var timeOfDay = orderTime.TimeOfDay;
        if (timeOfDay >= _peakStart && timeOfDay <= _peakEnd)
            fee *= _peakHourMultiplier;

        return Math.Round(fee, 2);
    }

    public decimal CalculateTip(decimal orderTotal, decimal tipPercentage)
    {
        if (tipPercentage < 0 || tipPercentage > 30)
            throw new ArgumentException("Чаевые от 0% до 30%");

        return Math.Round(orderTotal * (tipPercentage / 100), 2);
    }

    public decimal GetDiscountByTier(CustomerTier tier, decimal orderTotal)
    {
        return tier switch
        {
            CustomerTier.Silver => Math.Round(orderTotal * 0.05m, 2),
            CustomerTier.Gold => Math.Round(orderTotal * 0.10m, 2),
            CustomerTier.Platinum => Math.Round(orderTotal * 0.15m, 2),
            _ => 0
        };
    }
}
