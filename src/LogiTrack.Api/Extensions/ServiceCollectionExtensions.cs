namespace LogiTrack.Api.Extensions;
using System.Text;
using System.Threading.RateLimiting;
using Asp.Versioning;
using FluentValidation;
using LogiTrack.Api.Filters;
using LogiTrack.Api.Options;
using LogiTrack.Infrastructure.Options;
using LogiTrack.Api.Services;
using LogiTrack.Application.Behaviors;
using LogiTrack.Application.Contracts;
using LogiTrack.Application.Features.Webhooks;
using LogiTrack.Application.Features.Tenants;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Mapster;
using MapsterMapper;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddOptionsConfig(configuration);
        services.AddControllers().AddJsonOptions(o =>
        {
            o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
            o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
            o.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
        });
        services.AddProblemDetails();
        services.AddApiVersioning(o => { o.DefaultApiVersion = new ApiVersion(1, 0); o.AssumeDefaultVersionWhenUnspecified = true; o.ReportApiVersions = true; o.ApiVersionReader = new UrlSegmentApiVersionReader(); })
            .AddApiExplorer(o => { o.GroupNameFormat = "'v'VVV"; o.SubstituteApiVersionInUrl = true; });
        services.AddAuth(configuration);
        services.AddSwagger();
        services.AddRateLimiting(configuration);
        services.AddHealthChecks();
        services.AddCorsConfig(configuration);
        services.AddAppServices();
        services.AddScoped<ICurrentUser, CurrentUserService>();
        services.AddScoped<ICurrentTenant, CurrentTenantService>();
        services.AddScoped<IWebhookPublisher, LogiTrack.Infrastructure.Webhooks.WebhookPublisher>();
        services.AddScoped<ITenantRepository, TenantRepositoryImpl>();
        return services;
    }

    private static IServiceCollection AddOptionsConfig(this IServiceCollection s, IConfiguration c)
    {
        s.AddOptions<JwtOptions>().Bind(c.GetSection(JwtOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        s.AddOptions<DatabaseOptions>().Bind(c.GetSection(DatabaseOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        s.AddOptions<RedisOptions>().Bind(c.GetSection(RedisOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        s.AddOptions<HangfireOptions>().Bind(c.GetSection(HangfireOptions.SectionName));
        s.AddOptions<CorsOptions>().Bind(c.GetSection(CorsOptions.SectionName));
        return s;
    }

    private static IServiceCollection AddAuth(this IServiceCollection s, IConfiguration c)
    {
        var jwt = c.GetSection(JwtOptions.SectionName).Get<JwtOptions>()!;
        s.AddAuthentication(o => { o.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme; o.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme; })
            .AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true, ValidateIssuerSigningKey = true,
                ValidIssuer = jwt.Issuer, ValidAudience = jwt.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),
                ClockSkew = TimeSpan.FromSeconds(30)
            });
        s.AddAuthorization(o =>
        {
            o.AddPolicy("PlatformAdmin", p => p.RequireRole("PlatformAdmin"));
            o.AddPolicy("TenantAdmin", p => p.RequireRole("TenantAdmin", "PlatformAdmin"));
        });
        return s;
    }

    private static IServiceCollection AddSwagger(this IServiceCollection s)
    {
        s.AddEndpointsApiExplorer();
        s.AddSwaggerGen(o =>
        {
            o.SwaggerDoc("v1", new OpenApiInfo { Title = "LogiTrack API", Version = "v1", Description = "Multi-tenant Logistics SaaS API" });
            o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT", In = ParameterLocation.Header, Name = "Authorization" });
            o.AddSecurityRequirement(new OpenApiSecurityRequirement { { new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }, Array.Empty<string>() } });
            o.OperationFilter<IdempotencyKeyHeaderFilter>();
        });
        return s;
    }

    private static IServiceCollection AddRateLimiting(this IServiceCollection s, IConfiguration c)
    {
        var gl = c.GetValue("RateLimiting:GlobalPermitLimit", 100);
        var al = c.GetValue("RateLimiting:AuthPermitLimit", 10);
        s.AddRateLimiter(o =>
        {
            o.AddFixedWindowLimiter("global", l => { l.Window = TimeSpan.FromSeconds(60); l.PermitLimit = gl; l.QueueLimit = 0; });
            o.AddSlidingWindowLimiter("auth", l => { l.Window = TimeSpan.FromSeconds(60); l.PermitLimit = al; l.SegmentsPerWindow = 4; l.QueueLimit = 0; });
            o.OnRejected = async (ctx, ct) => { ctx.HttpContext.Response.StatusCode = 429; await ctx.HttpContext.Response.WriteAsync("Rate limit exceeded.", ct); };
        });
        return s;
    }

    private static IServiceCollection AddCorsConfig(this IServiceCollection s, IConfiguration c)
    {
        var opts = c.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();
        s.AddCors(o => o.AddPolicy(CorsOptions.PolicyName, p =>
        {
            if (opts.AllowedOrigins.Length == 0) p.SetIsOriginAllowed(origin => new Uri(origin).Host is "localhost" or "127.0.0.1");
            else p.WithOrigins(opts.AllowedOrigins);
            p.WithMethods(opts.AllowedMethods).WithHeaders(opts.AllowedHeaders);
            if (opts.AllowCredentials) p.AllowCredentials();
        }));
        return s;
    }

    private static IServiceCollection AddAppServices(this IServiceCollection s)
    {
        var asm = typeof(LogiTrack.Application.AssemblyReference).Assembly;
        s.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(asm);
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ConcurrencyRetryBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
        });
        s.AddValidatorsFromAssembly(asm, lifetime: ServiceLifetime.Scoped);
        var config = TypeAdapterConfig.GlobalSettings;
        s.AddSingleton(config);
        s.AddScoped<IMapper, ServiceMapper>();
        return s;
    }
}

internal sealed class TenantRepositoryImpl : ITenantRepository
{
    private readonly LogiTrack.Infrastructure.Persistence.LogiTrackDbContext _db;
    public TenantRepositoryImpl(LogiTrack.Infrastructure.Persistence.LogiTrackDbContext db) => _db = db;
    public async Task<Domain.Tenants.Tenant?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(_db.Tenants, t => t.Id == id, ct);
    public async Task<Domain.Tenants.Tenant?> GetByIdentifierAsync(string identifier, CancellationToken ct = default) => await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(_db.Tenants, t => t.Identifier == identifier, ct);
    public async Task AddAsync(Domain.Tenants.Tenant t, CancellationToken ct = default) => await _db.Tenants.AddAsync(t, ct);
    public void Update(Domain.Tenants.Tenant t) => _db.Tenants.Update(t);
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
