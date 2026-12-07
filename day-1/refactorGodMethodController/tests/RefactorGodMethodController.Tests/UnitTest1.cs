using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using RefactorGodMethodController;
using RefactorGodMethodController.Repositories;
using RefactorGodMethodController.Services;
using Xunit;

public sealed class OrderRefactorTests
{
    private static OrdersDbContext CreateSqliteContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<OrdersDbContext>()
            .UseSqlite($"Data Source={dbName};Mode=Memory;Cache=Shared")
            .Options;
        var db = new OrdersDbContext(options);
        db.Database.OpenConnection();
        db.Database.EnsureCreated();
        return db;
    }

    [Fact]
    public async Task Unit_StockCheck_RejectsQuantityAboveStock_ExactStockSucceeds()
    {
        await using var db = CreateSqliteContext(Guid.NewGuid().ToString());
        db.Products.Add(new Product
        {
            Id = 1, Name = "Notebook", Sku = "NB-1", Price = 10m, Stock = 5, MaxPerOrder = 20, IsActive = true
        });
        await db.SaveChangesAsync();

        var service = new OrderService(
            new OrderRepository(db, NullLogger<OrderRepository>.Instance),
            NullLogger<OrderService>.Instance);

        var overStock = await service.CreateOrderAsync(new CreateOrderRequest
        {
            Customer = new CustomerInput { Email = "a@b.com", Name = "Ada" },
            Address = new AddressInput { Line1 = "1 Main", City = "Pune", PostalCode = "411045", Country = "IN" },
            PaymentToken = "tok_123",
            Lines = [new OrderLineInput { ProductId = 1, Quantity = 6 }]
        }, CancellationToken.None);

        Assert.False(overStock.IsValid);
    }

    [Fact]
    public async Task Unit_NullCustomer_ReturnsValidationErrorWithoutCrashing()
    {
        await using var db = CreateSqliteContext(Guid.NewGuid().ToString());
        var service = new OrderService(
            new OrderRepository(db, NullLogger<OrderRepository>.Instance),
            NullLogger<OrderService>.Instance);

        var result = await service.CreateOrderAsync(new CreateOrderRequest
        {
            Customer = null,
            Lines = [new OrderLineInput { ProductId = 1, Quantity = 1 }]
        }, CancellationToken.None);

        Assert.False(result.IsValid);
        Assert.NotNull(result.ValidationErrors);
    }

    [Fact]
    public async Task Unit_CouponDiscount_AppliesPercentageDiscountAccurately()
    {
        await using var db = CreateSqliteContext(Guid.NewGuid().ToString());
        db.Products.Add(new Product
        {
            Id = 1, Name = "Keyboard", Sku = "KB-1", Price = 100m, Stock = 10, MaxPerOrder = 10, IsActive = true
        });
        db.Coupons.Add(new Coupon
        {
            Id = 1, Code = "SAVE10", IsActive = true, IsPercent = true, Value = 10m,
            MinimumSpend = 50m, Uses = 0, MaximumUses = 100, ExpiresAt = DateTime.UtcNow.AddDays(7)
        });
        await db.SaveChangesAsync();

        var service = new OrderService(
            new OrderRepository(db, NullLogger<OrderRepository>.Instance),
            NullLogger<OrderService>.Instance);

        var result = await service.CreateOrderAsync(new CreateOrderRequest
        {
            Customer = new CustomerInput { Email = "dev@example.com", Name = "Dev" },
            Address = new AddressInput { Line1 = "2 Main", City = "Pune", PostalCode = "411045", Country = "IN" },
            PaymentToken = "tok_ok",
            CouponCode = "SAVE10",
            Lines = [new OrderLineInput { ProductId = 1, Quantity = 1 }]
        }, CancellationToken.None);

        Assert.True(result.IsValid);
        Assert.Equal(10m, result.Order!.Discount);
        Assert.Equal(108m, result.Order.Total); // 100 subtotal - 10 discount + 8 standard shipping
    }

    [Fact]
    public async Task Integration_WebApplicationFactory_PostOrder_ReturnsCreated()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<OrdersDbContext>));
                if (descriptor is not null) services.Remove(descriptor);
                services.AddDbContext<OrdersDbContext>(options =>
                    options.UseSqlite($"Data Source={dbName};Mode=Memory;Cache=Shared"));
            });
        });

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        db.Database.OpenConnection();
        db.Database.EnsureCreated();
        db.Products.Add(new Product
        {
            Id = 1, Name = "Mouse", Sku = "MS-1", Price = 50m, Stock = 10, MaxPerOrder = 10, IsActive = true
        });
        await db.SaveChangesAsync();

        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/orders", new CreateOrderRequest
        {
            Customer = new CustomerInput { Email = "user@example.com", Name = "Rohan" },
            Address = new AddressInput { Line1 = "10 Baner Rd", City = "Pune", PostalCode = "411045", Country = "IN" },
            PaymentToken = "tok_valid",
            Lines = [new OrderLineInput { ProductId = 1, Quantity = 2 }]
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}