# LogiTrack — Guía completa para correr el proyecto

## Requisitos previos

Asegurate de tener instalado:

| Herramienta | Versión mínima | Verificar con |
|-------------|---------------|---------------|
| .NET SDK | 8.0.x | `dotnet --version` |
| Docker Desktop | 4.x | `docker --version` |
| Docker Compose | v2.x | `docker compose version` |
| Git | 2.x | `git --version` |

> **Opcional pero recomendado:**
> - Visual Studio 2022 o VS Code con extensión C#
> - DBeaver o pgAdmin para inspeccionar la base de datos
> - RedisInsight para inspeccionar Redis

---

## Opción A — Correr con Docker Compose (Recomendado)

Es la forma más rápida. Levanta TODO automáticamente: API + PostgreSQL + Redis + Seq + Jaeger.

### Paso 1: Clonar y configurar

```bash
# Navegar al directorio del proyecto
cd LogiTrack

# Copiar el archivo de variables de entorno
cp .env.example .env
```

### Paso 2: Editar el .env (opcional para desarrollo)

El `.env.example` ya tiene valores de desarrollo listos para usar.
Para producción, cambiar los valores sensibles:

```env
POSTGRES_PASSWORD=tu_password_seguro
JWT_SECRET_KEY=clave_secreta_minimo_32_caracteres_reemplazar
PGADMIN_PASSWORD=tu_password_admin
```

### Paso 3: Levantar el stack completo

```bash
# Levantar todos los servicios
docker compose up -d

# Ver logs en tiempo real
docker compose logs -f api

# Ver estado de todos los servicios
docker compose ps
```

### Paso 4: Esperar que inicie

La primera vez puede tardar 2-3 minutos (descarga imágenes, migraciones de DB).

Verificar que está listo:
```bash
curl http://localhost:5000/health/live
# Respuesta esperada: {"status":"Healthy",...}
```

### URLs disponibles

| Servicio | URL | Descripción |
|---------|-----|-------------|
| **API** | http://localhost:5000 | Endpoint principal |
| **Swagger UI** | http://localhost:5000/swagger | Documentación interactiva |
| **Health Check** | http://localhost:5000/health | Estado del sistema |
| **Health Live** | http://localhost:5000/health/live | Liveness probe |
| **Health Ready** | http://localhost:5000/health/ready | Readiness probe |
| **Hangfire** | http://localhost:5000/hangfire | Dashboard de jobs |
| **Seq Logs** | http://localhost:5341 | Logs estructurados |
| **Jaeger** | http://localhost:16686 | Distributed tracing |
| **pgAdmin** | http://localhost:5050 | DB Management (con `--profile tools`) |

### Detener el stack

```bash
# Detener sin borrar datos
docker compose down

# Detener Y borrar todos los datos (cuidado: borra la DB)
docker compose down -v
```

---

## Opción B — Correr localmente (desarrollo activo)

Ideal cuando estás desarrollando y querés hot-reload.

### Paso 1: Levantar solo las dependencias con Docker

```bash
docker compose up postgres redis seq jaeger -d
```

### Paso 2: Configurar User Secrets (nunca commitear secrets)

```bash
cd src/LogiTrack.Api

# Configurar secrets de desarrollo
dotnet user-secrets set "Jwt:SecretKey" "development-secret-key-minimum-32-characters-long!!"
dotnet user-secrets set "Database:ConnectionString" "Host=localhost;Port=5432;Database=logitrack_dev;Username=postgres;Password=postgres"
dotnet user-secrets set "Redis:ConnectionString" "localhost:6379"
```

### Paso 3: Aplicar migraciones de base de datos

```bash
# Desde la raíz del proyecto
dotnet ef database update \
  --project src/LogiTrack.Infrastructure/LogiTrack.Infrastructure.csproj \
  --startup-project src/LogiTrack.Api/LogiTrack.Api.csproj

# En Windows PowerShell:
dotnet ef database update `
  --project src/LogiTrack.Infrastructure/LogiTrack.Infrastructure.csproj `
  --startup-project src/LogiTrack.Api/LogiTrack.Api.csproj
```

### Paso 4: Correr la API

