namespace LogiTrack.Application.Features.Shipments;
using LogiTrack.Application.Behaviors;
using LogiTrack.Application.Contracts;
using LogiTrack.Domain.Shipments;
using LogiTrack.SharedKernel.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

public sealed record CreateShipmentCommand(Guid OrderId, string TrackingNumber, string Carrier, DateTime? EstimatedDeliveryDate = null) : IRequest<CreateShipmentResult>, ITransactional;
public sealed record CreateShipmentResult(Guid ShipmentId, string TrackingNumber, string Carrier, string Status);
public sealed record AddTrackingEventCommand(Guid ShipmentId, string Status, string Description, string? Location = null) : IRequest, ITransactional;
public sealed record GetShipmentByOrderQuery(Guid OrderId) : IRequest<ShipmentDetailDto>;
public sealed record ShipmentDetailDto(Guid Id, Guid OrderId, string TrackingNumber, string Carrier, string Status, DateTime? EstimatedDeliveryDate, DateTime? ActualDeliveryDate, List<TrackingEventDto> TrackingEvents);
public sealed record TrackingEventDto(string Status, string Description, string? Location, DateTime OccurredAt);

public sealed class CreateShipmentCommandHandler : IRequestHandler<CreateShipmentCommand, CreateShipmentResult>
{
    private readonly IShipmentRepository _shipments;
    private readonly IOrderRepository _orders;
    private readonly ICurrentTenant _tenant;
    public CreateShipmentCommandHandler(IShipmentRepository s, IOrderRepository o, ICurrentTenant t) { _shipments = s; _orders = o; _tenant = t; }
    public async Task<CreateShipmentResult> Handle(CreateShipmentCommand request, CancellationToken ct)
    {
        var tenantId = _tenant.TenantId!.Value;
        var order = await _orders.GetByIdAsync(request.OrderId, ct) ?? throw new NotFoundException("Order", request.OrderId);
        if (order.TenantId != tenantId) throw new ForbiddenException();
        var existing = await _shipments.GetByOrderIdAsync(request.OrderId, ct);
        if (existing is not null) throw new ConflictException("Shipment.AlreadyExists", $"Order already has shipment {existing.TrackingNumber}.");
        var s = Shipment.Create(tenantId, request.OrderId, request.TrackingNumber, request.Carrier, request.EstimatedDeliveryDate);
        await _shipments.AddAsync(s, ct);
        await _shipments.SaveChangesAsync(ct);
        return new CreateShipmentResult(s.Id, s.TrackingNumber, s.Carrier, s.Status.ToString());
    }
}

public sealed class AddTrackingEventCommandHandler : IRequestHandler<AddTrackingEventCommand>
{
    private readonly IShipmentRepository _shipments;
    private readonly ICurrentTenant _tenant;
    public AddTrackingEventCommandHandler(IShipmentRepository s, ICurrentTenant t) { _shipments = s; _tenant = t; }
    public async Task Handle(AddTrackingEventCommand request, CancellationToken ct)
    {
        var s = await _shipments.GetByIdAsync(request.ShipmentId, ct) ?? throw new NotFoundException("Shipment", request.ShipmentId);
        if (s.TenantId != _tenant.TenantId) throw new ForbiddenException();
        if (!Enum.TryParse<ShipmentStatus>(request.Status, true, out var status)) throw new DomainException("Shipment.InvalidStatus", $"Unknown: {request.Status}");
        s.AddTrackingEvent(status, request.Description, request.Location);
        _shipments.Update(s);
        await _shipments.SaveChangesAsync(ct);
    }
}

public sealed class GetShipmentByOrderQueryHandler : IRequestHandler<GetShipmentByOrderQuery, ShipmentDetailDto>
{
    private readonly IQueryDbContext _db;
    private readonly ICurrentTenant _tenant;
    public GetShipmentByOrderQueryHandler(IQueryDbContext db, ICurrentTenant t) { _db = db; _tenant = t; }
    public async Task<ShipmentDetailDto> Handle(GetShipmentByOrderQuery request, CancellationToken ct)
    {
        var tenantId = _tenant.TenantId!.Value;
        var s = await _db.Shipments.AsNoTracking().Include(s => s.TrackingEvents).FirstOrDefaultAsync(s => s.OrderId == request.OrderId && s.TenantId == tenantId, ct) ?? throw new NotFoundException("Shipment for Order", request.OrderId);
        return new ShipmentDetailDto(s.Id, s.OrderId, s.TrackingNumber, s.Carrier, s.Status.ToString(), s.EstimatedDeliveryDate, s.ActualDeliveryDate,
            s.TrackingEvents.OrderByDescending(e => e.OccurredAt).Select(e => new TrackingEventDto(e.Status.ToString(), e.Description, e.Location, e.OccurredAt)).ToList());
    }
}
