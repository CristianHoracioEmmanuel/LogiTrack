namespace LogiTrack.Application.Behaviors;
using LogiTrack.SharedKernel.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;

public interface ITransactional { }

public sealed class TransactionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<TransactionBehavior<TRequest, TResponse>> _logger;
    public TransactionBehavior(IUnitOfWork uow, ILogger<TransactionBehavior<TRequest, TResponse>> logger)
    { _uow = uow; _logger = logger; }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (request is not ITransactional) return await next();
        var name = typeof(TRequest).Name;
        try
        {
            await _uow.BeginTransactionAsync(ct);
            var response = await next();
            await _uow.CommitTransactionAsync(ct);
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Transaction rolled back for {RequestName}", name);
            await _uow.RollbackTransactionAsync(ct);
            throw;
        }
    }
}
