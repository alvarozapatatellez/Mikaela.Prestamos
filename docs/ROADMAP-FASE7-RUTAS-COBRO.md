# Roadmap Fase 7 — Rutas de Cobro Dinámicas

| Campo | Valor |
|-------|-------|
| **Caso de uso base** | [RUTAS-COBRO-DINAMICO.md](./RUTAS-COBRO-DINAMICO.md) |
| **Estado** | **En ejecución — Fases A, B, C, C.2 y D implementadas y verificadas E2E; flujo guiado de ejecución móvil-first (`/mis-rutas` + `/rutas/{id}/ejecutar`) implementado en `UI.Shared`; Torre de Control base rediseñada por pestañas (En vivo, Clientes, Histórico, Ruta por día)** |
| **Página web** | `/rutas`, `/mis-rutas`, `/rutas/{id}/ejecutar`, `/torre-control` (base para Fase 8) |
| **Permisos clave** | `Rutas.Read`, `Rutas.Manage`, `Rutas.ReadAll`, `Cobranza.Read`, `Cobranza.Manage`, `Visitas.*` (nuevos) |

---

## 1. Objetivo

Automatizar el cobro físico: generar rutas de visita desde las cuotas vencidas/próximas de cada gestor, optimizadas por proximidad geográfica; permitir ejecutar cada visita desde web y MAUI con evidencia (GPS, geocerca, duración, resultado, firma, foto); registrar el pago dentro de la visita; y exponer la información a la Torre de Control (Fase 8).

## 2. Fuera de Alcance (pendientes transversales)

| Pendiente | Aplica a | Dónde |
|-----------|----------|-------|
| Exportación PDF e impresión de recibos/visitas | **Todas las fases** | Fase 10 — Plantillas (PDF) |
| Dashboard completo de Torre de Control (mapa enriquecido, recorridos, reportes, filtros) | Fase 8 | TORRE-CONTROL.md |

> Estos pendientes **no bloquean** la Fase 7. Esta fase entrega los endpoints, hub SignalR y la vista por pestañas (En vivo, Clientes, Histórico, Ruta por día) que alimentan la Torre de Control; el dashboard enriquecido con reportes y tracking continuo queda en Fase 8.

---

## 3. Estado de Partida (inventario del código)

### Ya existe (se reutiliza)

| Componente | Detalle |
|-----------|---------|
| `IGeoService` / `GeoService` | Haversine (`CalcularDistancia` en km), `CrearPunto`, `BuscarEnRadio`. Base lista para geocerca. |
| `RutaVisitaService` | `CreateAsync`, `IniciarRutaAsync`, `CompletarRutaAsync`, `CancelarRutaAsync`, `IniciarVisitaAsync` (GPS inicio), `CompletarVisitaAsync` (GPS fin + notas), `ConfirmarVisitaAsync`. |
| `AgendaGestion` | Ya tiene `FechaInicio`, `FechaFin`, `FechaRealizada`, `UbicacionInicio`/`UbicacionFin` (Point), `Notas`, `Confirmada`, `RutaVisitaId`, `GestionCobranzaId`. |
| `RegistroGestion` | Ya tiene `Resultado`, `Notas`, `PersonaContacto`, `FirmaBase64`, `EvidenciaFotografica`, `Ubicacion` (Point). |
| `Cliente` | Tiene `Ubicacion` (Point con lat/long). |
| Catálogos | `EstadoRuta` (Programada/EnCurso/Completada/Cancelada), `EstadoAgenda` (Pendiente/EnCurso/Realizada/Cancelada), `TipoGestion`, `TipoVisita`. |
| UI | `Pages/Admin/Rutas.razor`, `RutaVisitaFormDialog.razor`, `RutaVisitaDetalleDialog.razor`, `CompletarVisitaDialog.razor`. |
| Servicios de pagos | `PagoService.RegistrarPagoAsync` + `AnularPagoAsync` (con `DetectChanges` y recálculo de saldo). |

### No existe / falta (a construir)

