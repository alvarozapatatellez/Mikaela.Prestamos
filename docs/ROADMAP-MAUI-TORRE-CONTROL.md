# Roadmap: Prestamos MAUI Offline-First + Torre de Control Web

> **Nota:** este documento es el **diseño técnico histórico** de MAUI offline-first y Torre de Control. El roadmap operativo ampliado (Fase 9) ahora vive en **[FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md)**. Sigue sirviendo como referencia de arquitectura, entidades locales y flujo de sincronización.

## Objetivo

Extender **Mikaela.Prestamos** (app MAUI Blazor Hybrid ya construida) con capacidades offline (SQLite), sincronización automática/manual, geolocalización/geocercas, y una Torre de Control web para supervisión en tiempo real con mapa, reportes de visitas y actividades.

---

## 1. Estado Actual del Proyecto

**Proyecto base:** `D:\repos\MerakodeSoft\Mikaela.Prestamos`

### 1.1. Proyectos existentes

| Proyecto | Descripción |
|----------|-------------|
| `Mikaela.Prestamos.Core.Domain` | Entidades de dominio (Cliente, Prestamo, Pago, SolicitudPrestamo, GestorCobranza, GestionCobranza, RutaVisita, PlanPago, Contrato, etc.) |
| `Mikaela.Prestamos.Core.Application` | Servicios de aplicación (interfaces + implementaciones) |
| `Mikaela.Prestamos.Core.Infrastructure` | EF Core + PostgreSQL, repositorios, UnitOfWork |
| `Mikaela.Prestamos.Api` | Web API - 25 controllers (Clientes, Prestamos, Pagos, Cobranza, Gestores, Rutas, Auth, etc.) |
| `Mikaela.Prestamos.ApiClient` | SDK HTTP cliente (interfaces para consumir la API) |
| `Mikaela.Prestamos.UI.Shared` | RCL compartida - 48 servicios, 15 páginas Admin, layouts, auth, componentes |
| `Mikaela.Prestamos.UI.Web` | Blazor Server |
| `Mikaela.Prestamos.UI.Web.Client` | Blazor WASM |
| `Mikaela.Prestamos.UI` | **MAUI Blazor Hybrid** (Android, iOS, Windows) |

### 1.2. MAUI — Lo que ya funciona

- Login con JWT contra MerakodeSoft Auth (SecureStorage)
- Navegación dinámica por API (menús por rol/permisos)
- Páginas compartidas: Clientes, Préstamos, Pagos, Cobranza, Gestores, Rutas, etc.
- MudBlazor 9.5 UI
- Autorización por permisos dinámicos (`DynamicPermissionAuthorizationPolicyProvider`)

### 1.3. Lo que NO existe (a construir)

| Área | Estado |
|------|--------|
| SQLite local | ❌ No existe |
| Sync catálogos (Clientes, Gestores, etc.) | ❌ No existe |
| Sync operaciones (visitas, pagos offline) | ❌ No existe |
| SyncStepper componente visual | ❌ No existe |
| Geolocalización (GPS) | ❌ No existe |
| Geocercas (Haversine) | ❌ No existe |
| Visita offline (iniciar/finalizar) | ❌ No existe |
| Torre de Control web (mapa + SignalR) | ❌ No existe |
| Reportes de visitas y actividades | ❌ No existe |
| Sync background service (15 min) | ❌ No existe |

---

## 2. Arquitectura de Capas (Objetivo)

