using Microsoft.Extensions.DependencyInjection;

namespace VelocityHR.Notifications;

/// <summary>Listens to the events of the Hiring module and sends the emails. Built on Day 30.</summary>
public static class NotificationsModule
{
    public static IServiceCollection AddNotifications(this IServiceCollection services) => services;
}
