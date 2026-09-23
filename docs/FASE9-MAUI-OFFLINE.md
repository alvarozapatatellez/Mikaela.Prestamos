# Fase 9 — MAUI Offline-First

| Campo | Valor |
|-------|-------|
| **Estado** | En planificación / inicio de implementación |
| **Proyecto** | `Mikaela.Prestamos.UI` (MAUI Blazor Hybrid) |
| **Repositorio relacionado** | `MerakodeSoft/Mikaela.Prestamos` |
| **Documento histórico técnico** | [ROADMAP-MAUI-TORRE-CONTROL.md](./ROADMAP-MAUI-TORRE-CONTROL.md) |
| **Origen** | Punto 7.4 de la Fase 7 (Rutas de Cobro) movido a fase propia por su alcance |

## Estado de Implementación

| # | Tema | Estado |
|---|------|--------|
| 9.1 | Arquitectura offline (SQLite, entidades, cola de sync, servicios base, background sync) | ✅ Base implementada |
| 9.2 | Visitas offline (inicio/fin con GPS, geocerca local, firma/foto) | 🚧 Implementación inicial; las páginas `/mis-rutas` y `/rutas/{id}/ejecutar` ya usan el decorador offline. Pantalla `/rutas` ahora renderiza tarjetas en móvil y filtra solo las rutas del gestor cuando no tiene `Rutas.Manage`. Actividades de visita congruentes con el propósito (Desembolso solo en `PendienteDesembolso`, sin "Registrar pago" para visitas de desembolso, Verificación de Garantía y Georreferencia siempre); diálogos dedicados `GeorreferenciaDialog` (GPS nativo + mapa Leaflet con pin ajustable, `POST .../georreferencia` actualiza la ubicación del cliente) y `VerificacionGarantiaDialog`; GPS nativo (`IGpsService`) en todos los diálogos de actividad. |
| 9.3 | Sync pull/push (rutas del día, visitas, pagos) | 🚧 Pull de rutas + push de visitas/pagos/rutas implementado |
| 9.4 | Captura de clientes offline | 🚧 Implementada con reconciliación de conflictos y fotos en el sync (ver detalle abajo). Falta: validación E2E en Android */ |
| 9.5 | Recorrido optimizado | 🚧 Modo "recorrido tipo Waze" implementado (lista-primero con "Ver mapa" a pantalla completa, tarjeta del pin seleccionado con botón "Navegar" al punto exacto, GPS nativo con permiso/validación, chooser Waze/Google Maps cuando hay conexión, línea de guía interna, sugerido por cercanía y fallback con el mapa interno sin internet); falta el mapa offline |
| 9.6 | Dashboard del gestor | 🚧 Dashboard `/gestor` (Inicio.razor) con KPIs del día, ruta activa, pendientes de sync y acciones. Se agregaron **visitas canceladas** y **clientes nuevos capturados** (offline-first sobre BD local). */ |
| 9.7 | Impresión Bluetooth | 🚧 Implementado: `IImpresionService` + `MauiImpresionService` (Bluetooth Classic SPP nativo Android) + `GeneradorEscPos` + botón "Imprimir" en el recibo. Falta probar en dispositivo con impresora real. */ |
| 9.8 | Validación móvil | 🔜 Pendiente |
| 9.9 | Solicitudes de crédito offline | ✅ Implementado: creación offline con bienes de garantía y evidencia fotográfica, listado cards con estado de sync, vista detalle y export/import de backup. |
| 9.10 | Backup/export-import de solicitudes locales | ✅ Implementado: JSON compartible vía Share/FilePicker, migración idempotente del esquema SQLite. |
| 9.11 | Persistencia de tema oscuro | ✅ Implementado: `IThemeService` + `MauiThemeService` guarda la preferencia por usuario en `Preferences`. |
| 9.12 | UX offline sin errores | ✅ Implementado: Dashboard, MisSolicitudes, MisRutas y Rutas manejan modo offline sin mensajes de error de conexión; fallback de gestores cuando no hay permiso `Gestores.Read`. |

---

## 1. Objetivo

