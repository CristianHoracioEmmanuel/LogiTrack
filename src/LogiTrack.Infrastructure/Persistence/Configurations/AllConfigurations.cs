namespace LogiTrack.Infrastructure.Persistence.Configurations;
using LogiTrack.Domain.Audit;
using LogiTrack.Domain.Billing;
using LogiTrack.Domain.Customers;
using LogiTrack.Domain.FeatureFlags;
using LogiTrack.Domain.Identity;
using LogiTrack.Domain.Inventory;
using LogiTrack.Domain.Orders;
using LogiTrack.Domain.Shipments;
using LogiTrack.Domain.Tenants;
using LogiTrack.Domain.Webhooks;
using LogiTrack.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> b)
    {
        b.ToTable("tenants"); b.HasKey(t => t.Id);
        b.Property(t => t.Name).HasMaxLength(200).IsRequired();
        b.Property(t => t.Identifier).HasMaxLength(60).IsRequired();
        b.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(t => t.Plan).HasConversion<string>().HasMaxLength(20);
        b.Property(t => t.ContactEmail).HasMaxLength(256).IsRequired();
        b.Property(t => t.ContactName).HasMaxLength(200);
        b.Property(t => t.CreatedBy).HasMaxLength(256);
        b.Property(t => t.UpdatedBy).HasMaxLength(256);
        b.Property(t => t.DeletedBy).HasMaxLength(256);
        b.Property(t => t.RowVersion).IsRowVersion();
        b.HasIndex(t => t.Identifier).IsUnique();
        b.HasQueryFilter(t => !t.IsDeleted);
    }
}

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users"); b.HasKey(u => u.Id);
        b.Property(u => u.Email).HasMaxLength(256).IsRequired();
        b.Property(u => u.PasswordHash).HasMaxLength(100).IsRequired();
        b.Property(u => u.FirstName).HasMaxLength(100).IsRequired();
        b.Property(u => u.LastName).HasMaxLength(100);
        b.Property(u => u.CreatedBy).HasMaxLength(256);
        b.Property(u => u.UpdatedBy).HasMaxLength(256);
        b.Property(u => u.DeletedBy).HasMaxLength(256);
        b.Property(u => u.RowVersion).IsRowVersion();
        b.HasMany(u => u.Roles).WithMany().UsingEntity("user_roles");
        b.HasIndex(u => u.Email).IsUnique();
        b.HasIndex(u => u.TenantId);
        b.HasQueryFilter(u => !u.IsDeleted);
    }
}

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.ToTable("roles"); b.HasKey(r => r.Id);
        b.Property(r => r.Name).HasMaxLength(100).IsRequired();
        b.Property(r => r.Description).HasMaxLength(300);
        b.HasMany(r => r.Permissions).WithMany().UsingEntity("role_permissions");
        b.HasIndex(r => new { r.TenantId, r.Name }).IsUnique();
    }
}

public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> b)
    {
        b.ToTable("permissions"); b.HasKey(p => p.Id);
        b.Property(p => p.Code).HasMaxLength(100).IsRequired();
        b.Property(p => p.Description).HasMaxLength(300).IsRequired();
        b.Property(p => p.Module).HasMaxLength(50).IsRequired();
        b.HasIndex(p => p.Code).IsUnique();
    }
}

