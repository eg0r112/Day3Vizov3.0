using FastFood.Core.Enums;
using FastFood.Core.Interfaces;
using FastFood.Core.Models;
using Testing_Workshop.Models;

public class OrderService : IOrderService
{
    private readonly IRestaurantRepository _restaurantRepo;
    private readonly IMenuItemRepository _menuRepo;
    private readonly IOrderRepository _orderRepo;
    private readonly ICustomerRepository _customerRepo;

    private readonly decimal _goldDiscount = 0.10m;      // 10%
    private readonly decimal _platinumDiscount = 0.15m;  // 15%
    private readonly int _maxItemsPerOrder = 20;
    private readonly decimal _freeDeliveryThreshold = 1500m;

    public OrderService(
        IRestaurantRepository restaurantRepo,
        IMenuItemRepository menuRepo,
        IOrderRepository orderRepo,
        ICustomerRepository customerRepo)
    {
        _restaurantRepo = restaurantRepo;
        _menuRepo = menuRepo;
        _orderRepo = orderRepo;
        _customerRepo = customerRepo;
    }

    public async Task<OrderResult> CreateOrderAsync(int customerId, int restaurantId, List<OrderItemDto> items, string address)
    {
        // Проверка ресторана
        var restaurant = await _restaurantRepo.GetByIdAsync(restaurantId);
        if (restaurant == null)
            return OrderResult.Error("Ресторан не найден");

        if (!restaurant.IsOpen)
            return OrderResult.Error("Ресторан закрыт");

        // Проверка минимальной суммы заказа
        var itemsTotal = items.Sum(i => i.Quantity * i.Price);
        if (itemsTotal < restaurant.MinOrderAmount)
            return OrderResult.Error($"Минимальная сумма заказа: {restaurant.MinOrderAmount} руб.");

        // Проверка количества позиций
        if (items.Count > _maxItemsPerOrder)
            return OrderResult.Error($"Максимум {_maxItemsPerOrder} позиций в заказе");

        // Проверка клиента
        var customer = await _customerRepo.GetByIdAsync(customerId);
        if (customer == null)
            return OrderResult.Error("Клиент не найден");

        // Расчёт скидки по статусу клиента
        decimal discount = customer.Tier switch
        {
            CustomerTier.Gold => itemsTotal * _goldDiscount,
            CustomerTier.Platinum => itemsTotal * _platinumDiscount,
            _ => 0
        };

        // Расчёт доставки
        decimal deliveryFee = restaurant.DeliveryFee;
        if (itemsTotal - discount >= _freeDeliveryThreshold)
            deliveryFee = 0;

        // Создание заказа
        var order = new Order
        {
            CustomerId = customerId,
            RestaurantId = restaurantId,
            Items = items.Select(i => new OrderItem
            {
                MenuItemId = i.MenuItemId,
                Name = i.Name,
                Quantity = i.Quantity,
                Price = i.Price
            }).ToList(),
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            TotalAmount = itemsTotal - discount + deliveryFee,
            DeliveryFee = deliveryFee,
            Discount = discount,
            Address = address
        };

        await _orderRepo.AddAsync(order);

        // Увеличение счётчика заказов клиента
        customer.TotalOrders++;
        await _customerRepo.UpdateAsync(customer);

        return OrderResult.Success(order);
    }

    public async Task<StatusResult> AcceptOrderAsync(int orderId)
    {
        var order = await _orderRepo.GetByIdAsync(orderId);
        if (order == null)
            return StatusResult.Error("Заказ не найден");

        if (order.Status != OrderStatus.Pending)
            return StatusResult.Error("Заказ уже обработан");

        order.Status = OrderStatus.Accepted;
        order.AcceptedAt = DateTime.UtcNow;
        await _orderRepo.UpdateAsync(order);

        return StatusResult.Success(order.Status);
    }

    public async Task<StatusResult> CancelOrderAsync(int orderId, int userId)
    {
        var order = await _orderRepo.GetByIdAsync(orderId);
        if (order == null)
            return StatusResult.Error("Заказ не найден");

        if (order.CustomerId != userId)
            return StatusResult.Error("Нельзя отменить чужой заказ");

        if (order.Status == OrderStatus.Delivered)
            return StatusResult.Error("Нельзя отменить доставленный заказ");

        if (order.Status == OrderStatus.OnTheWay || order.Status == OrderStatus.Preparing)
            return StatusResult.Error("Заказ уже готовится или в пути");

        order.Status = OrderStatus.Cancelled;
        await _orderRepo.UpdateAsync(order);

        return StatusResult.Success(order.Status);
    }

    public async Task<StatusResult> CompleteOrderAsync(int orderId)
    {
        var order = await _orderRepo.GetByIdAsync(orderId);
        if (order == null)
            return StatusResult.Error("Заказ не найден");

        if (order.Status != OrderStatus.OnTheWay)
            return StatusResult.Error("Заказ не в пути");

        order.Status = OrderStatus.Delivered;
        order.DeliveredAt = DateTime.UtcNow;
        await _orderRepo.UpdateAsync(order);

        return StatusResult.Success(order.Status);
    }
}

// Результаты операций
public class OrderResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public Order? Order { get; set; }

    public static OrderResult Success(Order order) => new() { IsSuccess = true, Order = order };
    public static OrderResult Error(string message) => new() { IsSuccess = false, ErrorMessage = message };
}

public class StatusResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public OrderStatus? Status { get; set; }

    public static StatusResult Success(OrderStatus status) => new() { IsSuccess = true, Status = status };
    public static StatusResult Error(string message) => new() { IsSuccess = false, ErrorMessage = message };
}
