namespace LogiTrack.Api.Middleware;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using LogiTrack.SharedKernel.Exceptions;
using FluentValidation;
using FluentValException = FluentValidation.ValidationException;

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger, IHostEnvironment environment)
    { _next = next; _logger = logger; _environment = environment; }

    public async Task InvokeAsync(HttpContext context)
    {
        try { await _next(context); }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation("Request cancelled by client: {Path}", context.Request.Path);
            if (!context.Response.HasStarted) context.Response.StatusCode = 499;
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException ex)
        {
            await HandleConcurrencyAsync(context, ex);
        }
        catch (Exception ex) { await HandleExceptionAsync(context, ex); }
    }

    private async Task HandleConcurrencyAsync(HttpContext context, Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException ex)
    {
        var correlationId = context.TraceIdentifier;
        _logger.LogWarning(ex, "Concurrency conflict for {Path}", context.Request.Path);
        var problem = CreateProblemDetails(StatusCodes.Status409Conflict, "Concurrency Conflict",
            "The resource was modified by another request. Please reload and retry.", "Concurrency.Conflict", correlationId);
        context.Response.StatusCode = 409;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var correlationId = context.TraceIdentifier;
        var problem = exception switch
        {
            FluentValException fv => HandleFluentValidation(fv, correlationId),
            NotFoundException nf => CreateProblemDetails(404, "Not Found", nf.Message, nf.Code, correlationId),
            ConflictException cf => CreateProblemDetails(409, "Conflict", cf.Message, cf.Code, correlationId),
            ForbiddenException fb => CreateProblemDetails(403, "Forbidden", fb.Message, fb.Code, correlationId),
            DomainException de => CreateProblemDetails(422, "Business Rule Violation", de.Message, de.Code, correlationId),
            _ => HandleUnexpected(exception, correlationId)
        };
        LogException(exception, correlationId, context);
        if (context.Response.HasStarted) return;
        context.Response.StatusCode = problem.Status ?? 500;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
    }

    private static ProblemDetails HandleFluentValidation(FluentValException ex, string correlationId)
    {
        var errors = ex.Errors.GroupBy(e => e.PropertyName).ToDictionary(g => ToCamelCase(g.Key), g => g.Select(e => e.ErrorMessage).ToArray());
        var p = new ValidationProblemDetails(errors) { Status = 422, Title = "Validation Failed", Detail = "One or more validation errors occurred." };
        p.Extensions["correlationId"] = correlationId;
        p.Extensions["errorCode"] = "Validation.Failed";
        return p;
    }

    private ProblemDetails HandleUnexpected(Exception ex, string correlationId)
    {
        var detail = _environment.IsDevelopment() ? ex.ToString() : $"An unexpected error occurred. Reference ID: {correlationId}";
        return CreateProblemDetails(500, "Internal Server Error", detail, "Internal.UnexpectedError", correlationId);
    }

    private static ProblemDetails CreateProblemDetails(int status, string title, string detail, string errorCode, string correlationId)
    {
        var p = new ProblemDetails { Status = status, Title = title, Detail = detail };
        p.Extensions["correlationId"] = correlationId;
        p.Extensions["errorCode"] = errorCode;
        return p;
    }

    private void LogException(Exception ex, string correlationId, HttpContext context)
    {
        using var scope = _logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId });
        if (ex is DomainException or FluentValException)
            _logger.LogWarning(ex, "Domain exception: {Message}", ex.Message);
        else
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
    }

    private static string ToCamelCase(string value) => string.IsNullOrEmpty(value) ? value : char.ToLowerInvariant(value[0]) + value[1..];
}