| Componente | Nota | Estado |
|-----------|------|--------|
| Campos de geocobra (ver §5) | `EsRutaCobroAutomatica`, `RadioGeocercaMts`, `RegistroGestionId`, `Resultado`/evidencia en visita | ✅ |
| `GeneradorRutasCobroService` | Agrupa cuotas por gestor/fecha y crea rutas + visitas | ✅ |
| `RutaCobroBackgroundService` | Programador diario del generador (hora configurable por tenant) | ✅ |
| `GeocercaService` | Validación dentro/fuera de geocerca (envuelve a `IGeoService`) + resultados de visita | ✅ |
| `VisitaEjecucionService` | Geocerca + duración + `RegistroGestion` automático al completar (absorbido en `RutaVisitaService`) | ✅ |
| `ZonaHorariaService` | Zona horaria del negocio para fechas de calendario y background | ✅ |
| `VisitaPagoService` | Pago vinculado a la visita | ✅ |
| `RutaEstadisticasService` | KPIs para Torre de Control | 🔜 |
| SignalR hub `/hubs/visitas` | Eventos en tiempo real | 🔜 |
| UI ejecución de ruta (tarjetas móvil-first `/rutas/{id}/ejecutar`), pago en visita y Mis Rutas | ✅ `RutaVisitaDetalleDialog` con pago; **flujo guiado** en `UI.Shared`: `/mis-rutas` (MisRutas.razor, auto-refresh 30 s) + `/rutas/{id}/ejecutar` (EjecutarRuta.razor: chips de actividades, botones inline, pago si `PrestamoId`, footer sticky) | ✅ |

---

## 4. Dependencias y Prerrequisitos

1. **Fase 6 cerrada** (Pagos UI): el pago dentro de la visita reutiliza `PagoService.RegistrarPagoAsync`.
2. **Coordenadas GPS** en `Cliente.Ubicacion` para poder optimizar y validar geocerca.
3. **Parámetros generales** nuevos: `RutaCobroTiempoMinimoVisitaMinutos` (default 3) y `RutaCobroRadioGeocercaMts` (default 100).
4. **Catálogo de resultados de visita**: `Atendido`, `No atendido`, `Pago acordado`, `Dirección errónea`, etc.
5. **Catálogo de permisos/menú**: alta de `Visitas.*` y su seeding (mismo mecanismo de inferencia de permisos ya usado).

---

## 5. Cambios de Modelo de Datos

> Estrategia de BD: el proyecto usa `EnsureCreated()` para BD nuevas (cubre estos campos). Para bases existentes se aplica el script `docs/sql/rutas_cobro_dinamico.sql` (ver §12). En desarrollo los campos se agregaron con `ALTER TABLE`.

| Entidad | Campo nuevo | Tipo | Nota |
|---------|-------------|------|------|
| `RutaVisita` | `EsRutaCobroAutomatica` | `bool` default false | Diferencia rutas manuales de las automáticas ✅ |
| `AgendaGestion` | `RegistroGestionId` | `Guid?` | Registro de gestión creado al finalizar ✅ |
| `AgendaGestion` | `Resultado`, `PersonaContacto`, `FirmaBase64`, `EvidenciaFotografica` | `string?` | Resultado y evidencia de la visita ✅ |
| `AgendaGestion` | `DentroGeocerca`, `DistanciaGeocercaMts` | `bool?` / `double?` | Validación de geocerca al iniciar ✅ |
| `Cliente` | `RadioGeocercaMts` | `int?` default 100 | Override por cliente de la geocerca ✅ |
| `RegistroGestion` | `AgendaGestionId` | `Guid?` | Relación inversa con la visita ✅ |
| `TipoGestion` | `ActivaParaVisita` | `bool` default true | Catálogo de actividades de visita ✅ |
| `Pago` | `AgendaGestionId` | `Guid?` | Visita que originó el pago (Fase C) ✅ |
| `AgendaGestion` | `PagoId` | `Guid?` | Pago registrado durante la visita (Fase C) ✅ |
| `RegistroGestion` | `PagoId` | `Guid?` | Referencia al pago cuando la visita cobró (Fase C) ✅ |

---

## 6. Fases de Implementación

### FASE A — Ciclo de vida de visita con geocerca, duración y RegistroGestion  `(README 7.1)`

