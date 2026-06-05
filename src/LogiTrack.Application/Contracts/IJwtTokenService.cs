namespace LogiTrack.Application.Contracts;
using LogiTrack.Domain.Identity;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) GenerateAccessToken(User user, IList<string> roles, IList<string> permissions, string tenantPlan = "Free");
}

public interface IRefreshTokenService
{
    Task<string> CreateAsync(Guid userId, CancellationToken ct = default);
    Task<Guid?> ValidateAndRevokeAsync(string token, CancellationToken ct = default);
    Task RevokeAllAsync(Guid userId, CancellationToken ct = default);
}

public interface IUserRepository
{
    Task<Domain.Identity.User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Domain.Identity.User?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task AddAsync(Domain.Identity.User user, CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IOrderRepository : SharedKernel.Abstractions.IRepository<Domain.Orders.Order>
{
    Task<Domain.Orders.Order?> GetByIdWithItemsAsync(Guid id, CancellationToken ct = default);
    Task<Domain.Orders.Order?> GetByOrderNumberAsync(string orderNumber, CancellationToken ct = default);
    Task<Domain.Orders.Order?> GetByIdempotencyKeyAsync(string key, CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IStockRepository
{
    Task<List<Domain.Inventory.StockItem>> GetByProductIdsAsync(IList<Guid> productIds, Guid tenantId, CancellationToken ct = default);
    void Update(Domain.Inventory.StockItem item);
}

public interface IStockItemRepository
{
    Task<Domain.Inventory.StockItem?> GetByProductAndWarehouseAsync(Guid productId, Guid warehouseId, Guid tenantId, CancellationToken ct = default);
    Task AddAsync(Domain.Inventory.StockItem item, CancellationToken ct = default);
    void Update(Domain.Inventory.StockItem item);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface ICustomerRepository
{
    Task<Domain.Customers.Customer?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Domain.Customers.Customer?> GetByCodeAsync(string code, Guid tenantId, CancellationToken ct = default);
    Task AddAsync(Domain.Customers.Customer customer, CancellationToken ct = default);
    void Update(Domain.Customers.Customer customer);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IProductRepository
{
    Task<Dictionary<Guid, Domain.Inventory.Product>> GetByIdsAsync(IList<Guid> ids, Guid tenantId, CancellationToken ct = default);
    Task AddAsync(Domain.Inventory.Product product, CancellationToken ct = default);
    void Update(Domain.Inventory.Product product);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IInvoiceRepository
{
    Task<Domain.Billing.Invoice?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Domain.Billing.Invoice?> GetByOrderIdAsync(Guid orderId, CancellationToken ct = default);
    Task AddAsync(Domain.Billing.Invoice invoice, CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IShipmentRepository
{
    Task<Domain.Shipments.Shipment?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Domain.Shipments.Shipment?> GetByOrderIdAsync(Guid orderId, CancellationToken ct = default);
    Task AddAsync(Domain.Shipments.Shipment shipment, CancellationToken ct = default);
    void Update(Domain.Shipments.Shipment shipment);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IOrderNumberGenerator { Task<string> GenerateAsync(Guid tenantId, CancellationToken ct = default); }
public interface IInvoiceNumberGenerator { Task<string> GenerateAsync(Guid tenantId, CancellationToken ct = default); }