```
Mikaela.Prestamos.sln
├── Core.Domain                          ← YA EXISTE (entidades de negocio)
├── Core.Application                     ← YA EXISTE (servicios)
├── Core.Infrastructure                  ← YA EXISTE (EF Core PostgreSQL)
├── Api                                  ← YA EXISTE (controllers)
├── ApiClient                            ← YA EXISTE (SDK HTTP)
├── UI.Shared                            ← YA EXISTE (componentes, páginas, servicios)
├── UI.Web / UI.Web.Client               ← YA EXISTE (Blazor Server + WASM)
└── UI (MAUI)                            ← EXISTE, AÑADIR:
    ├── Services/Nuevos/
    │   ├── ILocalDbContext               ← EF Core SQLite
    │   ├── ICatalogSyncService           ← Sync catálogos (stepper, unidireccional)
    │   ├── IOperationalSyncService       ← Sync operaciones (cola push/pull, bidireccional)
    │   ├── IConnectivityMonitor          ← Detección de red
    │   ├── IGeolocationService           ← GPS + geocerca
    │   └── IDataServices                 ← Cache en memoria singleton
    ├── Background/Nuevos/
    │   ├── SyncBackgroundService         ← Sync automático cada 15 min
    │   └── ConnectivityBackgroundService ← Monitoreo red + reconnect
    ├── Components/Nuevos/
    │   ├── SyncStepper.razor            ← MudStepper reutilizable (inspirado en CargarCatalogosComponent)
    │   └── SyncStepItem.razor           ← Item individual del stepper
    └── Data/Nuevo/
        ├── LocalDbContext.cs            ← DbContext SQLite (catálogos + sync queue)
        ├── Entities/                    ← Entidades locales
        │   ├── VisitaLocal.cs
        │   ├── SyncQueueItem.cs
        │   ├── ClienteLocal.cs          ← Cache readonly
        │   └── GestorLocal.cs           ← Cache readonly
        └── Migraciones/
```

---

## 3. Modelo de Datos Local (SQLite)

```csharp
// --- Catálogos (readonly cache, se descargan completos en sync inicial) ---
ClienteLocal       ← Id, Nombre, Latitud, Longitud, Direccion, Telefono, RadioGeocercaMetros, Activo
GestorLocal        ← Id, Nombre, Email, Telefono, Activo
ConfigLocal        ← Key, Value (parametros generales cacheados)
PermisoLocal       ← Recurso, Accion (permisos del gestor offline)

// --- Operaciones (offline-first, cola bidireccional) ---
VisitaLocal
├── Id (Guid), ClienteId, GestorId
├── Inicio (DateTimeOffset), Fin (DateTimeOffset?)
├── LatitudInicio, LongitudInicio, LatitudFin?, LongitudFin?
├── DentroGeocerca (bool), RadioGeocercaMetros (double)
├── Observaciones, Estado (Pendiente|EnCurso|Completada|Cancelada)
├── ServerUpdatedAt (DateTimeOffset?)     ← Para detectar cambios del servidor
└── Sync metadata: IsSynced, SyncHash, CreatedAt, UpdatedAt

SyncQueueItem
├── Id (Guid)
├── EntityType (string)        ← "Visita", "Pago", etc.
├── EntityId (Guid)            ← Id de la entidad afectada
├── Operation (Create|Update|Delete)
├── PayloadJson                ← Serialización completa de la entidad
├── ServerVersion (string?)    ← Hash/ETag del server para conflicto
├── RetryCount (int)
├── ErrorMessage
├── CreatedAt
└── LastAttemptAt
```

---

## 4. Flujo de Sincronización

### 4.1 Sync de Catálogos (Stepper Visual) — Inspirado en `CargarCatalogosComponent.razor`

MudStepper vertical, paso a paso, con reintentos y conteo de registros.

```
Pantalla "Sincronizando..."
┌─────────────────────────────────────────┐
│  ▲ Sincronización de Catálogos          │
│  ┌─✔ Clientes (1,230 reg)              │
│  ├─🔵 Gestores (45 reg) ← loading      │
│  ├─⏳ Parámetros...                    │
│  ├─○ Permisos de Usuario               │
│  ├─○ Tipos de Cambio                   │
│  └─○ Finalizado                        │
│                                         │
│  [🔄 Iniciar Sincronización]            │
│  [↻ Recargar Clientes]                  │
└─────────────────────────────────────────┘
```

**Pasos del stepper (configurables por parámetro):**

| Paso | Descripción | Parámetro |
|------|-------------|-----------|
| Clientes | Cartera de clientes del gestor | `CargarClientes` |
| Gestores | Gestores de cobranza | `CargarGestores` |
| PermisosUsuario | Permisos del gestor logueado | `CargarPermisosUsuario` |
| Parametros | Parámetros generales | `CargarParametros` |
| TiposCambio | Tipos de cambio | `CargarTiposCambio` |
| Monedas | Catálogo de monedas | `CargarMonedas` |
| Clasificaciones | Clasificaciones de cliente | `CargarClasificaciones` |

