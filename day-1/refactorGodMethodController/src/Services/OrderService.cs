using Microsoft.Extensions.Logging;
using RefactorGodMethodController.Repositories;

namespace RefactorGodMethodController.Services;

public sealed class OrderService(
    IOrderRepository repository,
    ILogger<OrderService> logger) : IOrderService
{
    private static readonly HashSet<string> SupportedCurrencies = ["USD", "CAD", "EUR"];

    public async Task<OrderCreationOutcome> CreateOrderAsync(
        CreateOrderRequest request, CancellationToken ct)
    {
        var errors = new Dictionary<string, List<string>>();
        var warnings = new List<string>();

        void AddError(string field, string message)
        {
            if (!errors.TryGetValue(field, out var list))
            {
                list = [];
                errors[field] = list;
            }
            list.Add(message);
        }

        if (request.Customer is null)
        {
            AddError(nameof(request.Customer), "Customer is required.");
            return Fail(errors);
        }

        var email = (request.Customer.Email ?? "").Trim().ToLowerInvariant();
        var name = (request.Customer.Name ?? "").Trim();
        var phone = (request.Customer.Phone ?? "").Trim();
        var currency = (request.Currency ?? "USD").Trim().ToUpperInvariant();
        var source = (request.Source ?? "web").Trim().ToLowerInvariant();
        var shippingMethod = (request.ShippingMethod ?? "standard").Trim().ToLowerInvariant();
        var couponCode = (request.CouponCode ?? "").Trim().ToUpperInvariant();

        if (email.Length == 0 || !email.Contains('@'))
            AddError("Customer.Email", "Valid email is required.");
        if (name.Length == 0 || name.Length > 120)
            AddError("Customer.Name", "Name is required and must be 120 characters or fewer.");
        if (!SupportedCurrencies.Contains(currency))
            AddError(nameof(request.Currency), "Unsupported currency.");

        var validLines = (request.Lines ?? []).Where(l => l is not null).Cast<OrderLineInput>().ToList();
        if (request.Lines is null || validLines.Count == 0 || validLines.Count > 40)
            AddError(nameof(request.Lines), "Order must have between 1 and 40 valid lines.");

        if (request.Note?.Length > 500)
            AddError(nameof(request.Note), "Note is too long.");
        if (shippingMethod != "pickup" && request.Address is null)
            AddError(nameof(request.Address), "Address is required unless shipping method is pickup.");
        if (shippingMethod != "pickup" && string.IsNullOrWhiteSpace(request.PaymentToken))
            AddError(nameof(request.PaymentToken), "Payment token is required.");
        if (request.Address?.Line1?.Length > 180)
            AddError("Address.Line1", "Address line is too long.");
        if (request.Address?.City?.Length > 100)
            AddError("Address.City", "City is too long.");

        foreach (var line in validLines)
        {
            if (line.ProductId < 1 || line.Quantity < 1 || line.Quantity > 99)
                AddError(nameof(request.Lines), "Each line needs a valid product ID and quantity from 1 to 99.");
            if (line.Note?.Length > 200)
                AddError(nameof(request.Lines), "Line note is too long.");
        }

        if (errors.Count > 0)
            return Fail(errors);

        var customer = await repository.FindCustomerByEmailAsync(email, ct);
        if (customer is null)
        {
            customer = new Customer
            {
                Email = email,
                Name = name,
                Phone = phone,
                IsActive = true
            };
            await repository.AddCustomerAsync(customer, ct);
        }
        else
        {
            customer.Name = name;
            customer.Phone = phone;
            customer.UpdatedAt = DateTime.UtcNow;
        }

        if (!customer.IsActive)
        {
            AddError(nameof(request.Customer), "Customer is inactive.");
            return Fail(errors);
        }

        CustomerAddress? address = null;
        if (request.Address is not null)
        {
            var postal = (request.Address.PostalCode ?? "").Trim();
            address = await repository.FindAddressAsync(customer.Id, postal, ct)
                ?? new CustomerAddress
                {
                    CustomerId = customer.Id,
                    Line1 = (request.Address.Line1 ?? "").Trim(),
                    City = (request.Address.City ?? "").Trim(),
                    PostalCode = postal,
                    Country = (request.Address.Country ?? "US").Trim()
                };
        }

        Coupon? coupon = null;
        if (couponCode.Length > 0)
        {
            var found = await repository.FindCouponAsync(couponCode, ct);
            if (found is null)
            {
                warnings.Add("Coupon not found.");
            }
            else if (!found.IsActive || (found.ExpiresAt.HasValue && found.ExpiresAt.Value < DateTime.UtcNow))
            {
                warnings.Add("Coupon is inactive or expired.");
            }
            else if (found.Uses >= found.MaximumUses)
            {
                warnings.Add("Coupon usage limit reached.");
            }
            else
            {
                coupon = found;
            }
        }

        var products = await repository.GetProductsByIdsAsync(validLines.Select(l => l.ProductId), ct);
        decimal subtotal = 0m;
        var itemCount = 0;
        var orderLines = new List<OrderLine>();

        foreach (var line in validLines)
        {
            if (!products.TryGetValue(line.ProductId, out var product))
            {
                AddError(nameof(request.Lines), $"Product {line.ProductId} not found.");
                continue;
            }

            if (!product.IsActive)
            {
                AddError(nameof(request.Lines), $"{product.Name} is unavailable.");
                continue;
            }

            // Fixed off-by-one bug: removed "+ 1" so stock cannot be over-allocated
            if (product.Stock < line.Quantity)
            {
                AddError(nameof(request.Lines), $"Insufficient stock: {product.Name}.");
                continue;
            }

            if (line.Quantity > product.MaxPerOrder)
            {
                AddError(nameof(request.Lines), $"Quantity limit exceeded: {product.Name}.");
                continue;
            }

            var lineTotal = product.Price * line.Quantity;
            subtotal += lineTotal;
            itemCount += line.Quantity;
            product.Stock -= line.Quantity;

            orderLines.Add(new OrderLine
            {
                ProductId = product.Id,
                Name = product.Name,
                Sku = product.Sku,
                Quantity = line.Quantity,
                UnitPrice = product.Price,
                Total = lineTotal,
                GiftWrap = line.GiftWrap
            });
        }

        if (errors.Count > 0)
            return Fail(errors);

        decimal discount = 0m;
        if (coupon is not null)
        {
            if (coupon.MinimumSpend <= subtotal)
            {
                discount = coupon.IsPercent
                    ? Math.Round(subtotal * coupon.Value / 100m, 2)
                    : Math.Min(subtotal, coupon.Value);
                coupon.Uses++;
            }
            else
            {
                warnings.Add("Coupon minimum spend not met.");
            }
        }

        if (request.UsePoints && customer.Points > 0)
        {
            var pointsDiscount = Math.Min(customer.Points / 100m, Math.Max(0m, subtotal - discount));
            discount += pointsDiscount;
            customer.Points -= (int)(pointsDiscount * 100);
        }

        var taxRate = address?.Country == "US" && !request.TaxExempt ? 0.08m : 0m;
        var tax = Math.Round(Math.Max(0m, subtotal - discount) * taxRate, 2);
        var shipping = shippingMethod == "pickup" ? 0m : (shippingMethod == "express" ? 20m : 8m);
        if (shippingMethod != "pickup" && itemCount > 20)
            shipping += 5m;

        var total = subtotal - discount + tax + shipping;
        if (total <= 0m)
            AddError("Total", "Order total must be positive.");
        if (total > 5000m && !request.AllowLargeOrder)
            AddError("Total", "Manual approval required for orders over 5000.");
        if (request.DeliveryDate?.Date < DateTime.UtcNow.Date)
            AddError(nameof(request.DeliveryDate), "Delivery date cannot be in the past.");
        if (request.DeliveryDate?.DayOfWeek == DayOfWeek.Sunday)
            warnings.Add("Sunday delivery not guaranteed.");

        if (errors.Count > 0)
            return Fail(errors);

        var paymentAuthorized = false;
        var paymentStatus = "pending";
        var paymentReference = "";

        if (request.PaymentMethod == "invoice" && customer.IsBusiness)
        {
            paymentAuthorized = true;
            paymentStatus = "invoice";
        }
        else if (shippingMethod == "pickup" && request.PaymentToken is null)
        {
            paymentAuthorized = true;
            paymentStatus = "pay_at_pickup";
        }
        else if (request.PaymentToken!.StartsWith("declined", StringComparison.OrdinalIgnoreCase))
        {
            AddError(nameof(request.PaymentToken), "Payment declined.");
        }
        else if (request.PaymentToken.StartsWith("error", StringComparison.OrdinalIgnoreCase))
        {
            AddError(nameof(request.PaymentToken), "Payment processor error.");
        }
        else
        {
            paymentAuthorized = true;
            paymentStatus = "authorized";
            paymentReference = Guid.NewGuid().ToString("N");
        }

        if (errors.Count > 0)
            return Fail(errors);

        var now = DateTime.UtcNow;
        var dailyCount = await repository.GetOrderCountForDateAsync(now, ct);
        var orderNumber = $"O-{now:yyyyMMdd}-{dailyCount + 1:0000}-{Guid.NewGuid().ToString("N")[..4]}";

        var order = new Order
        {
            OrderNumber = orderNumber,
            CustomerId = customer.Id,
            Email = email,
            Status = request.AutoConfirm && paymentAuthorized ? "confirmed" : "awaiting_payment",
            Currency = currency,
            Source = source,
            ShippingMethod = shippingMethod,
            Address = address,
            Note = (request.Note ?? "").Trim(),
            CouponCode = coupon is not null && discount > 0 ? coupon.Code : "",
            PaymentStatus = paymentStatus,
            PaymentReference = paymentReference,
            PaymentMethod = request.PaymentMethod ?? "card",
            BillingName = (request.BillingName ?? name).Trim(),
            Subtotal = subtotal,
            Discount = discount,
            Tax = tax,
            Shipping = shipping,
            Total = total,
            ItemCount = itemCount,
            CreatedAt = now,
            DeliveryDate = request.DeliveryDate ?? now.AddDays(5),
            Lines = orderLines
        };

        await repository.SaveOrderGraphAsync(
            order,
            coupon,
            customer,
            request.SendToWarehouse,
            request.Priority,
            request.SaveCard,
            request.PaymentToken,
            request.LastFour,
            request.SendEmail,
            request.SendSms,
            phone,
            ct);

        if (!paymentAuthorized)
            warnings.Add("Payment not yet authorized.");
        if (request.TestOrder)
            warnings.Add("This is a test order.");

        logger.LogInformation("Created order {OrderNumber} (Id={OrderId})", order.OrderNumber, order.Id);

        return new OrderCreationOutcome(
            true,
            null,
            new OrderResponse(
                order.Id,
                order.OrderNumber,
                order.Status,
                order.Currency,
                order.Subtotal,
                order.Discount,
                order.Tax,
                order.Shipping,
                order.Total,
                warnings));
    }

    private static OrderCreationOutcome Fail(Dictionary<string, List<string>> errors) =>
        new(false, errors.ToDictionary(k => k.Key, k => k.Value.ToArray()), null);
}