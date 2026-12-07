using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace RefactorGodMethodController.Repositories;

public sealed class OrderRepository(
    OrdersDbContext db,
    ILogger<OrderRepository> logger) : IOrderRepository
{
    public Task<Customer?> FindCustomerByEmailAsync(string email, CancellationToken ct) =>
        db.Customers.FirstOrDefaultAsync(x => x.Email == email, ct);

    public Task<CustomerAddress?> FindAddressAsync(int customerId, string postalCode, CancellationToken ct) =>
        db.Addresses.FirstOrDefaultAsync(
            x => x.CustomerId == customerId && x.PostalCode == postalCode, ct);

    public Task<Coupon?> FindCouponAsync(string code, CancellationToken ct) =>
        db.Coupons.FirstOrDefaultAsync(x => x.Code == code, ct);

    public async Task<IReadOnlyDictionary<int, Product>> GetProductsByIdsAsync(
        IEnumerable<int> productIds, CancellationToken ct)
    {
        var ids = productIds.Distinct().ToList();
        return await db.Products
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);
    }

    public Task<int> GetOrderCountForDateAsync(DateTime utcDate, CancellationToken ct)
    {
        var start = utcDate.Date;
        var end = start.AddDays(1);
        return db.Orders.CountAsync(o => o.CreatedAt >= start && o.CreatedAt < end, ct);
    }

    public async Task AddCustomerAsync(Customer customer, CancellationToken ct)
    {
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
    }

    public async Task SaveOrderGraphAsync(
        Order order,
        Coupon? coupon,
        Customer customer,
        bool sendToWarehouse,
        bool priority,
        bool saveCard,
        string? paymentToken,
        string? lastFour,
        bool sendEmail,
        bool sendSms,
        string phone,
        CancellationToken ct)
    {
        try
        {
            db.Orders.Add(order);
            await db.SaveChangesAsync(ct);

            db.Payments.Add(new Payment
            {
                OrderId = order.Id,
                Amount = order.Total,
                Status = order.PaymentStatus,
                Reference = order.PaymentReference,
                CreatedAt = DateTime.UtcNow
            });

            if (coupon is not null && order.Discount > 0)
            {
                db.Redemptions.Add(new CouponRedemption
                {
                    CouponId = coupon.Id,
                    CustomerId = customer.Id,
                    OrderId = order.Id
                });
            }

            if (sendEmail)
            {
                db.Notifications.Add(new Notification
                {
                    OrderId = order.Id,
                    Recipient = customer.Email,
                    Type = "email"
                });
            }

            if (sendSms && phone.Length > 0)
            {
                db.Notifications.Add(new Notification
                {
                    OrderId = order.Id,
                    Recipient = phone,
                    Type = "sms"
                });
            }

            if (sendToWarehouse)
            {
                db.FulfillmentJobs.Add(new FulfillmentJob
                {
                    OrderId = order.Id,
                    Priority = priority ? 10 : 1,
                    Status = "queued"
                });
            }

            if (saveCard && paymentToken is not null)
            {
                db.SavedCards.Add(new SavedCard
                {
                    CustomerId = customer.Id,
                    Token = paymentToken,
                    LastFour = lastFour ?? ""
                });
            }

            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Database update failed while saving order {OrderNumber}", order.OrderNumber);
            throw;
        }
    }
}