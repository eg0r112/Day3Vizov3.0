using FastFood.Core.Enums;

public interface IPricingService
{
    decimal CalculateDeliveryFee(decimal baseFee, decimal orderTotal, DateTime orderTime);
    decimal CalculateTip(decimal orderTotal, decimal tipPercentage);
    decimal GetDiscountByTier(CustomerTier tier, decimal orderTotal);
}