**Mecanismo (como en el ejemplo):**
```csharp
// Cada paso sigue el patrón SincronizarCatalogoAsync<T>:
// 1. Llamar API → GET /api/catalog/{type}?since=timestamp
// 2. Guardar en SQLite (UPSERT)
// 3. Cargar en IDataServices (memoria)
// 4. Mostrar conteo de registros en el stepper
// Si falla → reintento (max 2), si persiste → error en ese paso, continúa al siguiente
// SemaphoreSlim(1,1) para acceso concurrente a SQLite
// CancellationTokenSource con timeout global (ej. 2 min)
```

### 4.2 Sync de Operaciones (Bidireccional, Background + Manual)

```
MAUI                                      SERVER
──────────────────────────────────────────────────
PUSH (cola local → servidor)
1. SELECT * FROM SyncQueue ORDER BY CreatedAt
2. POST /api/sync/push { items }
3. Server procesa:
   → Para cada item: valida, aplica (create/update/delete)
   → Si conflicto (ServerUpdatedAt != expected): devuelve serverVersion
   → SignalR → notifica Torre de Control
4. MAUI recibe respuesta:
   → items accepted → DELETE FROM SyncQueue
   → items conflict → reemplaza local con serverVersion, marca resuelto

PULL (servidor → local, cambios desde última sync)
1. GET /api/sync/pull?since=LastSyncAt&entities=visita,cliente
2. MAUI recibe cambios:
   → Si UpdatedAt > local.UpdatedAt → UPSERT en SQLite
   → Si deleted list → DELETE local
3. Actualiza IDataServices en memoria (solo si la UI lo requiere)

BACKGROUND
- SyncBackgroundService ejecuta push+pull cada 15 min si hay red
- ConnectivityBackgroundService monitorea cambios de red → dispara sync inmediato al reconectar
```

---

## 5. Componentes Visuales a Crear

### 5.1 SyncStepper.razor (Basado en CargarCatalogosComponent.razor)

```razor
@* Props *@
[Parameter] public bool? CargarClientes { get; set; } = true;
[Parameter] public bool? CargarGestores { get; set; } = true;
[Parameter] public bool? CargarPermisosUsuario { get; set; } = true;
[Parameter] public bool? CargarParametros { get; set; } = true;
[Parameter] public bool? CargarTiposCambio { get; set; } = true;
[Parameter] public bool? CargarMonedas { get; set; } = true;
[Parameter] public bool? CargarClasificaciones { get; set; } = true;
[Parameter] public bool AutoStart { get; set; } = false;
[Parameter] public EventCallback OnSyncCompleted { get; set; }

@* Stepper vertical con MudStepper *@
<MudStepper Vertical ...>
  @foreach (var step in steps.Where(s => IsStepEnabled(s.Id)))
  {
    <MudStep Title="@step.Name" ...>
      @GetStepContent(step.Id)
    </MudStep>
  }
  <MudStep Title="Finalizado">
    @if (todoOk) "¡Sincronización completada!"
    else "Hubo errores..."
  </MudStep>
</MudStepper>

@* Botones *@
<MudButton OnClick="StartSynchronization" ...>Iniciar Sincronización</MudButton>
<MudButton OnClick="RecargarClientes" ...>Recargar Clientes</MudButton>
```

### 5.2 SyncStatus.razor (Indicador permanente en AppBar)

```razor
<MudIconButton Icon="@Icons.Material.Filled.Sync"
               Color="Color.Primary"
               Disabled="@_isSyncing"
               OnClick="OnManualSyncClick" />
<MudText Typo="Typo.caption">
  @if (_isSyncing) { "Sincronizando..." }
  else { $"Última sync: {_lastSync:HH:mm}" }
</MudText>
```

---

## 6. Mecanismo de Geolocalización + Geocerca

```csharp
// Cálculo: Fórmula Haversine
// Radio geocerca: desde Cliente.RadioGeocercaMetros o parámetro global (default 100m)
// Evaluación: distancia < radio → dentro de geocerca

public record GeocercaResult(
    bool DentroGeocerca,
    double DistanciaMetros,
    double RadioConfigurado
);
```

