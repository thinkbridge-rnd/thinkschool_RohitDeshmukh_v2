using Microsoft.Extensions.DependencyInjection;

namespace VelocityHR.Jobs;

/// <summary>HR adds and closes jobs, everyone can see the open ones. Built on Day 29.</summary>
public static class JobsModule
{
    public static IServiceCollection AddJobs(this IServiceCollection services) => services;
}
