using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TekinStore.Data;
using TekinStore.Models;

namespace TekinStore.Services;

public class OrderService(StoreDb db, CartService carts)
{
    public record Result(Order? Order, string? Error);

    public async Task<Result> PlaceAsync(CheckoutForm f, int? userId)
    {
        var cart = await carts.GetAsync();
        if (cart.Lines.Count == 0) return new(null, "Your cart is empty.");

        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var line in cart.Lines)
        {
            // One atomic statement, so two buyers can never both take the last one.
            var taken = await db.Variants.Where(v => v.Id == line.Variant.Id && v.Stock >= line.Quantity)
                .ExecuteUpdateAsync(s => s.SetProperty(v => v.Stock, v => v.Stock - line.Quantity));
            if (taken == 0)
            {
                await tx.RollbackAsync();
                return new(null, $"{line.Variant.Product.Name} in {Finishes.Name(line.Variant.Finish)} has just sold out in that quantity. Please check your cart.");
            }
        }

        var order = new Order
        {
            Number = NewNumber(), UserId = userId,
            Name = f.Name.Trim(), Phone = Patterns.NormalisePhone(f.Phone), Email = f.Email?.Trim(),
            Address = f.Address.Trim(), City = f.City.Trim(), State = f.State, Pincode = f.Pincode,
            Gstin = f.Gstin?.ToUpperInvariant(), Notes = f.Notes, Payment = f.Payment,
            Subtotal = cart.Subtotal, Discount = cart.Discount, Shipping = cart.Shipping, Total = cart.Total, CouponCode = cart.Coupon?.Code,
            Items = cart.Lines.Select(l => new OrderItem
            {
                VariantId = l.Variant.Id, ProductName = l.Variant.Product.Name, FinishName = Finishes.Name(l.Variant.Finish),
                UnitPrice = l.Variant.Price, Quantity = l.Quantity
            }).ToList(),
            Events = [new OrderEvent { Status = OrderStatus.Placed }]
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        carts.Clear();
        return new(order, null);
    }

    /// <summary>Moves an order on. Cancelling puts the stock back. Cancelled orders are final.</summary>
    public async Task<string?> UpdateAsync(int id, OrderStatus status, string? courier, string? tracking, string? note)
    {
        var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return "Order not found.";
        if (order.Status == OrderStatus.Cancelled && status != OrderStatus.Cancelled) return "A cancelled order can't be reopened. Its stock is already back on sale.";

        await using var tx = await db.Database.BeginTransactionAsync();
        order.Courier = Clean(courier);
        order.TrackingNumber = Clean(tracking);
        if (order.Status != status || Clean(note) is not null)
            db.OrderEvents.Add(new OrderEvent { OrderId = id, Status = status, Note = Clean(note) });
        if (status == OrderStatus.Cancelled && order.Status != OrderStatus.Cancelled)
            foreach (var item in order.Items.Where(i => i.VariantId != null))
                await db.Variants.Where(v => v.Id == item.VariantId).ExecuteUpdateAsync(s => s.SetProperty(v => v.Stock, v => v.Stock + item.Quantity));
        order.Status = status;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return null;
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static string NewNumber()
    {
        const string alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";
        return $"TK{India.Today:yyMMdd}-{RandomNumberGenerator.GetString(alphabet, 6)}";
    }
}
