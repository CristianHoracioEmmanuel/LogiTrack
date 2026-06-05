# LogiTrack SaaS — Resumen Completo del Proyecto

## Qué es LogiTrack

Plataforma SaaS B2B **multitenant** de gestión logística y operaciones.
Permite a empresas de logística y distribución gestionar sus operaciones
end-to-end: órdenes, inventario, envíos, facturación y más.

---

## Stack tecnológico

| Capa | Tecnología |
|------|-----------|
| Runtime | .NET 8 |
| Framework web | ASP.NET Core Web API |
| ORM | Entity Framework Core 8 + Npgsql |
| Base de datos | PostgreSQL 16 |
| Cache | Redis 7 |
| Background jobs | Hangfire (PostgreSQL storage) |
| Logging | Serilog + Seq |
| Tracing | OpenTelemetry → Jaeger |
| Auth | JWT Bearer + Refresh Tokens (Redis) |
| Mapeo | Mapster |
| Validación | FluentValidation |
| CQRS | MediatR 12 |
| Resiliencia | Polly 8 |
| Testing | xUnit + FluentAssertions + Testcontainers |
| Contenedores | Docker + docker-compose |
| CI/CD | GitHub Actions |

---

## Arquitectura

```
Clean Architecture + DDD + CQRS

┌────────────────────────────────────────────────────────┐
│                      API Layer                         │
│  Controllers · Middleware · Swagger · Rate Limiting    │
└───────────────────────┬────────────────────────────────┘
                        │ MediatR
┌───────────────────────▼────────────────────────────────┐
│                 Application Layer                      │
│  Handlers · Validators · Behaviors · DTOs · Mappers   │
└──────────┬────────────────────────────────┬────────────┘
           │ Domain objects                 │ Contracts
┌──────────▼──────────┐        ┌───────────▼────────────┐
│    Domain Layer     │        │  Infrastructure Layer  │
│  Aggregates         │◄───────│  EF Core · Redis       │
│  Value Objects      │        │  Hangfire · JWT        │
│  Domain Events      │        │  Email · Webhooks      │
│  Business Rules     │        │  Outbox · Background   │
└─────────────────────┘        └────────────────────────┘
           │
┌──────────▼─────────────────────────────────────────────┐
│                    SharedKernel                        │
│  BaseEntity · ValueObject · Result · PagedList         │
└────────────────────────────────────────────────────────┘
```

---

## Módulos implementados

### 1. Identity & Auth
- Login con JWT + Refresh Token (Redis, rotación automática)
- Logout / Revocación de tokens
- Password Reset (token Redis TTL 1h, email seguro)
- Email Confirmation (on-boarding)
- Lockout por intentos fallidos (5 intentos → 15 min lockout)
- API Key Authentication (SHA-256, scopes, expiración)

### 2. Multi-tenancy
- Resolución de tenant: JWT claim → Header → Subdominio
- Global Query Filters en EF Core (aislamiento automático)
- Validación de ownership en cada handler
- Límites por plan (MaxUsers, MaxOrdersPerMonth)
- TenantMiddleware con validación de estado activo

### 3. Tenant Management (Platform Admin)
- CRUD de tenants
- Cambio de plan (Free/Starter/Professional/Enterprise)
- Suspensión y reactivación

### 4. Users & Roles
- CRUD de usuarios con validación de límite de plan
- Sistema de roles: PlatformAdmin, TenantAdmin, OperationsManager, WarehouseStaff, BillingManager, CustomerPortal
- Permisos granulares: orders:read, orders:write, inventory:adjust, billing:void, etc.
- Asignación/remoción de roles
- Activación/desactivación
- Change password (self + admin)

### 5. Customers
- CRUD completo
- Direcciones de facturación y envío (Value Objects)
- Límite de crédito (Money Value Object)
- Archivo con validación de órdenes activas

### 6. Products & Inventory
- Catálogo de productos con SKU único por tenant
- Control de stock por producto + warehouse
- Reservas de stock (StockReservation) para órdenes
- Ajustes de inventario con auditoría
- Alertas de stock bajo (StockBreakAlertEvent)
- Invariante: AvailableQuantity = Physical - Reserved ≥ 0 siempre

### 7. Orders (el más complejo)
- Máquina de estados: Draft→Pending→Confirmed→InProgress→Ready→Dispatched→InTransit→Delivered/Cancelled
- Reserva automática de stock al confirmar
- Liberación automática al cancelar o entregar
- Idempotencia con X-Idempotency-Key
- Domain Events en cada transición

### 8. Shipments
- Creación automática al despachar una orden (OrderDispatchedHandler)
- Tracking events con timeline
- Estados: Pending→PickedUp→InTransit→OutForDelivery→Delivered/Failed

### 9. Billing
- Generación automática de facturas al entregar orden (OrderDeliveredHandler)
- Idempotencia: no genera factura duplicada por la misma orden
- Flujo: Draft→Issued→Paid/Overdue/Void
- InvoiceReminderJob: marcar overdue a las 8 AM UTC diariamente
- Recordatorio de pago 3 días antes del vencimiento

### 10. Reports & Analytics
- Dashboard: métricas clave con cache 5 minutos
- Order Summary Report: tendencias por día/semana/mes
- Inventory Snapshot: stock levels + alertas
- Billing Report: revenue trend + overdue invoices

### 11. Notifications
- Email via abstracción IEmailService
- Domain Event → Outbox → Email
- Sistema extensible para SMS/Push/Slack

