using FastFood.Core.Enums;
using FastFood.Core.Interfaces;
using FastFood.Core.Models;
using Moq;

namespace FastFood.Tests;

public class OrderServiceTests
{
    [Fact]
    public async Task CreateOrder_ValidData_ReturnsSuccess()
    {
        var service = CreateOrderServiceWithDefaults();
        var items = BuildItems(2, 400m); // 800

        var result = await service.CreateOrderAsync(1, 1, items, "Street 1");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Order);
        Assert.Equal(OrderStatus.Pending, result.Order!.Status);
    }

    [Fact]
    public async Task CreateOrder_RestaurantClosed_ReturnsError()
    {
        var restaurantRepo = new Mock<IRestaurantRepository>();
        var menuRepo = new Mock<IMenuItemRepository>();
        var orderRepo = new Mock<IOrderRepository>();
        var customerRepo = new Mock<ICustomerRepository>();

        restaurantRepo.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(new Restaurant { Id = 1, IsOpen = false, MinOrderAmount = 500, DeliveryFee = 100 });

        var service = new OrderService(restaurantRepo.Object, menuRepo.Object, orderRepo.Object, customerRepo.Object);

        var result = await service.CreateOrderAsync(1, 1, BuildItems(2, 400m), "Street 1");

        Assert.False(result.IsSuccess);
        Assert.Equal("Ресторан закрыт", result.ErrorMessage);
    }

    [Fact]
    public async Task CreateOrder_BelowMinAmount_ReturnsError()
    {
        var service = CreateOrderServiceWithDefaults();
        var items = BuildItems(1, 200m); // < 500

        var result = await service.CreateOrderAsync(1, 1, items, "Street 1");

        Assert.False(result.IsSuccess);
        Assert.Contains("Минимальная сумма заказа", result.ErrorMessage);
    }

    [Fact]
    public async Task CreateOrder_MaxItemsExceeded_ReturnsError()
    {
        var service = CreateOrderServiceWithDefaults();
        var items = Enumerable.Range(1, 21)
            .Select(i => new OrderItemDto { MenuItemId = i, Name = $"Item {i}", Quantity = 1, Price = 50m })
            .ToList();

        var result = await service.CreateOrderAsync(1, 1, items, "Street 1");

        Assert.False(result.IsSuccess);
        Assert.Equal("Максимум 20 позиций в заказе", result.ErrorMessage);
    }

    [Fact]
    public async Task CreateOrder_GoldCustomer_AppliesDiscount()
    {
        var service = CreateOrderServiceWithDefaults(customerTier: CustomerTier.Gold);
        var items = BuildItems(2, 500m); // 1000

        var result = await service.CreateOrderAsync(1, 1, items, "Street 1");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Order);
        Assert.Equal(100m, result.Order!.Discount); // 10%
    }

    [Fact]
    public async Task CreateOrder_AboveFreeDeliveryThreshold_NoDeliveryFee()
    {
        var service = CreateOrderServiceWithDefaults();
        var items = BuildItems(3, 500m); // 1500

        var result = await service.CreateOrderAsync(1, 1, items, "Street 1");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Order);
        Assert.Equal(0m, result.Order!.DeliveryFee);
    }

    [Fact]
    public async Task CancelOrder_AlreadyDelivered_ReturnsError()
    {
        var restaurantRepo = new Mock<IRestaurantRepository>();
        var menuRepo = new Mock<IMenuItemRepository>();
        var orderRepo = new Mock<IOrderRepository>();
        var customerRepo = new Mock<ICustomerRepository>();

        orderRepo.Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(new Order { Id = 10, CustomerId = 1, Status = OrderStatus.Delivered });

        var service = new OrderService(restaurantRepo.Object, menuRepo.Object, orderRepo.Object, customerRepo.Object);

        var result = await service.CancelOrderAsync(10, 1);

        Assert.False(result.IsSuccess);
        Assert.Equal("Нельзя отменить доставленный заказ", result.ErrorMessage);
    }

    [Fact]
    public async Task CancelOrder_OnTheWay_ReturnsError()
    {
        var restaurantRepo = new Mock<IRestaurantRepository>();
        var menuRepo = new Mock<IMenuItemRepository>();
        var orderRepo = new Mock<IOrderRepository>();
        var customerRepo = new Mock<ICustomerRepository>();

        orderRepo.Setup(r => r.GetByIdAsync(11))
            .ReturnsAsync(new Order { Id = 11, CustomerId = 1, Status = OrderStatus.OnTheWay });

        var service = new OrderService(restaurantRepo.Object, menuRepo.Object, orderRepo.Object, customerRepo.Object);

        var result = await service.CancelOrderAsync(11, 1);

        Assert.False(result.IsSuccess);
        Assert.Equal("Заказ уже готовится или в пути", result.ErrorMessage);
    }

    private static OrderService CreateOrderServiceWithDefaults(CustomerTier customerTier = CustomerTier.Regular)
    {
        var restaurantRepo = new Mock<IRestaurantRepository>();
        var menuRepo = new Mock<IMenuItemRepository>();
        var orderRepo = new Mock<IOrderRepository>();
        var customerRepo = new Mock<ICustomerRepository>();

        restaurantRepo.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(new Restaurant
            {
                Id = 1,
                IsOpen = true,
                MinOrderAmount = 500m,
                DeliveryFee = 100m
            });

        customerRepo.Setup(c => c.GetByIdAsync(1))
            .ReturnsAsync(new Customer
            {
                Id = 1,
                Name = "Test",
                Phone = "000",
                Tier = customerTier
            });

        return new OrderService(restaurantRepo.Object, menuRepo.Object, orderRepo.Object, customerRepo.Object);
    }

    private static List<OrderItemDto> BuildItems(int quantity, decimal pricePerItem) =>
        new()
        {
            new OrderItemDto
            {
                MenuItemId = 1,
                Name = "Burger",
                Quantity = quantity,
                Price = pricePerItem
            }
        };
}