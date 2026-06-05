namespace LogiTrack.Infrastructure.Persistence.Repositories;
using LogiTrack.Application.Contracts;
using LogiTrack.Domain.Billing;
using LogiTrack.Domain.Customers;
using LogiTrack.Domain.Identity;
using LogiTrack.Domain.Inventory;
using LogiTrack.Domain.Orders;
using LogiTrack.Domain.Shipments;
using Microsoft.EntityFrameworkCore;

public sealed class OrderRepository : IOrderRepository
{
    private readonly LogiTrackDbContext _db;
    public OrderRepository(LogiTrackDbContext db) => _db = db;
    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default) => await _db.Orders.FindAsync([id], ct);
    public async Task<Order?> GetByIdWithItemsAsync(Guid id, CancellationToken ct = default) => await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id, ct);
    public async Task<Order?> GetByOrderNumberAsync(string n, CancellationToken ct = default) => await _db.Orders.FirstOrDefaultAsync(o => o.OrderNumber == n, ct);
    public async Task<Order?> GetByIdempotencyKeyAsync(string k, CancellationToken ct = default) => await _db.Orders.FirstOrDefaultAsync(o => o.IdempotencyKey == k, ct);
    public async Task AddAsync(Order o, CancellationToken ct = default) => await _db.Orders.AddAsync(o, ct);
    public void Update(Order o) => _db.Orders.Update(o);
    public void Remove(Order o) => _db.Orders.Remove(o);
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

public sealed class StockRepository : IStockRepository
{
    private readonly LogiTrackDbContext _db;
    public StockRepository(LogiTrackDbContext db) => _db = db;
    public async Task<List<StockItem>> GetByProductIdsAsync(IList<Guid> ids, Guid tenantId, CancellationToken ct = default) => await _db.StockItems.Include(s => s.Reservations).Where(s => ids.Contains(s.ProductId) && s.TenantId == tenantId).ToListAsync(ct);
    public void Update(StockItem item) => _db.StockItems.Update(item);
}

public sealed class StockItemRepository : IStockItemRepository
{
    private readonly LogiTrackDbContext _db;
    public StockItemRepository(LogiTrackDbContext db) => _db = db;
    public async Task<StockItem?> GetByProductAndWarehouseAsync(Guid pid, Guid wid, Guid tid, CancellationToken ct = default) => await _db.StockItems.FirstOrDefaultAsync(s => s.ProductId == pid && s.WarehouseId == wid && s.TenantId == tid, ct);
    public async Task AddAsync(StockItem item, CancellationToken ct = default) => await _db.StockItems.AddAsync(item, ct);
    public void Update(StockItem item) => _db.StockItems.Update(item);
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

public sealed class CustomerRepository : ICustomerRepository
{
    private readonly LogiTrackDbContext _db;
    public CustomerRepository(LogiTrackDbContext db) => _db = db;
    public async Task<Customer?> GetByIdAsync(Guid id, CancellationToken ct = default) => await _db.Customers.FindAsync([id], ct);
    public async Task<Customer?> GetByCodeAsync(string code, Guid tid, CancellationToken ct = default) => await _db.Customers.FirstOrDefaultAsync(c => c.Code == code && c.TenantId == tid, ct);
    public async Task AddAsync(Customer c, CancellationToken ct = default) => await _db.Customers.AddAsync(c, ct);
    public void Update(Customer c) => _db.Customers.Update(c);
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

public sealed class ProductRepository : IProductRepository
{
    private readonly LogiTrackDbContext _db;
    public ProductRepository(LogiTrackDbContext db) => _db = db;
    public async Task<Dictionary<Guid, Product>> GetByIdsAsync(IList<Guid> ids, Guid tid, CancellationToken ct = default) => await _db.Products.Where(p => ids.Contains(p.Id) && p.TenantId == tid).ToDictionaryAsync(p => p.Id, ct);
    public async Task AddAsync(Product p, CancellationToken ct = default) => await _db.Products.AddAsync(p, ct);
    public void Update(Product p) => _db.Products.Update(p);
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

public sealed class InvoiceRepository : IInvoiceRepository
{
    private readonly LogiTrackDbContext _db;
    public InvoiceRepository(LogiTrackDbContext db) => _db = db;
    public async Task<Invoice?> GetByIdAsync(Guid id, CancellationToken ct = default) => await _db.Invoices.Include(i => i.Items).FirstOrDefaultAsync(i => i.Id == id, ct);
    public async Task<Invoice?> GetByOrderIdAsync(Guid oid, CancellationToken ct = default) => await _db.Invoices.Include(i => i.Items).FirstOrDefaultAsync(i => i.OrderId == oid, ct);
    public async Task AddAsync(Invoice i, CancellationToken ct = default) => await _db.Invoices.AddAsync(i, ct);
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

public sealed class ShipmentRepository : IShipmentRepository
{
    private readonly LogiTrackDbContext _db;
    public ShipmentRepository(LogiTrackDbContext db) => _db = db;
    public async Task<Shipment?> GetByIdAsync(Guid id, CancellationToken ct = default) => await _db.Shipments.Include(s => s.TrackingEvents).FirstOrDefaultAsync(s => s.Id == id, ct);
    public async Task<Shipment?> GetByOrderIdAsync(Guid oid, CancellationToken ct = default) => await _db.Shipments.Include(s => s.TrackingEvents).FirstOrDefaultAsync(s => s.OrderId == oid, ct);
    public async Task AddAsync(Shipment s, CancellationToken ct = default) => await _db.Shipments.AddAsync(s, ct);
    public void Update(Shipment s) => _db.Shipments.Update(s);
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

public sealed class UserRepository : IUserRepository
{
    private readonly LogiTrackDbContext _db;
    public UserRepository(LogiTrackDbContext db) => _db = db;
    public async Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) => await _db.Users.Include(u => u.Roles).ThenInclude(r => r.Permissions).FirstOrDefaultAsync(u => u.Id == id, ct);
    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) => await _db.Users.Include(u => u.Roles).ThenInclude(r => r.Permissions).FirstOrDefaultAsync(u => u.Email == email.ToLower(), ct);
    public async Task AddAsync(User u, CancellationToken ct = default) => await _db.Users.AddAsync(u, ct);
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

public sealed class OrderNumberGenerator : IOrderNumberGenerator
{
    private readonly LogiTrackDbContext _db;
    public OrderNumberGenerator(LogiTrackDbContext db) => _db = db;
    public async Task<string> GenerateAsync(Guid tenantId, CancellationToken ct = default)
    {
        var v = await _db.Database.SqlQuery<long>($"SELECT nextval('order_number_seq') AS \"Value\"").FirstAsync(ct);
        return $"ORD-{DateTime.UtcNow:yyyy}-{v:D6}";
    }
}

public sealed class InvoiceNumberGenerator : IInvoiceNumberGenerator
{
    private readonly LogiTrackDbContext _db;
    public InvoiceNumberGenerator(LogiTrackDbContext db) => _db = db;
    public async Task<string> GenerateAsync(Guid tenantId, CancellationToken ct = default)
    {
        var v = await _db.Database.SqlQuery<long>($"SELECT nextval('invoice_number_seq') AS \"Value\"").FirstAsync(ct);
        return $"INV-{DateTime.UtcNow:yyyy}-{v:D6}";
    }
}
