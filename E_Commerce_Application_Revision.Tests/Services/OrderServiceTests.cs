using E_Commerce_Application_Revision.DTOs.Order;
using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Interfaces.Services;
using E_Commerce_Application_Revision.Models;
using E_Commerce_Application_Revision.Services;
using Moq;

namespace E_Commerce_Application_Revision.Tests.Services;

public class OrderServiceTests
{
    private readonly Mock<IOrderRepository> orderRepository = new();
    private readonly Mock<ICartRepository> cartRepository = new();
    private readonly Mock<IPaymentSimulator> paymentSimulator = new();
    private readonly OrderService service;

    public OrderServiceTests()
    {
        service = new OrderService(
            orderRepository.Object,
            cartRepository.Object,
            paymentSimulator.Object);
    }

    [Fact]
    public async Task CheckoutAsync_WithValidCart_CreatesPaidOrderAndClearsCart()
    {
        var cart = TestData.CartWithProduct(userId: 7, quantity: 2, price: 25m);
        SetupCart(cart);
        SetupSuccessfulPayment(PaymentMethod.CardSimulation, 50m);
        orderRepository
            .Setup(repository => repository.SaveOrderAndClearCartAsync(
                It.IsAny<Order>(), cart))
            .Callback<Order, Cart>((order, _) => order.OrderId = 100)
            .Returns(Task.CompletedTask);

        var result = await service.CheckoutAsync(7, ValidRequest("Card Simulation"));

        Assert.Equal(100, result.Order.OrderId);
        Assert.Equal("Confirmed", result.Order.OrderStatus);
        Assert.Equal("Paid", result.Order.PaymentStatus);
        Assert.Equal(50m, result.Order.TotalAmount);
        Assert.Equal("SIM-CARDSIMULATION-5000", result.Payment.TransactionId);
        orderRepository.Verify(repository => repository.SaveOrderAndClearCartAsync(
            It.Is<Order>(order => order.UserId == 7 && order.TotalAmount == 50m), cart), Times.Once);
        orderRepository.Verify(repository => repository.AddAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_WhenCartDoesNotExist_Throws()
    {
        cartRepository
            .Setup(repository => repository.GetByUserIdAsync(7, false))
            .ReturnsAsync((Cart?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CheckoutAsync(
            7,
            ValidRequest("CashOnDelivery")));

        paymentSimulator.Verify(simulator => simulator.ProcessAsync(
            It.IsAny<PaymentMethod>(), It.IsAny<decimal>()), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_WhenCartIsEmpty_Throws()
    {
        SetupCart(new Cart { UserId = 7 });

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CheckoutAsync(
            7,
            ValidRequest("CashOnDelivery")));
    }

    [Fact]
    public async Task CheckoutAsync_WhenQuantityIsInvalid_Throws()
    {
        var cart = TestData.CartWithProduct(userId: 7, quantity: 0, price: 25m);
        SetupCart(cart);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.CheckoutAsync(
            7,
            ValidRequest("CashOnDelivery")));
    }

    [Fact]
    public async Task CheckoutAsync_WhenProductIsInactive_Throws()
    {
        var cart = TestData.CartWithProduct(userId: 7, quantity: 1, price: 25m, isActive: false);
        SetupCart(cart);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CheckoutAsync(
            7,
            ValidRequest("CashOnDelivery")));
    }

    [Fact]
    public async Task CheckoutAsync_UsesCurrentDatabasePriceAndCreatesSnapshots()
    {
        var cart = TestData.CartWithProduct(
            userId: 7,
            quantity: 2,
            price: 99m,
            productName: "Current Keyboard",
            cartUnitPrice: 1m);
        SetupCart(cart);
        SetupSuccessfulPayment(PaymentMethod.UpiSimulation, 198m);
        Order? savedOrder = null;
        orderRepository
            .Setup(repository => repository.SaveOrderAndClearCartAsync(It.IsAny<Order>(), cart))
            .Callback<Order, Cart>((order, _) => savedOrder = order)
            .Returns(Task.CompletedTask);

        await service.CheckoutAsync(7, ValidRequest("UPI Simulation"));

        Assert.NotNull(savedOrder);
        var orderItem = Assert.Single(savedOrder.OrderItems);
        Assert.Equal("Current Keyboard", orderItem.ProductName);
        Assert.Equal(99m, orderItem.UnitPrice);
        Assert.Equal(198m, orderItem.Subtotal);
        Assert.Equal(198m, savedOrder.TotalAmount);
    }

    [Fact]
    public async Task CheckoutAsync_CalculatesSubtotalsAndTotal()
    {
        var cart = TestData.CartWithTwoProducts(7);
        SetupCart(cart);
        SetupSuccessfulPayment(PaymentMethod.CashOnDelivery, 80m);
        Order? savedOrder = null;
        orderRepository
            .Setup(repository => repository.SaveOrderAndClearCartAsync(It.IsAny<Order>(), cart))
            .Callback<Order, Cart>((order, _) => savedOrder = order)
            .Returns(Task.CompletedTask);

        await service.CheckoutAsync(7, ValidRequest("Cash on Delivery"));

        Assert.NotNull(savedOrder);
        Assert.Equal(80m, savedOrder.TotalAmount);
        Assert.Equal(2, savedOrder.OrderItems.Count);
        Assert.Contains(savedOrder.OrderItems, item => item.Subtotal == 50m);
        Assert.Contains(savedOrder.OrderItems, item => item.Subtotal == 30m);
    }

    [Fact]
    public async Task CheckoutAsync_WhenPaymentFails_SavesFailedOrderAndDoesNotClearCart()
    {
        var cart = TestData.CartWithProduct(userId: 7, quantity: 1, price: 25m);
        SetupCart(cart);
        paymentSimulator
            .Setup(simulator => simulator.ProcessAsync(PaymentMethod.CardSimulation, 25m))
            .ReturnsAsync(new PaymentSimulationResult
            {
                Status = PaymentStatus.Failed,
                Message = "Simulated payment failure."
            });
        Order? savedOrder = null;
        orderRepository
            .Setup(repository => repository.AddAsync(It.IsAny<Order>()))
            .Callback<Order>(order => savedOrder = order)
            .Returns(Task.CompletedTask);
        orderRepository.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

        var result = await service.CheckoutAsync(7, ValidRequest("Card Simulation"));

        Assert.NotNull(savedOrder);
        Assert.Equal("PaymentFailed", result.Order.OrderStatus);
        Assert.Equal("Failed", result.Order.PaymentStatus);
        Assert.Equal("Failed", result.Payment.PaymentStatus);
        orderRepository.Verify(repository => repository.AddAsync(It.Is<Order>(
            order => order.PaymentStatus == PaymentStatus.Failed)), Times.Once);
        orderRepository.Verify(repository => repository.SaveOrderAndClearCartAsync(
            It.IsAny<Order>(), It.IsAny<Cart>()), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_WhenSuccessfulPayment_UsesAtomicOrderAndCartOperation()
    {
        var cart = TestData.CartWithProduct(userId: 7, quantity: 1, price: 25m);
        SetupCart(cart);
        SetupSuccessfulPayment(PaymentMethod.CashOnDelivery, 25m);
        var operationOrder = new List<string>();
        orderRepository
            .Setup(repository => repository.SaveOrderAndClearCartAsync(It.IsAny<Order>(), cart))
            .Callback(() => operationOrder.Add("save-and-clear"))
            .Returns(Task.CompletedTask);

        await service.CheckoutAsync(7, ValidRequest("CashOnDelivery"));

        Assert.Equal(new[] { "save-and-clear" }, operationOrder);
        orderRepository.Verify(repository => repository.AddAsync(It.IsAny<Order>()), Times.Never);
    }

    [Theory]
    [InlineData("CashOnDelivery", PaymentMethod.CashOnDelivery)]
    [InlineData("Cash on Delivery", PaymentMethod.CashOnDelivery)]
    [InlineData("UPI Simulation", PaymentMethod.UpiSimulation)]
    [InlineData("Card-Simulation", PaymentMethod.CardSimulation)]
    public async Task CheckoutAsync_SupportsConfiguredPaymentMethods(
        string paymentMethod,
        PaymentMethod expectedMethod)
    {
        var cart = TestData.CartWithProduct(userId: 7, quantity: 1, price: 25m);
        SetupCart(cart);
        SetupSuccessfulPayment(expectedMethod, 25m);
        orderRepository
            .Setup(repository => repository.SaveOrderAndClearCartAsync(It.IsAny<Order>(), cart))
            .Returns(Task.CompletedTask);

        var result = await service.CheckoutAsync(7, ValidRequest(paymentMethod));

        Assert.Equal(expectedMethod.ToString(), result.Payment.PaymentMethod);
        paymentSimulator.Verify(simulator => simulator.ProcessAsync(expectedMethod, 25m), Times.Once);
    }

    [Fact]
    public async Task CheckoutAsync_WithUnsupportedPaymentMethod_ThrowsValidationException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => service.CheckoutAsync(
            7,
            ValidRequest("Bitcoin")));
    }

    [Fact]
    public async Task GetUserOrdersAsync_ReturnsOnlyMappedUserOrders()
    {
        var orders = new[] { TestData.Order(11, 7, "ORD-1", 50m) };
        orderRepository.Setup(repository => repository.GetByUserIdAsync(7)).ReturnsAsync(orders);

        var result = await service.GetUserOrdersAsync(7);

        var order = Assert.Single(result);
        Assert.Equal(11, order.OrderId);
        Assert.Equal("ORD-1", order.OrderNumber);
    }

    [Fact]
    public async Task GetOrderByIdAsync_WhenOwned_ReturnsOrderDetails()
    {
        var order = TestData.Order(11, 7, "ORD-1", 50m);
        orderRepository.Setup(repository => repository.GetByIdAsync(7, 11)).ReturnsAsync(order);

        var result = await service.GetOrderByIdAsync(7, 11);

        Assert.NotNull(result);
        Assert.Equal("ORD-1", result.OrderNumber);
    }

    [Fact]
    public async Task GetOrderByIdAsync_WhenOrderBelongsToAnotherUser_ReturnsNull()
    {
        orderRepository.Setup(repository => repository.GetByIdAsync(7, 11))
            .ReturnsAsync((Order?)null);

        var result = await service.GetOrderByIdAsync(7, 11);

        Assert.Null(result);
        orderRepository.Verify(repository => repository.GetByIdAsync(7, 11), Times.Once);
    }

    [Fact]
    public async Task GetOrderByIdAsync_WhenOrderDoesNotExist_ReturnsNull()
    {
        orderRepository.Setup(repository => repository.GetByIdAsync(7, 999))
            .ReturnsAsync((Order?)null);

        var result = await service.GetOrderByIdAsync(7, 999);

        Assert.Null(result);
    }

    [Fact]
    public async Task PaymentSimulator_ReturnsDeterministicSuccessForSupportedMethod()
    {
        var simulator = new PaymentSimulator();

        var first = await simulator.ProcessAsync(PaymentMethod.UpiSimulation, 12.50m);
        var second = await simulator.ProcessAsync(PaymentMethod.UpiSimulation, 12.50m);

        Assert.Equal(PaymentStatus.Paid, first.Status);
        Assert.Equal(first.TransactionId, second.TransactionId);
        Assert.Equal("SIM-UPISIMULATION-1250", first.TransactionId);
    }

    [Fact]
    public async Task PaymentSimulator_ReturnsFailureForInvalidAmount()
    {
        var simulator = new PaymentSimulator();

        var result = await simulator.ProcessAsync(PaymentMethod.CardSimulation, 0m);

        Assert.Equal(PaymentStatus.Failed, result.Status);
        Assert.Empty(result.TransactionId);
    }

    private void SetupCart(Cart cart)
    {
        cartRepository
            .Setup(repository => repository.GetByUserIdAsync(cart.UserId, false))
            .ReturnsAsync(cart);
    }

    private void SetupSuccessfulPayment(PaymentMethod paymentMethod, decimal amount)
    {
        paymentSimulator
            .Setup(simulator => simulator.ProcessAsync(paymentMethod, amount))
            .ReturnsAsync(new PaymentSimulationResult
            {
                Status = PaymentStatus.Paid,
                TransactionId = $"SIM-{paymentMethod.ToString().ToUpperInvariant()}-{amount:0.00}".Replace(".", string.Empty),
                Message = "Payment simulation completed successfully."
            });
    }

    private static CheckoutRequest ValidRequest(string paymentMethod)
    {
        return new CheckoutRequest
        {
            ShippingAddress = "1 Main Street, Chennai",
            PaymentMethod = paymentMethod
        };
    }

    private static class TestData
    {
        public static Cart CartWithProduct(
            int userId,
            int quantity,
            decimal price,
            string productName = "Keyboard",
            decimal? cartUnitPrice = null,
            bool isActive = true)
        {
            var cart = new Cart
            {
                CartId = 10,
                UserId = userId,
                CreatedAt = DateTime.UtcNow.AddMinutes(-10),
                UpdatedAt = DateTime.UtcNow
            };
            var product = Product(3, productName, price, isActive);
            var cartItem = new CartItem
            {
                CartItemId = 20,
                CartId = cart.CartId,
                ProductId = product.ProductId,
                Quantity = quantity,
                UnitPrice = cartUnitPrice ?? price,
                Product = product,
                Cart = cart
            };
            cart.CartItems.Add(cartItem);
            return cart;
        }

        public static Cart CartWithTwoProducts(int userId)
        {
            var cart = CartWithProduct(userId, 2, 25m, "Keyboard");
            var mouse = Product(4, "Mouse", 15m);
            cart.CartItems.Add(new CartItem
            {
                CartItemId = 21,
                CartId = cart.CartId,
                ProductId = mouse.ProductId,
                Quantity = 2,
                UnitPrice = 15m,
                Product = mouse,
                Cart = cart
            });
            return cart;
        }

        public static Product Product(int id, string name, decimal price, bool isActive = true)
        {
            return new Product
            {
                ProductId = id,
                Name = name,
                Price = price,
                StockQuantity = 20,
                CategoryId = 1,
                IsActive = isActive
            };
        }

        public static Order Order(int id, int userId, string orderNumber, decimal total)
        {
            return new Order
            {
                OrderId = id,
                UserId = userId,
                OrderNumber = orderNumber,
                OrderDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                TotalAmount = total,
                OrderStatus = OrderStatus.Confirmed,
                PaymentStatus = PaymentStatus.Paid,
                PaymentMethod = PaymentMethod.CashOnDelivery,
                ShippingAddress = "1 Main Street"
            };
        }
    }
}
