namespace LogiTrack.Api.Extensions;
using LogiTrack.Api.Middleware;
using LogiTrack.Api.Options;
using LogiTrack.Infrastructure.Persistence;
using LogiTrack.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Serilog;

public static class WebApplicationExtensions
{
    public static WebApplication ConfigurePipeline(this WebApplication app)
    {
        app.UseMiddleware<GlobalExceptionMiddleware>();
        app.UseMiddleware<RequestContextMiddleware>();
        if (!app.Environment.IsProduction())
        {
            app.UseSwagger();
            app.UseSwaggerUI(o => o.SwaggerEndpoint("/swagger/v1/swagger.json", "LogiTrack API v1"));
        }
        app.UseRouting();
        app.UseCors(CorsOptions.PolicyName);
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseMiddleware<TenantMiddleware>();
        app.UseAuthorization();
        app.UseSerilogRequestLogging();
        app.MapHealthChecks("/health/live");
        app.MapHealthChecks("/health/ready");
        app.MapHealthChecks("/health");
        app.MapControllers();
        return app;
    }

    public static async Task MigrateAndSeedDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LogiTrackDbContext>();
        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await db.Database.MigrateAsync();
        await seeder.SeedAsync();
    }
}