**Flujo de inicio de visita:**
1. Gestor pulsa "Iniciar visita" en la app MAUI
2. App captura GPS (`Plugin.Maui.Geolocation`)
3. Obtiene coordenadas del cliente desde `ClienteLocal` (cache SQLite)
4. Calcula distancia con Haversine vs `RadioGeocercaMetros` del cliente
5. Guarda `VisitaLocal` con resultado (DentroGeocerca, Latitud, Longitud, etc.)
6. Encola en `SyncQueue` con `Operation=Create`

---

## 7. Torre de Control (Web)

### 7.1 Dashboard Principal

| Componente | Tecnología | Descripción |
|------------|-----------|-------------|
| **Mapa en vivo** | Leaflet / MapLibre GL | Marcadores gestores (posición actual), clientes con geocerca (círculos), visitas activas |
| **Grid actividades** | MudBlazor + SignalR | Feed tiempo real: gestor inició/finalizó visita, entrada/salida de geocerca |
| **Detalle visita** | MudDialog / Drawer | Timeline visita: inicio → fin, duración, coordenadas, resultado geocerca |
| **Alertas** | MudAlert / MudNotification | Visita > X min sin cerrar, fuera de geocerca, gestor sin GPS |
| **Filtros** | MudSelect / MudDateRangePicker | Por gestor, supervisor, fecha, estado, cumplimiento geocerca |
| **Reporte visitas** | MudDataGrid + Export | Historial de visitas con métricas por gestor |
| **Reporte actividades** | MudDataGrid + Export | Resumen diario/semanal/mensual de actividad por gestor |
| **Recorrido** | Leaflet Polyline | Ruta del gestor en el mapa durante sus visitas del día |

### 7.2 API Endpoints (implementados en Fase D de Rutas de Cobro)

```http
GET /api/rutasvisita/activas       ✅ Lista de visitas en curso (mapa en vivo) — política Visitas.ControlTower
GET /api/rutasvisita/estadisticas  ✅ KPIs (rutas/visitas en curso, completadas hoy, % geocerca, cobros, alertas, gestores en campo)
GET /api/rutasvisita/{rutaId}/recorrido ✅ Puntos GPS de las visitas de una ruta
GET /api/torre-control/token       ✅ Web Server: accessToken + hubUrl para el hub (cookie / fetch / SecureStorage)
GET /api/visitas/historial         ⏳ Fase 8
GET /api/visitas/{id}              ⏳ Fase 8
GET /api/gestores/ubicacion        ⏳ Fase 8
GET /api/reportes/visitas|actividades ⏳ Fase 8

WebSocket / SignalR Hub /hubs/visitas (✅, grupos por tenant):
- VisitaIniciada ✅      - VisitaFinalizada ✅
- AlertaGeocerca ✅      - AlertaVisitaProlongada ✅ (VisitaProlongadaBackgroundService)
```

### 7.3 Página de Torre de Control (Nueva en UI.Shared/Pages/Admin)

```razor
@page "/torre-control"
@attribute [Authorize(Policy = "Visitas.ControlTower")]

<MudContainer MaxWidth="MaxWidth.False">
  <MudText Typo="Typo.h4">Torre de Control</MudText>

  @* Fila 1: Mapa + Alertas *@
  <MudGrid>
    <MudItem xs="12" md="8">
      <div id="map" style="height: 500px;"></div>  @* Leaflet map *@
    </MudItem>
    <MudItem xs="12" md="4">
      <MudAlert ...>Alertas en vivo (SignalR)</MudAlert>
    </MudItem>
  </MudGrid>

  @* Fila 2: Grid de actividad en vivo *@
  <MudDataGrid Items="@_actividades" ...>
    <Columns>
      <PropertyColumn Property="x => x.Gestor" Title="Gestor" />
      <PropertyColumn Property="x => x.Cliente" Title="Cliente" />
      <PropertyColumn Property="x => x.Inicio" Title="Inicio" />
      <PropertyColumn Property="x => x.DentroGeocerca" Title="Geocerca">
        <CellTemplate>
          @if (context.Item.DentroGeocerca)
            { <MudIcon Icon="@Icons.Material.Filled.CheckCircle" Color="Color.Success" /> }
          else
            { <MudIcon Icon="@Icons.Material.Filled.Warning" Color="Color.Warning" /> }
        </CellTemplate>
      </PropertyColumn>
    </Columns>
  </MudDataGrid>
</MudContainer>

@* JSInterop para Leaflet *@
@code {
  [Inject] IJSRuntime JS { get; set; }
  // Inicializar mapa, marcadores, círculos geocerca, SignalR connection
}
```