**Objetivo:** las visitas existentes pasan a validar geocerca, calcular duración y generar `RegistroGestion` automáticamente.

- [x] **A.1** Migración de campos (§5): `Cliente.RadioGeocercaMts`, `AgendaGestion.RegistroGestionId/Resultado/FirmaBase64/EvidenciaFotografica/DentroGeocerca/DistanciaGeocercaMts`, `RegistroGestion.AgendaGestionId`.
- [x] **A.2** Nuevos parámetros generales (`RutaCobro.TiempoMinimoVisitaMinutos`, `RutaCobro.RadioGeocercaMts`, `RutaCobro.ResultadosVisita`, `RutaCobro.HoraGeneracion`, `Sistema.ZonaHoraria`) en seed.
- [x] **A.3** Catálogo de actividades de visita (seed `SeedActividadesVisita` + flag `TipoGestion.ActivaParaVisita`).
- [x] **A.4** `GeocercaService`: `EsDentro(ubicacionCliente, gpsInicio, radioMts)` usando `IGeoService.CalcularDistancia`.
- [x] **A.5** Extender `RutaVisitaService.IniciarVisitaAsync`: capturar y guardar `DentroGeocerca` + distancia (como advertencia, no bloqueo).
- [x] **A.6** Extender `RutaVisitaService.CompletarVisitaAsync`: recibir `Resultado` (validado), persona contacto, firma, foto; calcular duración (fin − inicio); crear `RegistroGestion` tipo "Visita" vinculado (`RegistroGestionId`) + uno por actividad adicional seleccionada (`ActividadIds`), todo en transacción, y persistir `FechaRealizada`.
- [x] **A.7** Endpoints de ejecución de visita en `RutasVisitaController` (iniciar/completar con nueva carga y devolviendo `AgendaGestionDto`).
- [~] **A.8** UI: `CompletarVisitaDialog` ampliado (resultado, actividades, firma, foto, GPS) ✅; vista móvil de ejecución de ruta (`/rutas/{id}/ejecutar`) ✅ implementada en `UI.Shared` (ver "FASE C.2 — Flujo guiado de ejecución").

**Entregable:** visitas con GPS, geocerca, duración, resultado y `RegistroGestion` automático desde web.

**Criterios:** inicia/completa visita desde web; geocerca marcada como advertencia; duración calculada; se crea `RegistroGestion` vinculado.

---

### FASE B — Generador automático de rutas de cobro  `(README 7.2)`

**Objetivo:** cada noche se generan las rutas del día siguiente a partir de cuotas vencidas/próximas.

- [x] **B.1** `GeneradorRutasCobroService`:
  - Consulta préstamos activos con cuotas Pendiente/Vencida y `GestionCobranza` con gestor asignado (+ agendas de "PrimeraVisita" sin ruta).
  - Agrupa por `(GestorId, FechaCobro)` y descarta duplicados (rutas existentes y visitas ya cubiertas).
  - Ordena cada grupo por vecino más cercano (TSP simple) usando `Cliente.Ubicacion` (ignora clientes sin coordenadas).
  - Crea `RutaVisita` (`EsRutaCobroAutomatica=true`, nombre auto "Cobro {fecha} - {gestor}") + `AgendaGestion` por préstamo.
- [x] **B.2** `RutaCobroBackgroundService` programado a hora configurable (`RutaCobro.HoraGeneracion`, default 22:00, evaluado por tenant y solo 1 vez/día; override por env `RUTA_COBRO_HORA_GENERACION`).
- [x] **B.3** Endpoint `POST /api/rutas/generar-cobro` (admin/supervisor) y `GET /api/rutas/pendientes-cobro` (con preview por gestor).
- [x] **B.4** `RutaVisita.EsRutaCobroAutomatica` mostrado en el grid de `/rutas` (chip Automática/Manual).
- [x] **B.5** UI de generación con preview de rutas sugeridas antes de confirmar (`GenerarRutasCobroDialog`).

**Entregable:** rutas de cobro generadas automáticamente cada noche, o bajo demanda desde la UI.

**Criterios:** al generar se crean rutas por gestor con visitas ordenadas por proximidad; los clientes sin GPS se excluyen de la optimización.

---