Permitir que el gestor de campo ejecute su jornada de cobro **sin conexión a internet** usando la app MAUI Blazor Hybrid:

- Descargar al dispositivo las rutas, visitas, clientes y catálogos necesarios antes de salir.
- Ejecutar visitas con GPS, geocerca, duración, resultado, firma y foto de forma local.
- Registrar pagos y capturar nuevos clientes offline.
- Sincronizar automáticamente (y manualmente) con la API cuando se recupere la conexión.
- Ofrecer recorrido optimizado, dashboard del gestor e impresión de recibos vía Bluetooth.

La meta es que el gestor no dependa de la red móvil para cobrar, visitar clientes o capturar prospectos.

---

## 2. Alcance Ampliado (Fase 9)

| # | Tema | Descripción |
|---|------|-------------|
| 9.1 | **Arquitectura offline** | SQLite local, cola de sync, resolución de conflictos, versionado de registros. |
| 9.2 | **Visitas offline** | Inicio/fin de visita con GPS, geocerca (Haversine), duración, resultado, firma/foto. |
| 9.3 | **Sincronización pull/push** | Descargar rutas/visitas/clientes del día; subir visitas completadas, pagos y nuevos clientes. |
| 9.4 | **Captura de clientes offline** | Formulario básico de solicitud/cliente + fotos de documento/local; sync posterior. |
| 9.5 | **Recorrido optimizado** | Mapa del recorrido con visitas ordenadas y numeradas, siguiente visita pendiente, navegación a Waze/Google Maps; mapa offline/cacheado pendiente. |
| 9.6 | **Dashboard del gestor** | Tarjetas: visitas pendientes/realizadas, cobro del día, clientes nuevos, estado de sync. |
| 9.7 | **Impresión de recibos Bluetooth** | Impresión térmica de recibos de pago en impresoras portátiles Bluetooth (esc-pos). |
| 9.8 | **Rendering móvil** | Validar que Cobranza, Rutas y las nuevas pantallas se vean bien en tablet/teléfono. |
| 9.9 | **Solicitudes de crédito offline** | Crear solicitudes de crédito sin conexión, con bienes de garantía y fotos de documentos; listado, vista detalle y sync push. |
| 9.10 | **Backup de solicitudes locales** | Exportar/importar solicitudes locales a JSON para no perder datos entre reinstalaciones. |
| 9.11 | **Persistencia de tema oscuro** | Recordar la preferencia de modo oscuro/claro por usuario en el dispositivo. |
| 9.12 | **UX offline** | Pantallas que consultan servidor no muestren errores de conexión cuando no hay red; usen datos locales o mensajes informativos. |

> **Fuera de alcance de Fase 9 (ya entregado en Fases 7-8):** Torre de Control web, generación automática de rutas, hub SignalR, mapa Leaflet web, actividades dinámicas de visita y pago en línea.

---

## 3. Arquitectura General

```
MAUI Device
├── SQLite (EF Core o sqlite-net)
│   ├── Catálogos cacheados (Clientes, Gestores, Config, Permisos)
│   ├── Operaciones locales (RutaLocal, VisitaLocal, PagoLocal, ClienteProspectoLocal)
│   └── SyncQueueItem (cola de cambios pendientes)
├── Servicios MAUI
│   ├── ILocalDbContext / LocalDbContext
│   ├── ICatalogoSyncService        → pull de catálogos
│   ├── IOperacionSyncService       → push/pull de operaciones
│   ├── IConnectivityMonitor        → red disponible / OfflineMode
│   ├── IGeolocationService         → GPS + geocerca
│   ├── IRecorridoService           → orden de visitas
│   ├── IImpresionService           → Bluetooth ESC/POS
│   └── IDataServices               → cache en memoria singleton
├── Background
│   ├── SyncBackgroundService       → intento de sync cada 15 min
│   └── ConnectivityBackgroundService → detecta reconexión
└── UI (Blazor Hybrid)
    ├── /sync                       → stepper de sincronización
    ├── /mis-rutas                  → rutas del día (offline)
    ├── /rutas/{id}/ejecutar        → ejecución de visitas offline
    ├── /clientes/nuevo             → captura offline de cliente
    ├── /recorrido                  → mapa/orden del día
    └── /dashboard-gestor           → KPIs del día
```

