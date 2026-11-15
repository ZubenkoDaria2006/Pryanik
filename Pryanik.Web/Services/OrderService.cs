using System.Data;
using Microsoft.EntityFrameworkCore;
using Pryanik.Web.Data;
using Pryanik.Web.Models;
using Pryanik.Web.ViewModels;

namespace Pryanik.Web.Services;

public interface IOrderService
{
    Task<(Order? Order, string Error)> CheckoutAsync(string buyerId, CheckoutViewModel delivery);
    Task<(bool Ok, string Message)> PayAsync(string buyerId, int orderId, bool simulateSuccess);
    Task<(bool Ok, string Message)> CancelAsync(string buyerId, int orderId);
    Task<(bool Ok, string Message)> ConfirmAsync(int orderId);
}

public class OrderService(ShopDbContext db, IWebHostEnvironment environment, IServiceScopeFactory scopeFactory) : IOrderService
{
    public Task<(Order? Order, string Error)> CheckoutAsync(string buyerId, CheckoutViewModel delivery)
    {
        var orderNumber = $"PR-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..24].ToUpperInvariant();
        var strategy = db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(ExecuteCheckoutAttemptAsync);

        async Task<(Order? Order, string Error)> ExecuteCheckoutAttemptAsync()
        {
            // Для повторного выполнения используем отдельный контекст базы.
            await using var scope = scopeFactory.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            // Заказ не дублируется, если подтверждение транзакции потерялось.
            var existingOrder = await context.Orders.AsNoTracking()
                .SingleOrDefaultAsync(x => x.BuyerId == buyerId && x.Number == orderNumber);
            if (existingOrder is not null) return (existingOrder, "");

            var cart = await context.Carts.Include(x => x.Items).ThenInclude(x => x.Product)
                .Include(x => x.Items).ThenInclude(x => x.CustomToy)
                .SingleOrDefaultAsync(x => x.BuyerId == buyerId);
            if (cart is null || cart.Items.Count == 0) return (null, "Корзина пуста.");

            var order = new Order
            {
                BuyerId = buyerId,
                Number = orderNumber,
                Status = OrderStatus.AwaitingPayment,
                Delivery = new DeliveryDetails
                {
                    Recipient = delivery.Recipient.Trim(),
                    Phone = delivery.Phone.Trim(),
                    Address = delivery.Address.Trim(),
                    Comment = delivery.Comment?.Trim()
                }
            };

            foreach (var item in cart.Items)
            {
                if (item.Quantity is < 1 or > 100)
                    return (null, "Недопустимое количество в корзине.");

                if (item.ProductId is int productId)
                {
                    var product = item.Product;
                    if (product is null || product.IsArchived || product.Price <= 0)
                        return (null, "Один из товаров недоступен для оформления.");

                    var affected = await context.Products
                        .Where(p => p.Id == productId && !p.IsArchived && p.StockQuantity >= item.Quantity)
                        .ExecuteUpdateAsync(setters => setters.SetProperty(
                            p => p.StockQuantity, p => p.StockQuantity - item.Quantity));
                    if (affected != 1)
                        return (null, $"Недостаточный остаток: {product.Name}.");

                    order.Items.Add(new OrderItem
                    {
                        ProductId = productId,
                        ProductName = product.Name,
                        Quantity = item.Quantity,
                        UnitPrice = product.Price,
                        TotalPrice = product.Price * item.Quantity
                    });
                }
                else if (item.CustomToyId is int toyId)
                {
                    var toy = item.CustomToy;
                    if (toy is null || toy.OwnerId != buyerId || item.Quantity != 1)
                        return (null, "Ошибка данных индивидуальной игрушки.");

                    order.Items.Add(new OrderItem
                    {
                        CustomToyId = toyId,
                        ProductName = toy.Name,
                        Quantity = 1,
                        UnitPrice = toy.FinalPrice,
                        TotalPrice = toy.FinalPrice,
                        CustomizationSummary = toy.Summary
                    });
                }
                else
                {
                    return (null, "Неизвестный вид товара.");
                }
            }

            order.TotalAmount = order.Items.Sum(x => x.TotalPrice);
            if (order.TotalAmount <= 0)
                return (null, "Стоимость заказа должна быть положительной.");

            context.Orders.Add(order);
            context.CartItems.RemoveRange(cart.Items);
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
            return (order, "");
        }
    }

    public Task<(bool Ok, string Message)> PayAsync(string buyerId, int orderId, bool simulateSuccess)
    {
        if (!environment.IsDevelopment())
            return Task.FromResult((false, "Оплата недоступна: платёжный сервис пока не подключён."));

        var strategy = db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(ExecutePaymentAttemptAsync);

        async Task<(bool Ok, string Message)> ExecutePaymentAttemptAsync()
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            // Блокировка заказа защищает от одновременной оплаты и отмены.
            var lockedOrders = await context.Orders.FromSqlInterpolated(
                    $"SELECT * FROM `Orders` WHERE `Id` = {orderId} AND `BuyerId` = {buyerId} FOR UPDATE")
                .ToListAsync();
            var order = lockedOrders.SingleOrDefault();
            if (order is null) return (false, "Заказ не найден.");
            if (order.Status != OrderStatus.AwaitingPayment)
                return (false, "Этот заказ нельзя оплатить повторно.");

            if (simulateSuccess)
                order.Status = OrderStatus.Paid;

            context.Payments.Add(new Payment
            {
                OrderId = order.Id,
                Amount = order.TotalAmount,
                Status = simulateSuccess ? PaymentStatus.Successful : PaymentStatus.Failed
            });

            await context.SaveChangesAsync();
            await transaction.CommitAsync();
            return simulateSuccess
                ? (true, "Оплата зарегистрирована, заказ оплачен.")
                : (false, "Оплата отклонена. Заказ ожидает оплаты.");
        }
    }

    public Task<(bool Ok, string Message)> CancelAsync(string buyerId, int orderId)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(ExecuteCancellationAttemptAsync);

        async Task<(bool Ok, string Message)> ExecuteCancellationAttemptAsync()
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var lockedOrders = await context.Orders.FromSqlInterpolated(
                    $"SELECT * FROM `Orders` WHERE `Id` = {orderId} AND `BuyerId` = {buyerId} FOR UPDATE")
                .ToListAsync();
            var order = lockedOrders.SingleOrDefault();
            if (order is null) return (false, "Заказ не найден.");
            if (order.Status != OrderStatus.AwaitingPayment)
                return (false, "Отменить можно только неоплаченный заказ.");

            var orderItems = await context.OrderItems.Where(x => x.OrderId == order.Id).ToListAsync();
            foreach (var line in orderItems.Where(x => x.ProductId != null))
            {
                await context.Products.Where(x => x.Id == line.ProductId!.Value)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.StockQuantity, x => x.StockQuantity + line.Quantity));
            }

            order.Status = OrderStatus.Cancelled;
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
            return (true, "Заказ отменён, товары возвращены в остатки.");
        }
    }

    public async Task<(bool Ok, string Message)> ConfirmAsync(int orderId)
    {
        var affected = await db.Orders.Where(x => x.Id == orderId && x.Status == OrderStatus.Paid)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, OrderStatus.Confirmed));
        return affected == 1
            ? (true, "Заказ подтверждён.")
            : (false, "Подтвердить можно только оплаченный заказ.");
    }
}
