using Microsoft.EntityFrameworkCore;

namespace RefactorGodMethodController.Repositories;

public interface IOrderRepository
{
    Task<Customer?> FindCustomerByEmailAsync(string email, CancellationToken ct);
    Task<CustomerAddress?> FindAddressAsync(int customerId, string postalCode, CancellationToken ct);
    Task<Coupon?> FindCouponAsync(string code, CancellationToken ct);
    Task<IReadOnlyDictionary<int, Product>> GetProductsByIdsAsync(
        IEnumerable<int> productIds, CancellationToken ct);
    Task<int> GetOrderCountForDateAsync(DateTime utcDate, CancellationToken ct);
    Task AddCustomerAsync(Customer customer, CancellationToken ct);
    Task SaveOrderGraphAsync(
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
        CancellationToken ct);
}