```bash
# Desde la raíz del proyecto
dotnet run --project src/LogiTrack.Api/LogiTrack.Api.csproj

# Con hot-reload (recompila al guardar)
dotnet watch --project src/LogiTrack.Api/LogiTrack.Api.csproj
```

La API arranca en: http://localhost:5000

---

## Primer uso — Login y prueba

### 1. Obtener token de acceso

El seeder crea automáticamente un usuario Platform Admin:

```bash
curl -X POST http://localhost:5000/api/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email": "admin@logitrack.io", "password": "Admin@12345!"}'
```

Respuesta:
```json
{
  "accessToken": "eyJ...",
  "refreshToken": "abc123...",
  "expiresAt": "2024-01-01T00:15:00Z",
  "user": {
    "userId": "...",
    "email": "admin@logitrack.io",
    "fullName": "Platform Admin",
    "tenantId": "...",
    "roles": ["PlatformAdmin"],
    "permissions": ["orders:read", "orders:write", ...]
  }
}
```

### 2. Usar el token en Swagger

1. Abrir http://localhost:5000/swagger
2. Hacer clic en el botón **"Authorize"** (candado arriba a la derecha)
3. Pegar el `accessToken` en el campo Bearer
4. Hacer clic en "Authorize" y luego "Close"

### 3. Flujo básico de prueba

```
1. POST /api/v1/tenants              → Crear un tenant
2. POST /api/v1/auth/login           → Login con el nuevo tenant
3. POST /api/v1/customers            → Crear un cliente
4. POST /api/v1/products             → Crear un producto
5. POST /api/v1/products/{id}/stock/adjust → Agregar stock
6. POST /api/v1/orders               → Crear una orden
7. POST /api/v1/orders/{id}/confirm  → Confirmar (reserva stock)
8. PATCH /api/v1/orders/{id}/status  → Avanzar estados
9. GET  /api/v1/reports/dashboard    → Ver métricas
10. GET /api/v1/invoices/{id}        → Ver factura generada automáticamente
```

---

## Correr los tests

### Unit Tests (rápidos, sin Docker)

```bash
dotnet test tests/LogiTrack.UnitTests/LogiTrack.UnitTests.csproj --verbosity normal
```

### Architecture Tests

```bash
dotnet test tests/LogiTrack.ArchitectureTests/LogiTrack.ArchitectureTests.csproj --verbosity normal
```

### Integration Tests (requiere Docker)

Los integration tests usan **Testcontainers** — levantan sus propios contenedores.
Solo necesitás tener Docker Desktop corriendo.

```bash
dotnet test tests/LogiTrack.IntegrationTests/LogiTrack.IntegrationTests.csproj --verbosity normal
```

### Todos los tests

```bash
dotnet test LogiTrack.sln --verbosity normal

# Con reporte de cobertura
dotnet test LogiTrack.sln \
  --collect:"XPlat Code Coverage" \
  --results-directory ./coverage
```

---

## Crear nueva migración (cuando cambian entidades)

```bash
# Agregar migración
dotnet ef migrations add NombreDeLaMigracion \
  --project src/LogiTrack.Infrastructure/LogiTrack.Infrastructure.csproj \
  --startup-project src/LogiTrack.Api/LogiTrack.Api.csproj \
  --output-dir Persistence/Migrations

# Aplicar
dotnet ef database update \
  --project src/LogiTrack.Infrastructure/LogiTrack.Infrastructure.csproj \
  --startup-project src/LogiTrack.Api/LogiTrack.Api.csproj
```

---

## Variables de entorno de producción

Para producción, configurar via variables de entorno (NO appsettings):

```bash
# Base de datos
Database__ConnectionString="Host=prod-db;Port=5432;Database=logitrack;..."

# JWT (mínimo 32 chars, usar un secret manager en producción)
Jwt__SecretKey="valor-desde-azure-keyvault-o-aws-secrets-manager"
Jwt__Issuer="LogiTrack"
Jwt__Audience="LogiTrack.Api"

# Redis
Redis__ConnectionString="prod-redis:6379,password=xxx,ssl=true"

# OTEL (Jaeger/Grafana/DataDog)
OpenTelemetry__OtlpEndpoint="http://otel-collector:4317"
OpenTelemetry__ServiceName="LogiTrack.Api"

# Logging (JSON para producción)
ASPNETCORE_ENVIRONMENT="Production"
```