---

## 4. Modelo de Datos Local (SQLite)

### 4.1 Catálogos (cache readonly, descarga completa)

```csharp
ClienteLocal
├── Id (Guid), Nombre, Direccion, Telefono
├── Latitud, Longitud, RadioGeocercaMetros
├── SaldoPendiente, CuotaVencida
└── Activo, LastSyncAt

GestorLocal
├── Id (Guid), Nombre, Email, Telefono, Activo

ConfigLocal
├── Key (string), Value (string)

PermisoLocal
├── Recurso (string), Accion (string)
```

### 4.2 Operaciones (offline-first)

```csharp
RutaLocal
├── Id (Guid), ServerRutaId (Guid?)
├── Nombre, Fecha, GestorId
├── Estado (Programada|EnCurso|Completada|Cancelada)
└── IsSynced, SyncHash, UpdatedAt

VisitaLocal
├── Id (Guid), ServerVisitaId (Guid?)
├── RutaLocalId, ClienteLocalId, PrestamoLocalId?
├── Orden, Estado (Pendiente|EnCurso|Completada|Cancelada)
├── Inicio (DateTimeOffset?), Fin (DateTimeOffset?)
├── LatitudInicio, LongitudInicio, LatitudFin, LongitudFin
├── DentroGeocerca (bool?), DistanciaGeocercaMts (double?)
├── Resultado, PersonaContacto, Observaciones
├── FirmaBase64, EvidenciaFotograficaBase64
├── ActividadIdsJson, PagoLocalId?
├── IsSynced, SyncHash, UpdatedAt

PagoLocal
├── Id (Guid), ServerPagoId (Guid?)
├── VisitaLocalId, PrestamoLocalId
├── Monto, FechaPago, MetodoPago
├── ReciboNumero, Observaciones
├── IsSynced, SyncHash, UpdatedAt

ClienteProspectoLocal
├── Id (Guid), ServerClienteId (Guid?)
├── Nombre, Identificacion, Telefono, Direccion
├── Latitud, Longitud
├── FotoDocumentoBase64, FotoLocalBase64
├── Estado (Pendiente|Syncronizado|Error)
└── IsSynced, SyncHash, UpdatedAt

SyncQueueItem
├── Id (Guid)
├── EntityType (string)        // "Visita", "Pago", "ClienteProspecto", "Ruta"
├── EntityId (Guid)            // Id local
├── Operation (Create|Update|Delete)
├── PayloadJson
├── ServerVersion (string?)    // hash/ETag
├── RetryCount, ErrorMessage
├── CreatedAt, LastAttemptAt
└── Priority (int)             // pagos > visitas > clientes
```

---

## 5. Sincronización

### 5.1 Pull (descargar del servidor)

| Fuente | Endpoint | Cuándo |
|--------|----------|--------|
| Clientes asignados / cartera | `GET /api/clientes/mi-cartera` o similar | Sync inicial y matutina |
| Rutas del día por gestor | `GET /api/rutasvisita/gestor/{gestorId}?fecha=...` | Sync matutina / bajo demanda |
| Visitas de la ruta | Incluidas en el endpoint anterior | Sync matutina |
| Catálogos (actividades, parámetros) | `GET /api/actividades`, `GET /api/parametros` | Sync inicial y cada vez que cambien |

- Se guarda `ServerUpdatedAt` o `SyncHash` por registro.
- Si el servidor devuelve una versión más nueva, se sobreescribe la local.
- Si el local tiene cambios no sincronizados (`IsSynced=false`), se resuelve por reglas (§5.3).

### 5.2 Push (subir al servidor)

1. `SyncQueueItem` ordenados por `Priority` y `CreatedAt`.
2. Se intenta enviar cada operación a la API.
3. Si es exitoso, se actualiza `ServerXxxId`, `IsSynced=true` y se elimina el item de la cola.
4. Si falla, se incrementa `RetryCount`, se guarda `ErrorMessage` y se reintenta en el próximo ciclo.
5. Pagos deben ser **idempotentes** por referencia única (`ReciboNumero` o `IdempotencyKey`) para evitar doble cobro.