### FASE C — Registro de pago dentro de la visita  `(README 7.3)`

**Objetivo:** el gestor cobra y registra el pago sin salir de la visita.

- [x] **C.1** `PagoService.RegistrarPagoAsync`: aceptar `AgendaGestionId` opcional y vincular el `Pago` resultante.
- [x] **C.2** `VisitaPagoService`: registra el pago de la visita y setea `AgendaGestion.PagoId`.
- [x] **C.3** Endpoint `POST /api/rutasvisita/visitas/{agendaId}/registrar-pago` (ruta real del controlador; el roadmap original decía `/api/rutas/{rutaId}/visitas/{visitaId}/registrar-pago`).
- [x] **C.4** UI de pago rápido dentro de la tarjeta de visita (reutiliza `PagoFormDialog`/flujo de Pagos) en `RutaVisitaDetalleDialog`.
- [x] **C.5** Si hay pago en la visita, el `RegistroGestion` de Fase A referencia el `PagoId`.

**Entregable:** registro de pago integrado en la ejecución de la visita.

**Criterios:** el pago se registra con consecutivo RECIBO, actualiza saldo/estado del préstamo y queda visible en el historial de Pagos.

**Verificado E2E (Fase C):** ruta Programada → `iniciar` → `200`; visita → `iniciar` → `200` (EnCurso); `registrar-pago` (monto de la cuota) → `200`, recibo `R000004`, cuota 2 → `Pagada`, saldo actualizado; en BD `pagos.agenda_gestion_id` y `agendas_gestion.pago_id` apuntan al pago; `completar` → `200` y el `registros_gestion` de la visita queda con `pago_id`. Validación: pago en visita no `EnCurso` → `400`. Script para BD existentes: `docs/sql/rutas_cobro_fase_c_pago_visita.sql`.

---

### FASE C.2 — Flujo guiado de ejecución de ruta móvil-first  `(UI.Shared, web + MAUI)`

**Objetivo:** el gestor ejecuta su jornada desde una vista dedicada mobile-first (reutilizable en MAUI por Blazor Hybrid), con acciones inline y actividades dinámicas.

- [x] **C.2.1** Backend: `RutaVisitaRepository.GetByGestorAsync` incluye visitas completas (`TipoVisita`, `EstadoAgenda`, `GestionCobranza`→`Prestamo`→`Cliente`); `AgendaGestionDto` (Core + UI.Shared) agrega `DireccionCliente`/`TelefonoCliente`; `MapToAgendaDto` los puebla.
- [x] **C.2.2** `/mis-rutas` (`Pages/MisRutas.razor`): rutas del gestor autenticado (`GetCurrentUserAsync` + `GetByGestorAsync`), tarjetas `RutaCard` con progreso X/Y, secciones "Por ejecutar" y "Finalizadas", auto-refresh 30 s (`PeriodicTimer`).
- [x] **C.2.3** `/rutas/{id}/ejecutar` (`Pages/EjecutarRuta.razor`): progreso, tarjetas por visita con borde de estado, chips dinámicos de actividades (`TiposGestion.ActivaParaVisita`, preselección vía `CompletarVisitaDialog.ActividadPreseleccionadaIds`), botones inline (iniciar ruta/visita, pago si `visita.PrestamoId.HasValue`, completar visita), footer sticky, aviso de geocerca, snackbar + scroll a la siguiente visita (`appInterop.scrollToElement`).
- [x] **C.2.4** `/rutas` (Admin): botón "Mis Rutas" + acción "Ejecutar ruta" por fila.

**Entregable:** jornada de cobro completa desde la web con UX móvil, reutilizable en MAUI sin duplicación.

**Verificado E2E (Fase C.2):** ruta `Cobro 2026-08-05 - David Rodriguez Zapata` (Programada) → `iniciar` → `200`; visita 1 (`PRES000002`) → `iniciar` (dentro geocerca, 0 m) → `registrar-pago` (cuota 983.33, `PagoId` `f64bb0bc`) → `completar` con `ActividadIds=[Visita, Desembolso]` y `Resultado="Atendido"` → **2** `RegistroGestion` con `pago_id`; visita 2 (`PRES000001`) → `iniciar` → `completar` con `ActividadIds=[Visita]` y `Resultado="Pago acordado"` → **1** `RegistroGestion` sin pago; ruta → `completar` → **Completada**. `GET /api/rutasvisita/gestor/{gestorId}` devuelve `DireccionCliente`/`TelefonoCliente` poblados.

