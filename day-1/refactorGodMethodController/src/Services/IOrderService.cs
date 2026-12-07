namespace RefactorGodMethodController.Services;

public sealed record OrderCreationOutcome(
    bool IsValid,
    IDictionary<string, string[]>? ValidationErrors,
    OrderResponse? Order);

public sealed record OrderResponse(
    int OrderId,
    string OrderNumber,
    string Status,
    string Currency,
    decimal Subtotal,
    decimal Discount,
    decimal Tax,
    decimal Shipping,
    decimal Total,
    IReadOnlyList<string> Warnings);

public interface IOrderService
{
    Task<OrderCreationOutcome> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct);
}