### 5.3 Resolución de Conflictos

| Escenario | Regla |
|-----------|-------|
| Visita modificada offline y en servidor | Gana offline para campos de evidencia (GPS, firma, foto); servidor gana para estado administrativo. |
| Pago creado offline y ya existe en servidor (misma referencia) | Se reconcilia IDs, no se crea duplicado. |
| Cliente prospecto offline colisiona con cliente existente | Se vincula al existente y se marca como sincronizado. |
| Ruta del día cerrada en servidor mientras el gestor aún trabaja offline | Se permite terminar visitas offline; al sync se notifica al gestor si hay discrepancia. |

---

## 6. Flujo de Uso del Día

```
1. Mañana (con wifi): gestor abre app → pantalla /sync
   → Pull de rutas, visitas, clientes y catálogos.
2. Sale a campo (offline):
   → Abre /mis-rutas, inicia la ruta.
   → Sigue /rutas/{id}/ejecutar: inicia visita → GPS/geocerca → cobra → firma/foto → completa.
   → Si captura nuevo cliente: /clientes/nuevo guarda local.
   → Si imprime recibo: /impresion bluetooth ESC/POS.
3. Recupera conexión:
   → SyncBackgroundService detecta red e intenta push.
   → /sync muestra stepper con estado de cada cola.
4. Supervisor en web:
   → Ve visitas/pagos sincronizados en tiempo real (Torre de Control Fase 8).
```

---

## 7. Plan de Implementación por Sub-fase

### 9.1 Arquitectura offline
- [ ] Elegir ORM SQLite (`sqlite-net` ligero vs EF Core SQLite). Recomendación inicial: **sqlite-net** para simplicidad en MAUI.
- [ ] Crear `LocalDb` y entidades locales.
- [ ] Crear `SyncQueueItem` y servicio `IOperacionSyncService`.
- [ ] Implementar `IConnectivityMonitor` con `Connectivity.Current`.
- [ ] Agregar indicador de sync en AppBar (`SyncStatus.razor`).

### 9.2 Visitas offline
- [ ] Implementar `IGeolocationService` con `Microsoft.Maui.Devices.Sensors.Geolocation`.
- [ ] Validar geocerca local con Haversine (reutilizar lógica de `IGeoService`).
- [ ] Permitir iniciar/completar visita offline guardando en `VisitaLocal`.
- [ ] Capturar firma y foto en base64 localmente.
- [ ] Reutilizar `/rutas/{id}/ejecutar` de `UI.Shared` adaptando servicios a local.

### 9.3 Sincronización pull/push
- [ ] Endpoints/API: asegurar que existan DTOs ligeros para descarga masiva de rutas/visitas/clientes.
- [ ] `ICatalogoSyncService`: descarga clientes, gestores, actividades, parámetros.
- [ ] `IOperacionSyncService`: push de `VisitaLocal`, `PagoLocal`, `ClienteProspectoLocal`.
- [ ] `SyncBackgroundService`: intento cada 15 min y al detectar reconexión.
- [ ] Pantalla `/sync` con stepper (similar a `CargarCatalogosComponent`).

