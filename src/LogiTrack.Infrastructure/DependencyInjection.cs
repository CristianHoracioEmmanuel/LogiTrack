namespace LogiTrack.Infrastructure;
using Hangfire;
using Hangfire.PostgreSql;
using LogiTrack.Application.Contracts;
using LogiTrack.Infrastructure.BackgroundJobs;
using LogiTrack.SharedKernel.Abstractions;
using LogiTrack.Infrastructure.Caching;
using LogiTrack.Infrastructure.Identity;
using LogiTrack.Infrastructure.Persistence;
using LogiTrack.Infrastructure.Persistence.Interceptors;
using LogiTrack.Infrastructure.Persistence.Outbox;
using LogiTrack.Infrastructure.Persistence.Repositories;
using LogiTrack.Infrastructure.Persistence.Seeding;
using LogiTrack.Infrastructure.Services;
using LogiTrack.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPersistenceServices(configuration)
                .AddCachingServices(configuration)
                .AddIdentityInfra()
                .AddJobServices(configuration)
                .AddExternalServices();
        services.AddScoped<IDateTimeProvider, DateTimeProvider>();
        return services;
    }

    private static IServiceCollection AddPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        var dbOptions = configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>()!;
        services.AddScoped<AuditInterceptor>();
        services.AddScoped<SoftDeleteInterceptor>();
        services.AddDbContext<LogiTrackDbContext>((sp, opts) =>
        {
            opts.UseNpgsql(dbOptions.ConnectionString, npgsql =>
            {
                npgsql.EnableRetryOnFailure(dbOptions.MaxRetryCount, TimeSpan.FromSeconds(dbOptions.MaxRetryDelaySeconds), null);
                npgsql.CommandTimeout(dbOptions.CommandTimeout);
            });
            if (dbOptions.EnableDetailedErrors) opts.EnableDetailedErrors();
            if (dbOptions.EnableSensitiveDataLogging) opts.EnableSensitiveDataLogging();
            opts.AddInterceptors(sp.GetRequiredService<AuditInterceptor>(), sp.GetRequiredService<SoftDeleteInterceptor>());
        });
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<LogiTrackDbContext>());
        services.AddScoped<IQueryDbContext>(sp => sp.GetRequiredService<LogiTrackDbContext>());
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IStockRepository, StockRepository>();
        services.AddScoped<IStockItemRepository, StockItemRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IShipmentRepository, ShipmentRepository>();
        services.AddScoped<IOrderNumberGenerator, OrderNumberGenerator>();
        services.AddScoped<IInvoiceNumberGenerator, InvoiceNumberGenerator>();
        services.AddScoped<DatabaseSeeder>();
        return services;
    }

    private static IServiceCollection AddCachingServices(this IServiceCollection services, IConfiguration configuration)
    {
        var redisOptions = configuration.GetSection(RedisOptions.SectionName).Get<RedisOptions>()!;
        var redisConn = redisOptions.ConnectionString.Contains("abortConnect=") ? redisOptions.ConnectionString : $"{redisOptions.ConnectionString},abortConnect=false";
        services.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect(redisConn));
        services.AddStackExchangeRedisCache(opts => { opts.Configuration = redisOptions.ConnectionString; opts.InstanceName = redisOptions.InstanceName; });
        services.AddScoped<ICacheService, RedisCacheService>();
        return services;
    }

    private static IServiceCollection AddIdentityInfra(this IServiceCollection services)
    {
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        return services;
    }

    private static IServiceCollection AddJobServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connStr = configuration["Database:ConnectionString"]!;
        var usePg = false;
        try
        {
            using var testConn = new Npgsql.NpgsqlConnection(connStr);
            testConn.Open();
            testConn.Close();
            usePg = true;
        }
        catch { }
        if (usePg)
        {
            services.AddHangfire(config => config.SetDataCompatibilityLevel(CompatibilityLevel.Version_180).UseSimpleAssemblyNameTypeSerializer().UseRecommendedSerializerSettings().UsePostgreSqlStorage(opts => opts.UseNpgsqlConnection(connStr)));
            services.AddHangfireServer(opts =>
            {
                var hOpts = configuration.GetSection(HangfireOptions.SectionName).Get<HangfireOptions>() ?? new HangfireOptions();
                opts.WorkerCount = hOpts.WorkerCount;
            });
        }
        else
        {
            services.AddHangfire(config => config.SetDataCompatibilityLevel(CompatibilityLevel.Version_180).UseSimpleAssemblyNameTypeSerializer().UseRecommendedSerializerSettings().UseInMemoryStorage());
            services.AddHangfireServer();
        }
        services.AddScoped<OutboxProcessorJob>();
        services.AddScoped<StockAlertJob>();
        services.AddScoped<InvoiceReminderJob>();
        return services;
    }

    private static IServiceCollection AddExternalServices(this IServiceCollection services)
    {
        services.AddScoped<IEmailService, SmtpEmailService>();
        services.AddScoped<IFeatureFlagService, FeatureFlagService>();
        services.AddHttpClient("webhooks", c => { c.Timeout = TimeSpan.FromSeconds(15); c.DefaultRequestHeaders.Add("Accept", "application/json"); });
        return services;
    }
}