---

## 8. Permisos para MAUI y Torre de Control

Los permisos existentes en `RegisterService.cs` cubren la mayoría. Añadir:

| Permiso | Recurso | Acción | Descripción |
|---------|---------|--------|-------------|
| `Visitas.MenuView` | Visitas | MenuView | Ver menú de visitas en MAUI |
| `Visitas.Read` | Visitas | Read | Listar visitas propias |
| `Visitas.ReadAll` | Visitas | ReadAll | Listar todas las visitas (supervisor) |
| `Visitas.Start` | Visitas | Start | Iniciar una visita |
| `Visitas.Finish` | Visitas | Finish | Finalizar una visita |
| `Visitas.ControlTower` | Visitas | ControlTower | Acceder a Torre de Control web |
| `Visitas.GeocercaOverride` | Visitas | GeocercaOverride | Ignorar alerta de geocerca |
| `Sync.Manual` | Sync | Manual | Botón de sincronización manual |
| `Reportes.Visitas` | Reportes | Visitas | Ver reportes de visitas |
| `Mapa.VerRecorrido` | Mapa | VerRecorrido | Ver recorrido del gestor en mapa |

---

## 9. Fases de Implementación

### Fase 0: Fundación — SQLite + Catálogos + SyncStepper

**Objetivo:** App MAUI funcional offline con catálogos cacheados y stepper visual de sincronización.

- [x] **0.1** Agregar paquete `Microsoft.EntityFrameworkCore.Sqlite` al proyecto MAUI
- [x] **0.2** Crear entidades locales (`ClienteLocal`, `GestorLocal`, `ConfigLocal`, `PermisoLocal`)
- [x] **0.3** Crear `LocalDbContext.cs` con DbSets + `EnsureCreated()`
- [x] **0.4** Crear `IDataServices` singleton + `DataServices` implementación
- [x] **0.5** Crear `ICatalogSyncService` + `CatalogSyncService` (descarga API → SQLite → memoria)
- [x] **0.6** Crear `SyncStepper.razor` (MudStepper vertical, pasos configurables, reintentos, timeout, conteo registros)
- [x] **0.7** Endpoints `GET /api/{clientes|gestores-cobranza|parametros|tiposcambio|auth/me}` — ya existían en API
- [x] **0.8** Post-login redirect a `/sync` en MAUI (`IFormFactor`), `SyncPage.razor` con `AutoStart=true`
- [x] **0.9** `SyncStatus.razor` en AppBar (solo visible en MAUI), navega a `/sync`

### Fase 1: Visitas Offline + GPS + Geocerca

**Objetivo:** Gestor puede iniciar/finalizar visitas offline con captura GPS y validación de geocerca.

- [ ] **1.1** Agregar `Plugin.Maui.Geolocation` al proyecto MAUI
- [ ] **1.2** Crear entidad `VisitaLocal` + migración SQLite
- [ ] **1.3** Crear `SyncQueueItem` + migración SQLite
- [ ] **1.4** Crear `IGeolocationService` (Plugin.Maui.Geolocation + Haversine)
- [ ] **1.5** Crear `IVisitService` (CRUD local + encolar en SyncQueue)
- [ ] **1.6** UI: página de visitas con botón "Iniciar Visita" / "Finalizar Visita"
- [ ] **1.7** Captura GPS + cálculo geocerca al iniciar visita
- [ ] **1.8** Persistencia local + cola de sincronización

### Fase 2: Sync Operaciones (Bidireccional + Background)

**Objetivo:** Las visitas y operaciones offline se sincronizan automáticamente cuando hay internet.

