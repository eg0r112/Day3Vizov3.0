
// Интерфейсы сервисов
public interface IOrderService
{
    Task<OrderResult> CreateOrderAsync(int customerId, int restaurantId, List<OrderItemDto> items, string address);
    Task<StatusResult> AcceptOrderAsync(int orderId);
    Task<StatusResult> CancelOrderAsync(int orderId, int userId);
    Task<StatusResult> CompleteOrderAsync(int orderId);
}