### 9.4 Captura de clientes offline
- [x] Formulario `CaptarCliente.razor` en `/gestor/captar-cliente`: nombre, tipo de persona, documento, GPS, fotos.
- [x] Persistencia local: `MauiProspectoService` guarda `ClienteProspectoLocal` + encola `SyncQueueItem(EntityType="ClienteProspecto", Operation="Create", Priority=2)` y `ActividadGestorLocal`.
- [x] Push de sync: `OperacionSyncService.SubirClienteProspectoAsync` hace `POST /api/clientes` con `CreateClienteRequest`.
- [x] **Reconciliación de conflictos (409)**: cuando el servidor detecta un documento duplicado devuelve `409 Conflict` con el cliente existente en el cuerpo (`ClientesController.Create` + `FindByDocumentoAsync`). En el cliente, `SubirClienteProspectoAsync` captura el 409 (mediante `ApiStatusException<T>` expuesto por `ApiService`/`MauiApiService`), **vincula el prospecto al cliente existente** (guarda `ServerClienteId`, marca `Sincronizado`) y lo saca de la cola → se elimina el bucle infinito de reintentos. Regla del §5.3 ("Cliente prospecto offline colisiona → se vincula al existente") implementada.
- [x] **Fotos del prospecto en el sync**: la foto del **documento** se conserva como evidencia de la actividad "Captación de Cliente" (registro de gestión). La foto del **local/fachada** (`FotoLocalBase64`) se registra como una **segunda actividad de captación** con su propia evidencia, de modo que ambas fotos viajan al servidor por el canal offline-first de registros de gestión (sin cambio de esquema en BD).
- [ ] Falta verificar E2E en Android que ambas fotos lleguen como evidencias de registros de gestión.

### 9.5 Recorrido optimizado
- [x] **Modo "recorrido tipo Waze"** en `EjecutarRuta.razor`: la vista principal es la **lista de visitas** con botón **"Ver mapa"**; al pulsarlo el mapa Leaflet se abre a **pantalla completa** (overlay con botón para volver a la lista, encima del app bar y la barra inferior del gestor). Pines numerados por el orden de la ruta, polyline, leyenda de estados y posición GPS del gestor (`wwwroot/app.js` → `window.gestorMap`).
- [x] **Tarjeta del pin seleccionado**: al **tocar un marcador** aparece una tarjeta sobre el mapa con el nombre, dirección, distancia desde tu posición y el botón **"Navegar a este cliente"** (abre Waze/Google Maps a ese punto exacto), además de "Llegué — Iniciar visita". Con una visita en curso muestra "Completar visita". Sin selección muestra el **sugerido por cercanía**.
- [x] **Línea de guía interna**: al seleccionar un objetivo se dibuja una línea punteada desde tu posición GPS hasta el pin (útil sin internet).
- [x] **GPS nativo validado** (`IGpsService`/`MauiGpsService`): al iniciar ruta se solicita el permiso de ubicación y se verifica que el GPS esté activo; si falta permiso o está apagado, avisa y ofrece abrir ajustes.
- [x] **Navegación externa** con chooser de app: `MauiNavegacionService` detecta **Waze** (`waze://?ll=..&navigate=yes`) y **Google Maps** (`google.navigation:q=..`); si hay más de una se pregunta en `SeleccionarNavegacionDialog`, con fallback a Google Maps web. `WebNavegacionService` abre Google Maps en otra pestaña.
- [x] **Orden libre con sugerido**: el gestor elige qué cliente visitar; al completar, se sugiere el pendiente **más cercano a su posición** (Haversine) con opción de ir.
- [x] **Offline**: sin conexión se oculta el botón externo y se guía con el mapa interno (marcadores + línea de guía hacia el objetivo); iniciar/completar la visita sigue funcionando offline-first.
- [x] **Pago del gestor sin `Prestamos.Read`**: "Gestionar Pago" en la ruta ya no llama a `GET /api/prestamos/{id}` (403 para gestores). Nuevo endpoint con alcance `GET /api/rutasvisita/visitas/{agendaId}/prestamo` (política `Rutas.Read`) que valida que la visita pertenezca al gestor autenticado (o a un subordinado de su supervisor / `Rutas.ReadAll`) y devuelve el mismo `PrestamoDetalleDto`. `PagoFormDialog` recibe `AgendaId` (desde `EjecutarRuta` y `RutaVisitaDetalleDialog`) y carga el préstamo por ese canal; el path por `PrestamoId` se mantiene para administradores (p. ej. `Pagos.razor`). Sin conexión, la consulta del préstamo avisa que requiere conexión.
- [ ] Mapa offline: tiles cacheados para usar sin conexión (pendiente).

