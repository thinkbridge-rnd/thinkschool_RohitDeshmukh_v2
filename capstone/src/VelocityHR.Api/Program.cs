using VelocityHR.Hiring;
using VelocityHR.Jobs;
using VelocityHR.Notifications;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddJobs().AddHiring().AddNotifications();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapHealthChecks("/health");

app.Run();