public sealed class ApiKeyConfiguration : IEntityTypeConfiguration<ApiKey>
{
    public void Configure(EntityTypeBuilder<ApiKey> b)
    {
        b.ToTable("api_keys"); b.HasKey(k => k.Id);
        b.Property(k => k.Name).HasMaxLength(100).IsRequired();
        b.Property(k => k.KeyPrefix).HasMaxLength(20).IsRequired();
        b.Property(k => k.KeyHash).HasMaxLength(64).IsRequired();
        b.Property(k => k.CreatedBy).HasMaxLength(256);
        b.Property(k => k.UpdatedBy).HasMaxLength(256);
        b.Property(k => k.DeletedBy).HasMaxLength(256);
        b.Property(k => k.Scopes).HasColumnType("jsonb").HasConversion(
            v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
            v => (IReadOnlyList<string>)System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null)!);
        b.HasIndex(k => k.KeyHash).IsUnique();
        b.HasQueryFilter(k => !k.IsDeleted);
    }
}

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.ToTable("customers"); b.HasKey(c => c.Id);
        b.Property(c => c.Code).HasMaxLength(50).IsRequired();
        b.Property(c => c.Name).HasMaxLength(200).IsRequired();
        b.Property(c => c.ContactEmail).HasMaxLength(256).IsRequired();
        b.Property(c => c.ContactPhone).HasMaxLength(50);
        b.Property(c => c.ContactName).HasMaxLength(200);
        b.Property(c => c.TaxId).HasMaxLength(50);
        b.Property(c => c.Notes).HasMaxLength(1000);
        b.Property(c => c.CreatedBy).HasMaxLength(256);
        b.Property(c => c.UpdatedBy).HasMaxLength(256);
        b.Property(c => c.DeletedBy).HasMaxLength(256);
        b.Property(c => c.RowVersion).IsRowVersion();
        b.OwnsOne(c => c.CreditLimit, m => { m.Property(x => x.Amount).HasColumnName("credit_limit_amount").HasPrecision(18,2); m.Property(x => x.Currency).HasColumnName("credit_limit_currency").HasMaxLength(3); });
        b.OwnsOne(c => c.BillingAddress, a => { a.Property(x => x.Street).HasColumnName("billing_street").HasMaxLength(200); a.Property(x => x.City).HasColumnName("billing_city").HasMaxLength(100); a.Property(x => x.State).HasColumnName("billing_state").HasMaxLength(100); a.Property(x => x.PostalCode).HasColumnName("billing_postal").HasMaxLength(20); a.Property(x => x.CountryCode).HasColumnName("billing_country").HasMaxLength(2); });
        b.OwnsOne(c => c.ShippingAddress, a => { a.Property(x => x.Street).HasColumnName("shipping_street").HasMaxLength(200); a.Property(x => x.City).HasColumnName("shipping_city").HasMaxLength(100); a.Property(x => x.State).HasColumnName("shipping_state").HasMaxLength(100); a.Property(x => x.PostalCode).HasColumnName("shipping_postal").HasMaxLength(20); a.Property(x => x.CountryCode).HasColumnName("shipping_country").HasMaxLength(2); });
        b.HasIndex(c => new { c.TenantId, c.Code }).IsUnique();
        b.HasQueryFilter(c => !c.IsDeleted);
    }
}

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.ToTable("products"); b.HasKey(p => p.Id);
        b.Property(p => p.SKU).HasMaxLength(100).IsRequired();
        b.Property(p => p.Name).HasMaxLength(200).IsRequired();
        b.Property(p => p.Description).HasMaxLength(1000);
        b.Property(p => p.Category).HasMaxLength(100);
        b.Property(p => p.Unit).HasMaxLength(20);
        b.Property(p => p.Weight).HasPrecision(10,3);
        b.Property(p => p.CreatedBy).HasMaxLength(256);
        b.Property(p => p.UpdatedBy).HasMaxLength(256);
        b.Property(p => p.DeletedBy).HasMaxLength(256);
        b.OwnsOne(p => p.UnitPrice, m => { m.Property(x => x.Amount).HasColumnName("unit_price").HasPrecision(18,2); m.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3); });
        b.HasIndex(p => new { p.TenantId, p.SKU }).IsUnique();
        b.HasQueryFilter(p => !p.IsDeleted);
    }
}

public sealed class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> b)
    {
        b.ToTable("warehouses"); b.HasKey(w => w.Id);
        b.Property(w => w.Code).HasMaxLength(20).IsRequired();
        b.Property(w => w.Name).HasMaxLength(200).IsRequired();
        b.Property(w => w.CreatedBy).HasMaxLength(256);
        b.Property(w => w.UpdatedBy).HasMaxLength(256);
        b.Property(w => w.DeletedBy).HasMaxLength(256);
        b.OwnsOne(w => w.Address, a => { a.Property(x => x.Street).HasColumnName("street").HasMaxLength(200); a.Property(x => x.City).HasColumnName("city").HasMaxLength(100); a.Property(x => x.State).HasColumnName("state").HasMaxLength(100); a.Property(x => x.PostalCode).HasColumnName("postal").HasMaxLength(20); a.Property(x => x.CountryCode).HasColumnName("country").HasMaxLength(2); });
        b.HasIndex(w => new { w.TenantId, w.Code }).IsUnique();
    }
}

