namespace LogiTrack.Application.Contracts;
using LogiTrack.Domain.Billing;
using LogiTrack.Domain.Customers;
using LogiTrack.Domain.Identity;
using LogiTrack.Domain.Inventory;
using LogiTrack.Domain.Orders;
using LogiTrack.Domain.Shipments;
using LogiTrack.Domain.Tenants;
using Microsoft.EntityFrameworkCore;

public interface IQueryDbContext
{
    DbSet<Order> Orders { get; }
    DbSet<OrderItem> OrderItems { get; }
    DbSet<Customer> Customers { get; }
    DbSet<Product> Products { get; }
    DbSet<Warehouse> Warehouses { get; }
    DbSet<StockItem> StockItems { get; }
    DbSet<Invoice> Invoices { get; }
    DbSet<InvoiceItem> InvoiceItems { get; }
    DbSet<Shipment> Shipments { get; }
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<Permission> Permissions { get; }
    DbSet<Tenant> Tenants { get; }
}