---

## Estructura del proyecto (referencia rápida)

```
src/
├── LogiTrack.SharedKernel/
│   ├── Abstractions/          → IDomainEvent, IRepository, IUnitOfWork
│   ├── Base/                  → BaseEntity, AggregateRoot, ValueObject
│   ├── Common/                → Result<T>, Error, PagedList<T>
│   ├── Exceptions/            → DomainException, NotFoundException, etc.
│   └── Specifications/        → Specification<T>, SpecificationEvaluator
│
├── LogiTrack.Domain/
│   ├── Common/                → DomainEvent, Money, Address
│   ├── Tenants/               → Tenant aggregate + events
│   ├── Identity/              → User, Role, Permission, ApiKey
│   ├── Customers/             → Customer aggregate
│   ├── Inventory/             → Product, StockItem, Warehouse
│   ├── Orders/                → Order aggregate (máquina de estados)
│   ├── Shipments/             → Shipment + TrackingEvent
│   ├── Billing/               → Invoice aggregate
│   ├── Audit/                 → AuditLog
│   ├── Webhooks/              → WebhookSubscription, WebhookDelivery
│   └── FeatureFlags/          → FeatureFlag
│
├── LogiTrack.Application/
│   ├── Behaviors/             → Pipeline MediatR (Logging, Validation, Transaction, Cache, Idempotency, ConcurrencyRetry)
│   ├── Contracts/             → Interfaces (ICurrentUser, ICacheService, IEmailService, etc.)
│   └── Features/              → Handlers organizados por módulo
│       ├── Auth/              → Login, Refresh, Revoke, PasswordReset, EmailConfirm
│       ├── Tenants/           → CRUD + Suspend/Reactivate/Plan
│       ├── Users/             → CRUD + Roles + Password + ApiKeys
│       ├── Customers/         → CRUD + Archive
│       ├── Inventory/         → Products + StockAdjust + Reserve/Release
│       ├── Orders/            → Create + Confirm + Cancel + UpdateStatus + Queries
│       ├── Shipments/         → Create + AddTracking + Queries
│       ├── Billing/           → GenerateInvoice + MarkPaid + Queries
│       ├── Reports/           → Dashboard + OrderSummary + Inventory + Billing
│       ├── Audit/             → GetAuditLogs
│       └── Webhooks/          → Event handlers → WebhookPublisher
│
├── LogiTrack.Infrastructure/
│   ├── Persistence/
│   │   ├── LogiTrackDbContext.cs
│   │   ├── Configurations/    → EF Fluent API (una clase por entidad)
│   │   ├── Interceptors/      → AuditInterceptor, SoftDeleteInterceptor
│   │   ├── Migrations/        → Generado por EF Core
│   │   ├── Outbox/            → OutboxMessage + OutboxProcessorJob
│   │   ├── Repositories/      → Implementaciones concretas
│   │   └── Seeding/           → DatabaseSeeder (datos iniciales)
│   ├── Identity/              → JwtTokenService, RefreshTokenService, ApiKeyAuthHandler
│   ├── MultiTenancy/          → CurrentTenantService
│   ├── Caching/               → RedisCacheService
│   ├── BackgroundJobs/        → StockAlertJob, InvoiceReminderJob
│   ├── Services/              → SmtpEmailService, FeatureFlagService, DateTimeProvider
│   ├── Webhooks/              → WebhookPublisher, WebhookPublisherAdapter
│   └── DependencyInjection.cs → Registro de todos los servicios
│
└── LogiTrack.Api/
    ├── Controllers/v1/        → Un controller por módulo
    ├── Middleware/            → GlobalExceptionMiddleware, RequestContext, Tenant
    ├── Extensions/            → ServiceCollectionExtensions, WebApplicationExtensions
    ├── Filters/               → IdempotencyKeyFilter, FeatureRequiredAttribute
    ├── Options/               → JwtOptions, RedisOptions, DatabaseOptions, etc.
    ├── RateLimiting/          → UserPlanRateLimiterOptions
    ├── Services/              → CurrentUserService, CurrentTenantService
    └── Program.cs             → Entry point
```

---

## Troubleshooting