public sealed class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
{
    public void Configure(EntityTypeBuilder<StockItem> b)
    {
        b.ToTable("stock_items"); b.HasKey(s => s.Id);
        b.Property(s => s.PhysicalQuantity).HasPrecision(18,4);
        b.Property(s => s.ReservedQuantity).HasPrecision(18,4);
        b.Property(s => s.MinimumStockLevel).HasPrecision(18,4);
        b.Property(s => s.Location).HasMaxLength(50);
        b.Property(s => s.CreatedBy).HasMaxLength(256);
        b.Property(s => s.UpdatedBy).HasMaxLength(256);
        b.Property(s => s.DeletedBy).HasMaxLength(256);
        b.Property(s => s.RowVersion).IsRowVersion();
        b.HasMany(s => s.Reservations).WithOne().HasForeignKey(r => r.StockItemId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(s => new { s.TenantId, s.ProductId, s.WarehouseId }).IsUnique();
    }
}

public sealed class StockReservationConfiguration : IEntityTypeConfiguration<StockReservation>
{
    public void Configure(EntityTypeBuilder<StockReservation> b)
    {
        b.ToTable("stock_reservations"); b.HasKey(r => r.Id);
        b.Property(r => r.Quantity).HasPrecision(18,4);
        b.HasIndex(r => r.OrderId);
    }
}

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.ToTable("orders"); b.HasKey(o => o.Id);
        b.Property(o => o.OrderNumber).HasMaxLength(50).IsRequired();
        b.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(o => o.Notes).HasMaxLength(1000);
        b.Property(o => o.IdempotencyKey).HasMaxLength(100);
        b.Property(o => o.CancellationReason).HasMaxLength(500);
        b.Property(o => o.CreatedBy).HasMaxLength(256);
        b.Property(o => o.UpdatedBy).HasMaxLength(256);
        b.Property(o => o.DeletedBy).HasMaxLength(256);
        b.Property(o => o.RowVersion).IsRowVersion();
        b.OwnsOne(o => o.ShippingAddress, a => { a.Property(x => x.Street).HasColumnName("ship_street").HasMaxLength(200); a.Property(x => x.City).HasColumnName("ship_city").HasMaxLength(100); a.Property(x => x.State).HasColumnName("ship_state").HasMaxLength(100); a.Property(x => x.PostalCode).HasColumnName("ship_postal").HasMaxLength(20); a.Property(x => x.CountryCode).HasColumnName("ship_country").HasMaxLength(2); });
        b.HasMany(o => o.Items).WithOne().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(o => new { o.TenantId, o.OrderNumber }).IsUnique();
        b.HasIndex(o => new { o.TenantId, o.Status });
        b.HasQueryFilter(o => !o.IsDeleted);
    }
}

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> b)
    {
        b.ToTable("order_items"); b.HasKey(i => i.Id);
        b.Property(i => i.ProductSKU).HasMaxLength(100).IsRequired();
        b.Property(i => i.ProductName).HasMaxLength(200).IsRequired();
        b.Property(i => i.Quantity).HasPrecision(18,4);
        b.OwnsOne(i => i.UnitPrice, m => { m.Property(x => x.Amount).HasColumnName("unit_price").HasPrecision(18,2); m.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3); });
    }
}

public sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> b)
    {
        b.ToTable("invoices"); b.HasKey(i => i.Id);
        b.Property(i => i.InvoiceNumber).HasMaxLength(50).IsRequired();
        b.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(i => i.TaxRate).HasPrecision(5,4);
        b.Property(i => i.Currency).HasMaxLength(3).IsRequired();
        b.Property(i => i.Notes).HasMaxLength(1000);
        b.Property(i => i.CreatedBy).HasMaxLength(256);
        b.Property(i => i.UpdatedBy).HasMaxLength(256);
        b.Property(i => i.DeletedBy).HasMaxLength(256);
        b.Property(i => i.RowVersion).IsRowVersion();
        b.HasMany(i => i.Items).WithOne().HasForeignKey("InvoiceId").OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(i => new { i.TenantId, i.InvoiceNumber }).IsUnique();
        b.HasIndex(i => new { i.TenantId, i.OrderId }).IsUnique();
        b.HasQueryFilter(i => !i.IsDeleted);
    }
}

public sealed class InvoiceItemConfiguration : IEntityTypeConfiguration<InvoiceItem>
{
    public void Configure(EntityTypeBuilder<InvoiceItem> b)
    {
        b.ToTable("invoice_items"); b.HasKey(i => i.Id);
        b.Property(i => i.Description).HasMaxLength(300).IsRequired();
        b.Property(i => i.Quantity).HasPrecision(18,4);
        b.OwnsOne(i => i.UnitPrice, m => { m.Property(x => x.Amount).HasColumnName("unit_price").HasPrecision(18,2); m.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3); });
    }
}

public sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> b)
    {
        b.ToTable("shipments"); b.HasKey(s => s.Id);
        b.Property(s => s.TrackingNumber).HasMaxLength(100).IsRequired();
        b.Property(s => s.Carrier).HasMaxLength(100).IsRequired();
        b.Property(s => s.Status).HasConversion<string>().HasMaxLength(30);
        b.Property(s => s.CreatedBy).HasMaxLength(256);
        b.Property(s => s.UpdatedBy).HasMaxLength(256);
        b.Property(s => s.DeletedBy).HasMaxLength(256);
        b.HasMany(s => s.TrackingEvents).WithOne().HasForeignKey("ShipmentId").OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(s => new { s.TenantId, s.OrderId }).IsUnique();
        b.HasQueryFilter(s => !s.IsDeleted);
    }
}

public sealed class TrackingEventConfiguration : IEntityTypeConfiguration<TrackingEvent>
{
    public void Configure(EntityTypeBuilder<TrackingEvent> b)
    {
        b.ToTable("tracking_events"); b.HasKey(t => t.Id);
        b.Property(t => t.Status).HasConversion<string>().HasMaxLength(30);
        b.Property(t => t.Description).HasMaxLength(300).IsRequired();
        b.Property(t => t.Location).HasMaxLength(200);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("audit_logs"); b.HasKey(a => a.Id);
        b.Property(a => a.UserEmail).HasMaxLength(256);
        b.Property(a => a.EntityName).HasMaxLength(100).IsRequired();
        b.Property(a => a.Action).HasMaxLength(20).IsRequired();
        b.Property(a => a.OldValues).HasColumnType("jsonb");
        b.Property(a => a.NewValues).HasColumnType("jsonb");
        b.Property(a => a.ChangedFields).HasColumnType("jsonb");
        b.Property(a => a.IpAddress).HasMaxLength(45);
        b.Property(a => a.UserAgent).HasMaxLength(500);
        b.HasIndex(a => new { a.TenantId, a.EntityName, a.EntityId });
    }
}

public sealed class FeatureFlagConfiguration : IEntityTypeConfiguration<FeatureFlag>
{
    public void Configure(EntityTypeBuilder<FeatureFlag> b)
    {
        b.ToTable("feature_flags"); b.HasKey(f => f.Id);
        b.Property(f => f.Name).HasMaxLength(100).IsRequired();
        b.Property(f => f.Description).HasMaxLength(300);
        b.HasIndex(f => new { f.Name, f.TenantId }).IsUnique();
    }
}

public sealed class WebhookSubscriptionConfiguration : IEntityTypeConfiguration<WebhookSubscription>
{
    public void Configure(EntityTypeBuilder<WebhookSubscription> b)
    {
        b.ToTable("webhook_subscriptions"); b.HasKey(w => w.Id);
        b.Property(w => w.Name).HasMaxLength(100).IsRequired();
        b.Property(w => w.Url).HasMaxLength(500).IsRequired();
        b.Property(w => w.Secret).HasMaxLength(200).IsRequired();
        b.Property(w => w.CreatedBy).HasMaxLength(256);
        b.Property(w => w.UpdatedBy).HasMaxLength(256);
        b.Property(w => w.DeletedBy).HasMaxLength(256);
        b.Property(w => w.EventTypes).HasColumnType("jsonb").HasConversion(
            v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
            v => (IReadOnlyList<string>)System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null)!);
        b.HasQueryFilter(w => !w.IsDeleted);
    }
}

public sealed class WebhookDeliveryConfiguration : IEntityTypeConfiguration<WebhookDelivery>
{
    public void Configure(EntityTypeBuilder<WebhookDelivery> b)
    {
        b.ToTable("webhook_deliveries"); b.HasKey(d => d.Id);
        b.Property(d => d.EventType).HasMaxLength(100).IsRequired();
        b.Property(d => d.Payload).HasColumnType("jsonb").IsRequired();
        b.Property(d => d.ResponseBody).HasMaxLength(2000);
        b.Property(d => d.ErrorMessage).HasMaxLength(500);
        b.Property(d => d.Duration).HasConversion(v => (long)v.TotalMilliseconds, v => TimeSpan.FromMilliseconds(v));
        b.HasIndex(d => new { d.TenantId, d.SubscriptionId });
    }
}

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> b)
    {
        b.ToTable("outbox_messages"); b.HasKey(m => m.Id);
        b.Property(m => m.Type).HasMaxLength(500).IsRequired();
        b.Property(m => m.Content).HasColumnType("jsonb").IsRequired();
        b.Property(m => m.Error).HasMaxLength(2000);
        b.HasIndex(m => new { m.ProcessedAt, m.RetryCount });
    }
}
