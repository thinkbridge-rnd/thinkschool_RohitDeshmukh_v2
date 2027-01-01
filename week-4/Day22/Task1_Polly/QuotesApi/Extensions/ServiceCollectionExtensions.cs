using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using QuotesApi.Application;
using QuotesApi.Data;
// using QuotesApi.Infrastructure.BackgroundJobs;
using QuotesApi.Infrastructure.Caching;
using QuotesApi.Infrastructure.Options;
using QuotesApi.Infrastructure.Auth;
using QuotesApi.Infrastructure.Http;
using QuotesApi.Infrastructure.Messaging;
using QuotesApi.Infrastructure.Observability;
using QuotesApi.Infrastructure.Time;
using QuotesApi.Repositories;

namespace QuotesApi.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Database:Provider picks the engine. appsettings.json sets SqlServer (local Docker SQL Server and Azure SQL in the
        // deployed app); SQLite is only the fallback when nothing is configured. CI runs the integration tests on SQL Server.
        var provider = configuration["Database:Provider"] ?? DatabaseProviders.Sqlite;
        var connectionString = provider == DatabaseProviders.SqlServer
            ? DatabaseProviders.SqlServerConnectionString(configuration)
            : configuration.GetConnectionString("DefaultConnection") ?? "Data Source=quotes.db";

        // Everything asks DI for QuotesDbContext; the provider decides which subclass (and so which migrations) it gets.
        switch (provider)
        {
            case DatabaseProviders.Sqlite:
                services.AddDbContext<QuotesDbContext, SqliteQuotesDbContext>(o => o.UseSqlite(connectionString));
                break;
            case DatabaseProviders.SqlServer:
                services.AddDbContext<QuotesDbContext, SqlServerQuotesDbContext>(o => o.UseSqlServer(connectionString));
                break;
            default:
                throw new InvalidOperationException(
                    $"Unknown Database:Provider '{provider}'. Use '{DatabaseProviders.Sqlite}' or '{DatabaseProviders.SqlServer}'.");
        }

        // Paging limits for GET /api/quotes. Validated at startup (ValidateOnStart) and again whenever a new
        // value is read, which with IOptionsSnapshot means on the first request after appsettings.json changes.
        services.AddOptions<PagingOptions>()
            .Bind(configuration.GetSection(PagingOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(o => o.DefaultPageSize <= o.MaxPageSize,
                "Paging:DefaultPageSize must not be larger than Paging:MaxPageSize.")
            .ValidateOnStart();

        // Scoped: one instance per HTTP request, sharing that request's DbContext.
        services.AddScoped<IQuoteRepository, QuoteRepository>();
        services.AddScoped<ICollectionRepository, CollectionRepository>();
        services.AddScoped<QuoteDeletionService>();
        services.AddScoped<QuoteCreationService>();
        services.AddScoped<CollectionService>();

        // The list of quotes is read far more often than it changes, so it is cached.
        // HybridCache keeps it in memory, and also in Redis when a connection string is set. Redis on this machine:
        //   docker run -d --name redis -p 127.0.0.1:6379:6379 redis:8-alpine
        var redis = configuration["Redis:ConnectionString"];
        if (!string.IsNullOrEmpty(redis))
            services.AddSingleton<IDistributedCache>(provider => new ResilientRedisCache(
                new RedisCache(new RedisCacheOptions { Configuration = redis }),
                provider.GetRequiredService<ILogger<ResilientRedisCache>>()));
        services.AddHybridCache();
        services.AddSingleton<QuoteListCache>();

        // Transient: stateless and cheap, a new instance every time it is resolved.
        services.AddTransient<QuoteInputValidator>();

        // Singleton: stateless and thread-safe, one instance for the app's lifetime.
        services.AddSingleton<IClock, SystemClock>();

        // Singleton: the API and the background worker must share the same queue.
        // services.AddSingleton<QuoteQueue>();
        // services.AddHostedService<QuoteWorker>();

        // Service Bus. One client (one connection) for the whole app, as Microsoft recommends.
        // Azure: set ServiceBus:Namespace, and the app logs in with its own identity (no key).
        // Development: the connection string points to the free emulator on this machine.
        var azureNamespace = configuration["ServiceBus:Namespace"];
        var emulator = configuration["ServiceBus:ConnectionString"];
        if (string.IsNullOrEmpty(azureNamespace) && string.IsNullOrEmpty(emulator))
            throw new InvalidOperationException("Set ServiceBus:Namespace or ServiceBus:ConnectionString.");

        services.AddSingleton(_ => string.IsNullOrEmpty(azureNamespace)
            ? new ServiceBusClient(emulator)
            : new ServiceBusClient(azureNamespace, new DefaultAzureCredential()));
        services.AddSingleton(sp => sp.GetRequiredService<ServiceBusClient>().CreateSender(QuotePublisher.Topic));
        services.AddSingleton<QuotePublisher>();
        services.AddHostedService<OutboxRelay>();
        services.AddHostedService<EmailWorker>();
        services.AddHostedService<AuditWorker>();

        services.AddExceptionHandler<DomainExceptionHandler>();
        services.AddProblemDetails();

        return services;
    }
}