- [ ] **2.1** `IOperationalSyncService` — push/pull endpoints
- [ ] **2.2** `POST /api/sync/push` en API (recibir cola, resolver conflictos LWW)
- [ ] **2.3** `GET /api/sync/pull?since=timestamp` en API (devolver cambios)
- [ ] **2.4** `SyncBackgroundService` — cada 15 min si hay red
- [ ] **2.5** `ConnectivityBackgroundService` — detectar reconexión y disparar sync
- [ ] **2.6** Integrar SignalR en MAUI para recibir notificaciones push del servidor

### Fase 3: Torre de Control Web  `(base Fase D ✅; dashboard completo en Fase 8)`

**Objetivo:** Dashboard web con mapa en tiempo real, feed de actividades y alertas.

- [x] **3.1** Agregar Leaflet/MapLibre al proyecto Web (Leaflet 1.9.4 en shells Web y MAUI)
- [x] **3.2** Página `TorreControl.razor` (mapa + KPIs + feed) en `UI.Shared`
- [x] **3.3** SignalR Hub en API (`VisitaHub.cs`, `/hubs/visitas`)
- [x] **3.4** API endpoints de visitas activas/estadísticas/recorrido (`/api/rutasvisita/...`)
- [ ] **3.5** Geocercas en mapa (círculos alrededor de clientes)
- [x] **3.6** Recorrido de la ruta en mapa (Leaflet Polyline)
- [x] **3.7** Alertas en tiempo real (SignalR → feed)
- [ ] **3.8** Filtros por gestor, fecha, estado, geocerca

### Fase 4: Reportes + Pulido

- [ ] **4.1** Reporte de visitas (duración promedio, % dentro geocerca, por gestor/supervisor)
- [ ] **4.2** Reporte de actividades (resumen diario/semanal/mensual)
- [ ] **4.3** Configuración de radio geocerca por cliente/empresa
- [ ] **4.4** UI de resolución de conflictos de sync
- [ ] **4.5** Pruebas de integración offline→online→offline
- [ ] **4.6** Pruebas en dispositivo real (Android/iOS)

---

## 10. Decisiones Técnicas

| Tema | Decisión | Razón |
|------|----------|-------|
| **SQLite ORM** | EF Core | Migraciones, LINQ, mismo patrón que Postgres en servidor |
| **Sync catálogos** | Reemplazo completo + stepper | Catálogos son pequeños (<5000 reg), simplicidad > delta |
| **Sync operaciones** | Push/Pull incremental + cola | Volumen bajo, necesita merge fino por conflicto |
| **Conflictos** | Last-write-wins + hash (ServerUpdatedAt) | Simple, predecible, suficiente para visitas |
| **Cache UI** | `IDataServices` singleton | Mismo patrón que ejemplo; evita queries repetitivas a SQLite |
| **GPS** | Foreground al iniciar visita | Balance batería/precisión, no tracking continuo |
| **Geocerca** | Haversine + radio por cliente | Simple, sin depender de APIs de mapas |
| **Mapa web** | Leaflet (JSInterop) | MVP; MapLibre si >500 marcadores |
| **Tiempo real** | SignalR | Ya usado en Auth, mismo patrón |
| **Auth offline** | JWT en SecureStorage + refresh | Access token con expiración larga para sesión offline |
| **Permisos offline** | Cache `PermisoLocal` en SQLite | Evita llamadas API cuando no hay red |

---

## 11. Estructura de Carpetas a Crear en MAUI