### La API no arranca
```bash
# Ver logs detallados
docker compose logs api --tail 100

# Verificar que PostgreSQL está listo
docker compose exec postgres pg_isready -U logitrack -d logitrack
```

### Error de migración
```bash
# Borrar la DB y recrear (solo en desarrollo)
docker compose exec postgres psql -U logitrack -c "DROP DATABASE IF EXISTS logitrack;"
docker compose exec postgres psql -U logitrack -c "CREATE DATABASE logitrack;"

# Volver a aplicar migraciones
dotnet ef database update --project ...
```

### Puerto en uso
Si el puerto 5000 está ocupado, cambiar en `docker-compose.yml`:
```yaml
ports:
  - "5001:8080"  # Cambiar 5000 por 5001
```

### Tests de integración fallan
Verificar que Docker Desktop está corriendo:
```bash
docker ps
```

### JWT inválido
Verificar que el `Jwt:SecretKey` tiene al menos 32 caracteres.
En desarrollo, verificar los User Secrets:
```bash
dotnet user-secrets list --project src/LogiTrack.Api
```

---

## Endpoints principales (referencia)

### Auth
```
POST   /api/v1/auth/login              → Login
POST   /api/v1/auth/refresh            → Refresh token
POST   /api/v1/auth/revoke             → Logout
POST   /api/v1/auth/forgot-password    → Solicitar reset
POST   /api/v1/auth/reset-password     → Resetear password
POST   /api/v1/auth/confirm-email      → Confirmar email
```

### Tenants (Platform Admin)
```
GET    /api/v1/tenants                 → Listar tenants
GET    /api/v1/tenants/{id}            → Detalle
POST   /api/v1/tenants                 → Crear tenant
POST   /api/v1/tenants/{id}/suspend    → Suspender
POST   /api/v1/tenants/{id}/reactivate → Reactivar
PATCH  /api/v1/tenants/{id}/plan       → Cambiar plan
```

### Users
```
GET    /api/v1/users                         → Listar
GET    /api/v1/users/{id}                    → Detalle + permisos
POST   /api/v1/users                         → Crear
PUT    /api/v1/users/{id}                    → Actualizar
POST   /api/v1/users/{id}/change-password    → Cambiar password
POST   /api/v1/users/{id}/roles/{roleId}     → Asignar rol
DELETE /api/v1/users/{id}/roles/{roleId}     → Quitar rol
POST   /api/v1/users/{id}/deactivate         → Desactivar
POST   /api/v1/users/{id}/reactivate         → Reactivar
```

### Customers
```
GET    /api/v1/customers          → Listar (paginado + búsqueda)
GET    /api/v1/customers/{id}     → Detalle
POST   /api/v1/customers          → Crear
PUT    /api/v1/customers/{id}     → Actualizar
DELETE /api/v1/customers/{id}     → Archivar
```

### Products & Inventory
```
POST   /api/v1/products                           → Crear producto
GET    /api/v1/products                           → Listar
POST   /api/v1/products/{id}/stock/adjust         → Ajustar stock
```

### Orders
```
GET    /api/v1/orders                  → Listar (filtros + paginación)
GET    /api/v1/orders/{id}             → Detalle completo
POST   /api/v1/orders                  → Crear (con X-Idempotency-Key)
POST   /api/v1/orders/{id}/confirm     → Confirmar (reserva stock)
POST   /api/v1/orders/{id}/cancel      → Cancelar
PATCH  /api/v1/orders/{id}/status      → Actualizar estado
```

### Shipments
```
GET    /api/v1/shipments/by-order/{orderId}  → Por orden
POST   /api/v1/shipments                     → Crear
POST   /api/v1/shipments/{id}/tracking       → Agregar evento
```

### Invoices
```
GET    /api/v1/invoices          → Listar
GET    /api/v1/invoices/{id}     → Detalle
POST   /api/v1/invoices/{id}/pay → Marcar pagada
```

### Reports
```
GET    /api/v1/reports/dashboard    → Métricas clave
GET    /api/v1/reports/orders       → Resumen de órdenes
GET    /api/v1/reports/inventory    → Snapshot de inventario
GET    /api/v1/reports/billing      → Reporte de facturación
```

---

*LogiTrack SaaS Backend v1.0 — .NET 8 + PostgreSQL + Redis*