### 9.6 Dashboard del gestor
- [x] Pantalla `Inicio.razor` (`/gestor`) con `IGestorDashboardService` (`MauiGestorDashboardService`, offline-first sobre la BD local).
- [x] Saludo + fecha, tarjeta de **ruta en curso** (con "Continuar") o **ruta de hoy** ("Mis rutas").
- [x] KPIs del día: visitas **pendientes / en curso / realizadas / canceladas**, **recaudado hoy** (offline + sync, desde `Pago.MontoPagado`) y **clientes nuevos capturados** (prospectos de hoy).
- [x] Alerta de **pendientes de sync** + botón "Sincronizar" (con `IOfflineSyncService`).
- [x] Acciones rápidas (Mi Ruta, Registrar Pago, Captar Cliente, Nueva Solicitud, Cierre Diario, Sincronizar).
- [ ] Falta validar en dispositivos reales que los KPIs reflejen datos aún no sincronizados.

### 9.7 Impresión Bluetooth
- [x] `IImpresionService` (shared) + `NoOpImpresionService` (web); registro DI en MAUI, servidor Web y **cliente WASM** (`Mikaela.Prestamos.UI.Web.Client/Program.cs`; faltaba ahí y por eso el recibo web no abría: fallaba la inyección de `ICompartirArchivoService`/`IImpresionService`).
- [x] `MauiImpresionService`: conexión a impresoras por **Bluetooth Classic SPP (RFCOMM)** usando las APIs nativas de Android (`BluetoothAdapter` + `BluetoothSocket` + UUID SPP), enumeración de impresoras emparejadas, envío de bytes. Sin librerías NuGet externas. Permisos en `AndroidManifest.xml` (`BLUETOOTH_CONNECT`, etc.).
- [x] `GeneradorEscPos`: genera los bytes ESC/POS del recibo (cabecera empresa, N. recibo, fecha, cliente, monto, saldo, método pago, corte de papel) en ASCII para máxima compatibilidad.
- [x] UI: botón **"Imprimir"** en `ReciboPagoDialog` — en MAUI usa `ImpresoraPickerDialog` (impresora emparejada por Bluetooth); en Web imprime el ticket autocontenido vía iframe oculto + `appInterop.printIframe`. `EjecutarRuta` pasa datos estructurados del pago (monto, cliente, saldo) al imprimir.
- [ ] Falta probar en dispositivo Android con impresora térmica real (SPP).

### 9.8 Validación móvil
- [ ] Probar en Android (teléfono/tablet) y Windows.
- [ ] Ajustar layouts de Cobranza, Rutas y nuevas páginas para pantallas pequeñas.
- [ ] Validar scroll, botones táctiles y tamaño de fuente.

### 9.9 Solicitudes de crédito offline
- [x] `NuevaSolicitud.razor` (`/gestor/nueva-solicitud`): formulario completo con plan de pagos, bienes de garantía y evidencia fotográfica.
- [x] `MauiSolicitudGestorService.CrearAsync`: online directo; offline guarda `SolicitudCreditoLocal` + encola `SyncQueueItem(EntityType="SolicitudCredito")`.
- [x] `OperacionSyncService.SubirSolicitudCreditoAsync` envía bienes de garantía y documentos desde `BienesGarantiaJson`/`DocumentosJson`.
- [x] `MisSolicitudes.razor`: cards responsive con server + locales, filtros y acciones.
- [x] `SolicitudCreditoView.razor` + `VerSolicitud.razor`: detalle de solicitud server/local.
- [x] `Trazabilidad.razor`: indica estado de sync y permite sincronizar manualmente.

### 9.10 Backup y migración de datos locales
- [x] `LocalDbMigrationHelper`: migraciones idempotentes del esquema SQLite (columnas `BienesGarantiaJson`/`DocumentosJson`).
- [x] Exportar solicitudes locales a JSON vía `Share.RequestAsync`.
- [x] Importar solicitudes desde JSON vía `FilePicker`; se re-encolan para sync si están pendientes.

### 9.11 Persistencia de tema oscuro
- [x] `IThemeService` + `MauiThemeService` (Preferences por `UserId`) + `WebThemeService` (no-op).
- [x] `GestorLayout` y `MainLayout` cargan la preferencia al iniciar y la guardan al togglear.