```
Mikaela.Prestamos.UI\Mikaela.Prestamos.UI\
├── Services\
│   ├── Existente/
│   │   ├── FormFactor.cs
│   │   ├── MauiApiService.cs
│   │   ├── MauiAuthMessageHandler.cs
│   │   └── MauiAuthService.cs
│   └── Nuevos (Fase 0) ✅/
│       ├── IDataServices.cs             ← Interface
│       ├── DataServices.cs              ← Singleton cache en memoria
│       ├── ICatalogSyncService.cs       ← Interface
│       └── CatalogSyncService.cs        ← Descarga API → SQLite → memoria
│   └── Pendientes (Fase 1+)/
│       ├── OperationalSyncService.cs    ← IOperationalSyncService
│       ├── GeolocationService.cs        ← IGeolocationService
│       ├── VisitService.cs             ← IVisitService
│       └── ConnectivityHelper.cs       ← Utilidad de red
├── Background/ (Pendiente Fase 2)
│   ├── SyncBackgroundService.cs
│   └── ConnectivityBackgroundService.cs
├── Components/
│   ├── SyncStepper.razor ✅            ← MudStepper vertical (inspirado en CargarCatalogosComponent)
│   ├── SyncPage.razor ✅               ← Página /sync con AutoStart
│   └── Shared/ (ya existía)
│       └── SyncStatus.razor ✅         ← Indicador en AppBar (solo MAUI)
├── Data/
│   ├── LocalDbContext.cs ✅            ← EF Core SQLite
│   ├── Entities/
│   │   ├── ClienteLocal.cs ✅
│   │   ├── GestorLocal.cs ✅
│   │   ├── ConfigLocal.cs ✅
│   │   ├── PermisoLocal.cs ✅
│   │   ├── VisitaLocal.cs (Pendiente Fase 1)
│   │   └── SyncQueueItem.cs (Pendiente Fase 1)
│   └── Migraciones/ (Pendiente)
└── Platforms/                           ← Sin cambios (Android, iOS, Windows)
```

---

## 12. Archivos Creados (Fase 0)

### MAUI Project (`Mikaela.Prestamos.UI`)

| Archivo | Descripción |
|---------|-------------|
| `Data\LocalDbContext.cs` | EF Core SQLite DbContext (Clientes, Gestores, Configs, Permisos) |
| `Data\Entities\ClienteLocal.cs` | Cache local de clientes (incluye Latitud, Longitud, RadioGeocerca) |
| `Data\Entities\GestorLocal.cs` | Cache local de gestores |
| `Data\Entities\ConfigLocal.cs` | Cache local de parámetros (Key-Value) |
| `Data\Entities\PermisoLocal.cs` | Cache local de permisos del usuario |
| `Services\IDataServices.cs` | Interface para cache en memoria |
| `Services\DataServices.cs` | Implementación singleton (evento DataChanged) |
| `Services\ICatalogSyncService.cs` | Interface + CatalogSyncResult DTO |
| `Services\CatalogSyncService.cs` | Sync: GET API → UPSERT SQLite → Set en DataServices |
| `Components\SyncStepper.razor` | MudStepper vertical con pasos, loading, conteo, reintentos |
| `Components\SyncPage.razor` | Página `/sync` con AutoStart, redirect a `/dashboard` al finalizar |

### Shared Project (`Mikaela.Prestamos.UI.Shared`)

| Archivo | Descripción |
|---------|-------------|
| `Components\SyncStatus.razor` | Botón sync en AppBar (solo visible en MAUI via IFormFactor) |

### Modificaciones

| Archivo | Cambio |
|---------|--------|
| `Mikaela.Prestamos.UI.csproj` | Added `Microsoft.EntityFrameworkCore.Sqlite 10.0.0` |
| `MauiProgram.cs` | Added `AddDbContextFactory<LocalDbContext>`, `IDataServices`, `ICatalogSyncService` |
| `Pages\Login.razor` | Added `IFormFactor`, redirect a `/sync` en MAUI, `/dashboard` en web |
| `Layout\MainLayout.razor` | Added `<SyncStatus />` en AppBar |

---

## 13. Próximos Pasos (Siguiente: Fase 1)

1. ✅ Explorar proyecto Mikaela.Prestamos (ya existe: domain, api, shared, maui)
2. ✅ Registrar roadmap actualizado en README
3. ✅ **Fase 0 completa (100%)** — SQLite + Catálogos + SyncStepper
4. **⬅️ Siguiente: Fase 1 — Visitas Offline + GPS + Geocerca**

```
Estado actual: ██████████ 90% — Fase 0 completada ✅ + Torre de Control base (Fase D de Rutas) ✅
Fase 0:      ██████████ SQLite + Catálogos + SyncStepper ✅
Fase 1:      ░░░░░░░░░░ Visitas + GPS + Geocerca (siguiente)
Fase 2:      ░░░░░░░░░░ Sync bidireccional + Background
Fase 3:      ██████████ Torre de Control base (mapa + hub + KPIs + feed) ✅ — dashboard completo en Fase 8
Fase 4:      ░░░░░░░░░░ Reportes + Pulido
```