---

### FASE D — Base de supervisión para Torre de Control  `(base para README Fase 8)` ✅

**Objetivo:** exponer rutas/visitas activas y estadísticas, con notificaciones en tiempo real, para que Fase 8 construya el dashboard completo.

- [x] **D.1** `RutaEstadisticasService` (Core.Application): KPIs `rutasEnCurso`, `visitasEnCurso`, `visitasProgramadasHoy`, `visitasCompletadasHoy`, `duracionPromedioMinutos`, `porcentajeDentroGeocerca`, `fueraDeGeocerca`, `cobrosRegistradosHoy`, `montoCobradoHoy`, `alertasProlongadasActivas`, `totalGestoresEnCampo`. Emisión de eventos `IVisitaEventoPublisher` en `RutaVisitaService` (iniciar/finalizar/geocerca).
- [x] **D.2** Endpoints reales en `RutasVisitaController` bajo `[Authorize(Policy = Permissions.Visitas_ControlTower)]`: `GET /api/rutasvisita/activas`, `GET /api/rutasvisita/{rutaId}/recorrido`, `GET /api/rutasvisita/estadisticas`, y los endpoints de mapa `GET /api/rutasvisita/clientes`, `GET /api/rutasvisita/visitas?desde=&hasta=&gestorId=`, `GET /api/rutasvisita/rutas-dia?fecha=&gestorId=`.
- [x] **D.3** SignalR hub `/hubs/visitas` (`VisitaHub`): `VisitaIniciada`, `VisitaFinalizada`, `AlertaGeocerca`, `AlertaVisitaProlongada`; grupos por tenant (`tenant-{tenantId}`); JWT vía `?access_token=` solo para rutas `/hubs`; `SignalRVisitaEventoPublisher` traduce los eventos de dominio; `VisitaProlongadaBackgroundService` emite la alerta (fix: fija `ITenantContext` por scope).
- [x] **D.4** Página `/torre-control` (`Pages/Admin/TorreControl.razor` en `UI.Shared`): mapa Leaflet + KPIs (`KpiCard`) + feed/alertas en vivo via SignalR; auth por token `GET /api/torre-control/token` (Web: cookie `access_token`; Web.Client y MAUI: fetch/SecureStorage) y `accessTokenFactory` con re-fetch en cada reconnect — punto de partida de Fase 8.
- [x] **D.5** Rediseño de la página por **pestañas de flujo del usuario** sobre un único mapa Leaflet compartido: **En vivo** (KPIs + visitas/rutas activas), **Clientes** (cartera con geocercas, switch Geocercas, selector "Centrar en cliente", lista lateral clickeable), **Histórico** (desde/hasta/gestor + Aplicar/Limpiar, puntos por estado, lista clickeable) y **Ruta por día** (fecha/gestor + tarjetas de ruta con "Ver recorrido", polyline con puntos numerados). Labels permanentes en los puntos + popup con el resumen al hacer clic; leyenda y panel lateral contextual por vista. Leaflet self-hosted en `UI.Shared/wwwroot/lib/leaflet` (sin CDN); `init` con diagnóstico y reintento. Fix `GetClientesMapaAsync`: gestor mapeado por `GestorCobranza.Id` (PK local), no por `AuthUserId`.

**Entregable:** la información de rutas está disponible y en tiempo real para la Torre de Control.