### 9.12 UX offline sin errores
- [x] `MisSolicitudes.razor`: no llama al servidor offline; muestra banner informativo.
- [x] `Dashboard.razor`: mensaje claro cuando está offline y botón a `/gestor`; corrige `TabPanels` inválido.
- [x] `MisRutas.razor` y `Rutas.razor`: sin errores de conexión offline; ocultan acciones que requieren red.
- [x] `CatalogSyncService.SyncGestoresAsync`: fallback 403 → crea registro local del gestor autenticado.

---

## 8. Permisos y Consideraciones de Seguridad

- JWT se mantiene en `SecureStorage` (ya implementado).
- Permisos offline se cachean en `PermisoLocal`; la app puede validar localmente acciones frecuentes.
- Fotos/firmas en base64 pueden ocupar espacio; considerar compresión antes de sync.
- Pagos offline deben generar referencia idempotente y, al sync, validarse en servidor.

---

## 9. Dependencias de Otras Fases

| Fase | Qué se reutiliza |
|------|------------------|
| Fase 6 (Pagos UI) | `PagoService.RegistrarPagoAsync` para sync de pagos. |
| Fase 7 (Rutas) | `RutaVisitaService`, `GeneradorRutasCobroService`, endpoints `/api/rutasvisita`. |
| Fase 8 (Torre de Control) | Hub SignalR y mapa web reciben datos una vez sincronizados. |

---

## 10. Criterios de Aceptación

- [ ] App MAUI funciona sin red después de una sync matutina.
- [ ] Gestor puede iniciar/completar visita offline con GPS, geocerca, firma y foto.
- [ ] Pagos offline se registran localmente y se sincronizan sin duplicados.
- [ ] Nuevos clientes offline se guardan y sync como prospectos.
- [ ] Sync automático ocurre al recuperar conexión y cada 15 min.
- [ ] Dashboard muestra KPIs del día incluyendo datos aún no sincronizados.
- [ ] Recibo de pago se imprime vía Bluetooth.
- [ ] UI se renderiza correctamente en tablet y teléfono Android.

---

## 11. Próximos Pasos Inmediatos

1. ✅ Explorar estructura actual de `Mikaela.Prestamos.UI` y dependencias SQLite disponibles.
2. ✅ Agregar paquete SQLite y crear `LocalDb` con tablas iniciales (Ruta, Visita, Pago, ClienteProspecto, SyncQueue).
3. ✅ Implementar `IConnectivityMonitor` y `SyncStatus.razor`.
4. ✅ Extender `/sync` con stepper para catálogos + rutas del día + subir cambios.
5. ✅ Implementar descarga de "Mi ruta de hoy" y guardado local.
6. ✅ Adaptar `/mis-rutas` y `/rutas/{id}/ejecutar` para usar datos locales cuando no hay red (decoradores `OfflineRutaVisitaService` y `OfflineCatalogoService`).
7. ✅ Implementar inicio/fin de visita offline con GPS nativo y geocerca local.
8. ✅ Crear cola de sync para visitas completadas, pagos y cambios de ruta.
9. 🚧 **Validar flujo E2E** en dispositivo Android: sync matutina, ejecutar ruta offline, recuperar conexión y subir cambios.
10. ✅ Implementar captura de clientes offline (Fase 9.4) — ver detalle en §7/9.4 (incluye reconciliación 409 y fotos en el sync). Validación E2E queda 🚧.
11. 🚧 Implementar recorrido optimizado y dashboard del gestor (Fases 9.5-9.6). **9.5 parcial ✅**: modo "recorrido tipo Waze" (mapa + siguiente visita + navegación Waze/Google Maps). **9.6 ✅ (parcial)**: dashboard `/gestor` con KPIs del día, recaudado, clientes nuevos y sync.
12. ✅ Integrar impresión de recibos vía Bluetooth (Fase 9.7) — implementación lista (SPP nativo + ESC/POS + botón Imprimir); falta probar con impresora real.
