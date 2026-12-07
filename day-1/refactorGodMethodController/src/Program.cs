using Microsoft.EntityFrameworkCore;
using RefactorGodMethodController;
using RefactorGodMethodController.Endpoints;
using RefactorGodMethodController.Repositories;
using RefactorGodMethodController.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddDbContext<OrdersDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=orders.db"));
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderService, OrderService>();

var app = builder.Build();
app.UseExceptionHandler();
app.MapOrderEndpoints();
app.Run();

public partial class Program;