**Verificado E2E (Fase D):** JWT de `nzapata` incluye claims `Visitas.*`. `GET /activas` → 1 visita EnCurso (Mario Altamirano, fuera de geocerca, duración >20 h); `GET /estadisticas` → KPIs correctos; `GET /{rutaId}/recorrido` → puntos de la visita. `POST /hubs/visitas/negotiate?access_token=...` → 200 (sin token → 401). Web Server `GET /api/torre-control/token` con sesión → `{accessToken, hubUrl}` (sin sesión → 401). Cliente SignalR conectado recibió en vivo `VisitaIniciada`, `AlertaGeocerca` (inicio fuera de geocerca) y `VisitaFinalizada` (resultado Atendido) durante el ciclo iniciar ruta → iniciar visita → completar visita, más la `AlertaVisitaProlongada` del background service. Permisos `Visitas.*` + menú "Torre de Control" insertados en BD para el tenant real (seed JSON actualizado; reseed del contenedor Auth bloqueado por menús duplicados preexistentes — ver README). **Verificado E2E (mapa por pestañas):** `clientes` → 3 clientes con `gestorNombre` correcto; `visitas?desde=2026-08-05&hasta=2026-08-06` → 10 (EnCurso/Realizadas/Pendientes); `rutas-dia?fecha=2026-08-06` → 4 rutas (2 demo + 2 automáticas) con `visitasConUbicacion`; todos 401 sin token. Seed demo idempotente (rutas por nombre) con 3 clientes georreferenciados y 6 visitas demo con distancias de geocerca correctas. Build: UI.Shared/Web/Web.Client/MAUI 0 errores/avisos.

---

### FASE E — MAUI offline-first para ejecución de rutas  `(README 7.4 → movido a Fase 9)`

**Objetivo:** el gestor de campo ejecuta su ruta del día sin internet.

> **Movido a [FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md)**. El diseño histórico de entidades y sync sigue en [ROADMAP-MAUI-TORRE-CONTROL.md](./ROADMAP-MAUI-TORRE-CONTROL.md) §3 y §7.
>
> Alcance ampliado en Fase 9: SQLite local, sync pull/push, visitas offline con GPS/geocerca, captura de nuevos clientes, recorrido optimizado, dashboard del gestor e impresión de recibos vía Bluetooth.

- [ ] **E.1** `VisitaLocal` + `SyncQueueItem` en SQLite (diseñados en roadmap MAUI §3).
- [ ] **E.2** Sync matutina de "Mi ruta de hoy" (catálogo de visitas del gestor).
- [ ] **E.3** Inicio/fin de visita offline con GPS, geocerca local (Haversine), firma y foto.
- [ ] **E.4** Cola de pagos offline (idempotencia por referencia para evitar doble cobro).
- [ ] **E.5** Sync automático al recuperar conexión (`SyncBackgroundService`).

**Entregable:** jornada completa de cobro offline con sincronización posterior.

---

## 7. API Endpoints (resumen)

