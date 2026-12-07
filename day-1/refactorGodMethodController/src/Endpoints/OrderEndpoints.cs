using Microsoft.AspNetCore.Http.HttpResults;
using RefactorGodMethodController.Services;

namespace RefactorGodMethodController.Endpoints;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/orders", async Task<IResult> (
            CreateOrderRequest request,
            IOrderService orderService,
            CancellationToken ct) =>
        {
            var outcome = await orderService.CreateOrderAsync(request, ct);
            if (!outcome.IsValid || outcome.Order is null)
            {
                return Results.ValidationProblem(
                    outcome.ValidationErrors ?? new Dictionary<string, string[]>
                    {
                        ["Order"] = ["Order request could not be processed."]
                    });
            }

            return Results.Created($"/api/orders/{outcome.Order.OrderId}", outcome.Order);
        });

        return app;
    }
}