### 12. Webhooks
- Subscripciones por tenant con event types configurables
- Entrega con firma HMAC-SHA256 (X-LogiTrack-Signature)
- Retry exponencial via Hangfire: 2s, 4s, 8s, 16s, 32s
- Audit trail en webhook_deliveries
- Event types: order.confirmed, order.delivered, invoice.generated, shipment.delivered

### 13. Audit Log
- Tabla audit_logs con diff old/new values (JSONB)
- Interceptor EF Core automático
- Campos sensibles excluidos (PasswordHash, tokens)
- Filtrado por entidad, usuario, fecha

### 14. Feature Flags
- Por tenant o global
- Cache Redis 5 minutos
- Attribute [FeatureRequired("flag-name")] para endpoints
- Endpoint de gestión para PlatformAdmin

---

## Patrones implementados

| Patrón | Donde | Por qué |
|--------|-------|---------|
| **Clean Architecture** | Toda la solución | Separación de concerns, testabilidad |
| **DDD** | Orders, Inventory, Billing | Lógica compleja, invariantes de negocio |
| **CQRS** | Application layer | Separación read/write, optimización queries |
| **Repository** | Orders, StockItems, Users, etc. | Abstracción de persistence, testabilidad |
| **Unit of Work** | DbContext → IUnitOfWork | Transacciones controladas |
| **Outbox** | SaveChanges → OutboxMessage | Garantía at-least-once delivery |
| **Domain Events** | Aggregates → MediatR | Desacoplamiento, reactividad |
| **Result Pattern** | Handlers → Controllers | Errores explícitos, sin exceptions en flujo normal |
| **Specification** | Repositorios | Queries reutilizables y componibles |
| **Value Objects** | Money, Address | Inmutabilidad, igualdad estructural |
| **Soft Delete** | Todas las entidades | Auditoría, reversibilidad |
| **Optimistic Concurrency** | Aggregates (RowVersion) | Sin locks, 409 en conflicto |
| **Idempotency** | CreateOrder, CreateInvoice | Prevención de duplicados en retries |
| **Cache-Aside** | Dashboard, Queries | Performance, consistency eventual |

---

## MediatR Pipeline

```
Request
  │
  ▼ LoggingBehavior        → loguea entrada/salida + tiempo
  │
  ▼ ConcurrencyRetryBehavior → reintenta si DbUpdateConcurrencyException
  │
  ▼ ValidationBehavior      → FluentValidation antes del handler
  │
  ▼ TransactionBehavior     → abre DB transaction (solo ITransactional)
  │
  ▼ CachingBehavior         → cache-aside para queries ICacheable
  │
  ▼ IdempotencyBehavior     → previene duplicados (IIdempotentCommand)
  │
  ▼ Handler                 → lógica real del caso de uso
```

---

## Seguridad implementada

- JWT con HMAC-SHA256, access token 15min, refresh token 7 días
- Refresh token rotation (invalida el viejo al renovar)
- Lockout: 5 intentos fallidos → 15 minutos bloqueado
- BCrypt para passwords (work factor 12)
- SHA-256 para API keys (nunca texto plano en DB)
- HMAC-SHA256 para firmas de webhooks
- Rate limiting: global (100/min), auth (10/min), per-user por plan
- Tenant isolation via EF Global Query Filters
- Soft delete (datos históricos nunca se pierden)
- Security headers: X-Content-Type-Options, X-Frame-Options, Cache-Control
- Logs sin datos sensibles (no passwords, no tokens)
- ProblemDetails (RFC 7807) en todos los errores

---

## Tests

| Tipo | Cantidad aprox | Framework |
|------|---------------|-----------|
| Unit Tests (Domain) | 20+ | xUnit + FluentAssertions |
| Unit Tests (Application) | 15+ | xUnit + NSubstitute |
| Integration Tests (API) | 20+ | WebApplicationFactory + Testcontainers |
| Multi-tenancy Tests | 10+ | Integration |
| Concurrency Tests | 8+ | Integration |
| Architecture Tests | 10+ | NetArchTest |

---

## Background Jobs (Hangfire)

| Job | Frecuencia | Descripción |
|-----|-----------|-------------|
| OutboxProcessorJob | Cada 30s | Publica domain events pendientes |
| StockAlertJob | Cada hora | Detecta stock crítico |
| InvoiceReminderJob | Diario 8 AM UTC | Marca overdue, envía recordatorios |

---

## Estructura de la solución

```
LogiTrack/
├── src/
│   ├── LogiTrack.SharedKernel/    # Abstracciones base
│   ├── LogiTrack.Domain/          # Lógica de negocio pura
│   ├── LogiTrack.Application/     # Casos de uso (CQRS)
│   ├── LogiTrack.Infrastructure/  # Implementaciones técnicas
│   └── LogiTrack.Api/             # Entry point HTTP
├── tests/
│   ├── LogiTrack.UnitTests/
│   ├── LogiTrack.IntegrationTests/
│   └── LogiTrack.ArchitectureTests/
├── docker/
│   ├── Dockerfile
│   ├── docker-compose.yml
│   └── docker-compose.override.yml
├── SUMMARY.md          # Este archivo
├── RUNNING.md          # Cómo correr el proyecto
└── LogiTrack.sln
```

---

## Archivos de código: estadísticas

| Proyecto | Archivos .cs | Líneas aprox |
|---------|-------------|--------------|
| SharedKernel | 12 | ~600 |
| Domain | 35 | ~1,800 |
| Application | 55 | ~3,500 |
| Infrastructure | 30 | ~2,500 |
| Api | 20 | ~1,500 |
| Tests | 25 | ~1,500 |
| **Total** | **~177** | **~11,400** |

---

*Generado con Claude Code — LogiTrack SaaS Backend v1.0*