| Método | Endpoint | Fase | Estado |
|--------|----------|------|--------|
| POST | `/api/rutas/generar-cobro` | B | ✅ |
| GET | `/api/rutas/pendientes-cobro` | B | ✅ |
| POST | `/api/rutas/{id}/iniciar` · `/completar` · `/cancelar` | A (existe, ajustar) | ✅ |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/iniciar` | A | ✅ |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/completar` | A | ✅ |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/registrar-pago` | C (real: `/api/rutasvisita/visitas/{agendaId}/registrar-pago`) | ✅ |
| GET | `/api/rutasvisita/activas` · `/api/rutasvisita/estadisticas` · `/api/rutasvisita/{rutaId}/recorrido` | D | ✅ (detalle ya existe) |
| GET | `/api/rutasvisita/clientes` · `/api/rutasvisita/visitas?desde=&hasta=&gestorId=` · `/api/rutasvisita/rutas-dia?fecha=&gestorId=` | D (mapa por pestañas) | ✅ |
| WS | `/hubs/visitas` (SignalR) + `GET /api/torre-control/token` (Web Server) | D | ✅ |
| GET | `/api/archivos?objectKey={objectKey}` — proxy firmado de archivos (firmas/fotos de Garage; el bucket NO es de lectura pública). Web la consume vía BFF `api/proxy/archivos?...`; la UI los renderiza como data URI (offline ⇒ solo texto). | C.2 | ✅ |

> **Nota almacenamiento:** el API escribe firmas/fotos en Garage con sus keys (`PutObject`) y las lee con el mismo par de credenciales (`DownloadAsync`). Los **buckets no permiten GET anónimo**, por eso la web/MAUI nunca usan la URL S3 directa en `<img>`: piden `GET /api/archivos?objectKey=...`, el servidor descarga con las keys y devuelve el binario. Ver la sección "Almacenamiento de archivos (Garage S3)" en [README.md](./README.md).

## 8. Permisos Nuevos

| Permiso | Recurso | Acción | Uso | Estado |
|---------|---------|--------|-----|--------|
| `Visitas.MenuView` | Visitas | MenuView | Menú MAUI + Torre de Control | ✅ |
| `Visitas.Read` / `Visitas.ReadAll` | Visitas | Read / ReadAll | Listar visitas propias / todas | ✅ |
| `Visitas.Start` / `Visitas.Finish` | Visitas | Start / Finish | Iniciar / finalizar visita | 🔜 (los endpoints usan `Rutas.*`; aplicar políticas al detalle) |
| `Visitas.ControlTower` | Visitas | ControlTower | Acceso a Torre de Control | ✅ |
| `Visitas.GeocercaOverride` | Visitas | GeocercaOverride | Ignorar alerta de geocerca | 🔜 |
| `Rutas.GenerarCobro` | Rutas | GenerarCobro | Generar rutas automáticas (admin/supervisor) | ✅ (declarado; el endpoint usa `Rutas.Manage`) |

## 9. Servicios Nuevos / Modificados

| Servicio | Tipo | Responsabilidad | Estado |
|----------|------|-----------------|--------|
| `GeocercaService` | nuevo | Distancia y validación dentro/fuera de geocerca + resultados de visita | ✅ |
| `GeneradorRutasCobroService` | nuevo | Agrupación, optimización y creación de rutas/visitas | ✅ |
| `RutaCobroBackgroundService` | nuevo | Ejecución diaria del generador (hora por tenant, 1 vez/día) | ✅ |
| `ZonaHorariaService` | nuevo | Zona horaria del negocio (`Sistema.ZonaHoraria`) | ✅ |
| `VisitaEjecucionService` | nuevo | Geocerca + duración + RegistroGestion al completar (absorbido en `RutaVisitaService`) | ✅ |
| `VisitaPagoService` | nuevo | Pago vinculado a la visita | ✅ |
| `RutaEstadisticasService` | nuevo | KPIs para Torre de Control | ✅ |
| `SignalRVisitaEventoPublisher` | nuevo | Traduce `IVisitaEventoPublisher` → clientes SignalR | ✅ |
| `VisitaHub` | nuevo | Hub `/hubs/visitas` con grupos por tenant | ✅ |
| `VisitaProlongadaBackgroundService` | nuevo | Alerta de visita prolongada (fija `ITenantContext` por scope) | ✅ |
| `RutaVisitaService` | modificar | Geocerca al iniciar; resultado/duración/evidencia + `RegistroGestion` por actividad al completar; vincula `RegistroGestion.PagoId` cuando la visita cobró; `EsRutaCobroAutomatica` | ✅ |
| `PagoService` | modificar | Aceptar `AgendaGestionId` opcional | ✅ |

## 10. Orden de Ejecución Recomendado

```
FASE A (7.1) → FASE B (7.2) → FASE C (7.3) → FASE C.2 (flujo guiado móvil-first en UI.Shared) → FASE D (base Torre)
(FASE E / 7.4 MAUI → movido a **Fase 9**)
```

- A → B: el generador crea rutas que la Fase A ya sabe ejecutar con evidencia.
- B → C: las visitas de cobro pueden terminar con pago.
- C → C.2: el flujo guiado de ejecución (tarjetas móvil-first) unifica web y MAUI en `UI.Shared` antes de añadir offline.
- D puede iniciarse en paralelo a C (solo necesita A para tener datos reales).
- E se ejecuta como **Fase 9**, aprovechando la API de A/B/C ya estable.

## 11. Criterios de Aceptación Globales (Fase 7)

- [x] Generación automática de rutas de cobro desde cuotas vencidas/próximas (agrupadas por gestor y fecha, ordenadas por proximidad).
- [x] Rutas manuales siguen funcionando; las automáticas se distinguen por flag.
- [x] Inicio de ruta y de visita capturando GPS y hora.
- [x] Validación de geocerca con radio por cliente o parámetro global (advertencia, no bloqueo).
- [x] Finalización de visita con resultado, duración, firma, foto y notas.
- [x] Creación automática de `RegistroGestion` tipo "Visita" vinculado a la visita (+ uno por actividad adicional).
- [x] Registro de pago dentro de la visita (consecutivo RECIBO, saldo y estado actualizados). — Fase C
- [x] Flujo guiado móvil-first de ejecución de ruta (`/mis-rutas` + `/rutas/{id}/ejecutar`) en `UI.Shared`, con actividades dinámicas y pago inline. — Fase C.2
- [x] Endpoints y hub SignalR listos para la Torre de Control (base `/torre-control` con mapa, KPIs y feed en vivo). — Fase D
- [x] Torre de Control por pestañas (En vivo / Clientes / Histórico / Ruta por día) con mapa de clientes, geocercas, histórico filtrado, recorrido por ruta, labels permanentes + popup y panel lateral. — Fase D
- [ ] MAUI: ruta del día descargada y ejecutable offline con sync posterior. — **Fase 9** ([FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md))

**Verificado E2E (cierre Fases A/B):** el ciclo crear ruta → iniciar ruta → iniciar visita → completar visita con `ActividadIds` multi-`RegistroGestion` quedó verificado contra la BD. Durante la verificación se corrigieron: el `500` en `RutaVisitaService.CreateAsync` (la agenda se agregaba con `ruta.Visitas.Add` quedando en estado `Modified`; ahora se agrega explícitamente con `AddRangeAsync`) y el NRE en `IniciarRutaAsync`/`CancelarRutaAsync` (usaban `GetByIdAsync`; ahora usan `GetWithVisitasAsync`). ✅ **Resuelta la duplicación de agendas en `GenerarAsync`**: el generador ahora vincula la agenda PrimeraVisita suelta (mismo ID, `RutaVisitaId` asignado) en vez de copiarla, y deduplica por gestión dentro de cada ruta (regla "una ruta no puede tener clientes duplicados"). Para BD existentes aplicar `docs/sql/rutas_cobro_dedupe_fix.sql` (elimina copias, conserva una agenda por gestión y borra rutas automáticas vacías).

**Verificado E2E (Fase C.2):** ruta Programada → `iniciar` → `200`; visita 1 → `iniciar` (geocerca ok) → `registrar-pago` → `completar` (2 actividades + pago) → 2 `RegistroGestion`; visita 2 → `iniciar` → `completar` (1 actividad, sin pago) → 1 `RegistroGestion`; ruta → `completar` → Completada. Detalle completo en [RUTAS-COBRO-DINAMICO.md §11](./RUTAS-COBRO-DINAMICO.md).

## 12. Migración de BD

BD nuevas quedan cubiertas por `EnsureCreated()` + seed (parámetros `RutaCobro.*`, `Sistema.ZonaHoraria` y catálogo de actividades en `SeedActividadesVisita`). Para BD existentes se aplicará el script `docs/sql/rutas_cobro_dinamico.sql` (nuevas columnas de §5 + seed de parámetros, actividades y permisos); en desarrollo los campos se agregaron con `ALTER TABLE`. Alternativa de desarrollo: recrear BD con `DB_RECREATION=true`.

## 13. Riesgos / Decisiones

| Tema | Decisión | Razón |
|------|----------|-------|
| Geocerca | Haversine + radio (cliente o global) | Simple, sin dependencias de mapas; `IGeoService` ya existe |
| Orden de visitas | Vecino más cercano (greedy TSP) | Suficiente para volúmenes de campo; sin externalizar optimización |
| Geocerca fuera | Advertencia, no bloqueo | El gestor puede tener GPS con error razonable |
| Visita efectiva | Duración mínima por parámetro (`RutaCobro.TiempoMinimoVisitaMinutos`, default 3) | Evita "visitas" fantasma |
| PDF/impresión | No bloquea; Fase 10 | Pendiente transversal a todas las fases |
| Torre de Control | Fase 7 entrega datos/hub/vista mínima; dashboard completo en Fase 8 | Evita duplicar alcance con TORRE-CONTROL.md |
