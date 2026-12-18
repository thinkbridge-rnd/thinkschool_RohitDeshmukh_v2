using Microsoft.EntityFrameworkCore;
using QuotesApi.Application;
using QuotesApi.Application.Collections.Commands;
using QuotesApi.Application.Collections.Queries;
using QuotesApi.Data;
using QuotesApi.Infrastructure.Options;
using QuotesApi.Infrastructure.Auth;
using QuotesApi.Infrastructure.Http;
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
        // Database:Provider picks the engine. SQL Server is the default (Docker: see README); SQLite stays available
        // as the zero-install fallback (Database:Provider=Sqlite). CI runs the integration tests on SQL Server.
        var provider = configuration["Database:Provider"] ?? DatabaseProviders.SqlServer;
        var connectionString = provider == DatabaseProviders.SqlServer
            ? DatabaseProviders.SqlServerConnectionString(configuration)
            : configuration.GetConnectionString("DefaultConnection") ?? "Data Source=quotes.db";

        services.AddDbContext<QuotesDbContext>(options =>
        {
            switch (provider)
            {
                case DatabaseProviders.Sqlite:
                    options.UseSqlite(connectionString);
                    break;
                case DatabaseProviders.SqlServer:
                    // SQL Server has its own migrations, kept in a separate assembly so the two sets never mix.
                    DatabaseProviders.RegisterMigrationsAssemblyResolver();
                    options.UseSqlServer(connectionString, sql =>
                        sql.MigrationsAssembly(DatabaseProviders.SqlServerMigrationsAssembly));
                    break;
                default:
                    throw new InvalidOperationException(
                        $"Unknown Database:Provider '{provider}'. Use '{DatabaseProviders.SqlServer}' or '{DatabaseProviders.Sqlite}'.");
            }
        });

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
        // CQRS-lite: one handler per use case. Command side changes state, query side only reads.
        // MediatR finds every IRequestHandler in this assembly. A pipeline behavior wraps EVERY request (cross-cutting code
        // written once instead of in each handler).
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<AddQuoteToCollectionCommand>();
            cfg.AddOpenBehavior(typeof(RequestTimingBehavior<,>));
        });

        // Transient: stateless and cheap, a new instance every time it is resolved.
        services.AddTransient<QuoteInputValidator>();

        // Singleton: stateless and thread-safe, one instance for the app's lifetime.
        services.AddSingleton<IClock, SystemClock>();

        services.AddExceptionHandler<DomainExceptionHandler>();
        services.AddProblemDetails();

        return services;
    }
}
