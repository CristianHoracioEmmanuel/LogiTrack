namespace LogiTrack.Infrastructure.Persistence;
using LogiTrack.Application.Contracts;
using LogiTrack.Domain.Billing;
using LogiTrack.Domain.Customers;
using LogiTrack.Domain.Identity;
using LogiTrack.Domain.Inventory;
using LogiTrack.Domain.Orders;
using LogiTrack.Domain.Shipments;
using LogiTrack.Domain.Tenants;
using LogiTrack.Infrastructure.Persistence.Interceptors;
using LogiTrack.Infrastructure.Persistence.Outbox;
using LogiTrack.SharedKernel.Abstractions;
using MediatR;
using Microsoft.EntityFrameworkCore;

public sealed class LogiTrackDbContext : DbContext, IUnitOfWork, IQueryDbContext
{
    private readonly IPublisher _publisher;
    private Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? _currentTransaction;

    public LogiTrackDbContext(DbContextOptions<LogiTrackDbContext> options, IPublisher publisher) : base(options)
        => _publisher = publisher;

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<StockItem> StockItems => Set<StockItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LogiTrackDbContext).Assembly);
        modelBuilder.Entity<Customer>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<User>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<Order>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<Product>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<Invoice>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<Shipment>().HasQueryFilter(e => !e.IsDeleted);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await StoreOutboxMessagesAsync(cancellationToken);
        return await base.SaveChangesAsync(cancellationToken);
    }

    private async Task StoreOutboxMessagesAsync(CancellationToken ct)
    {
        var aggregates = ChangeTracker.Entries<IAggregateRoot>().Where(e => e.Entity.DomainEvents.Count != 0).Select(e => e.Entity).ToList();
        if (!aggregates.Any()) return;
        var messages = aggregates.SelectMany(a => a.DomainEvents).Select(de => new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = de.GetType().AssemblyQualifiedName!,
            Content = System.Text.Json.JsonSerializer.Serialize(de, de.GetType()),
            CreatedAt = DateTime.UtcNow
        }).ToList();
        await OutboxMessages.AddRangeAsync(messages, ct);
        aggregates.ForEach(a => a.ClearDomainEvents());
    }

    public async Task BeginTransactionAsync(CancellationToken ct = default) => _currentTransaction = await Database.BeginTransactionAsync(ct);
    public async Task CommitTransactionAsync(CancellationToken ct = default) { if (_currentTransaction is not null) { await _currentTransaction.CommitAsync(ct); await _currentTransaction.DisposeAsync(); _currentTransaction = null; } }
    public async Task RollbackTransactionAsync(CancellationToken ct = default) { if (_currentTransaction is not null) { await _currentTransaction.RollbackAsync(ct); await _currentTransaction.DisposeAsync(); _currentTransaction = null; } }
}
