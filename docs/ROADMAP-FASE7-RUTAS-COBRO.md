# Roadmap Fase 7 — Rutas de Cobro Dinámicas

| Campo | Valor |
|-------|-------|
| **Caso de uso base** | [RUTAS-COBRO-DINAMICO.md](./RUTAS-COBRO-DINAMICO.md) |
| **Estado** | **En ejecución — plan definido** |
| **Página web** | `/rutas`, `/rutas/{id}/ejecutar`, base para `/torre-control` (Fase 8) |
| **Permisos clave** | `Rutas.Read`, `Rutas.Manage`, `Rutas.ReadAll`, `Cobranza.Read`, `Cobranza.Manage`, `Visitas.*` (nuevos) |

---

## 1. Objetivo

Automatizar el cobro físico: generar rutas de visita desde las cuotas vencidas/próximas de cada gestor, optimizadas por proximidad geográfica; permitir ejecutar cada visita desde web y MAUI con evidencia (GPS, geocerca, duración, resultado, firma, foto); registrar el pago dentro de la visita; y exponer la información a la Torre de Control (Fase 8).

## 2. Fuera de Alcance (pendientes transversales)

| Pendiente | Aplica a | Dónde |
|-----------|----------|-------|
| Exportación PDF e impresión de recibos/visitas | **Todas las fases** | Fase 10 — Plantillas (PDF) |
| Dashboard completo de Torre de Control (mapa enriquecido, recorridos, reportes, filtros) | Fase 8 | TORRE-CONTROL.md |

> Estos pendientes **no bloquean** la Fase 7. Esta fase solo entrega los endpoints, hub SignalR y vista mínima que alimentan la Torre de Control.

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

| Componente | Nota |
|-----------|------|
| Campos de geocobra (ver §5) | `EsRutaCobroAutomatica`, `RadioGeocercaMts`, `RegistroGestionId`, `PagoId`, `Resultado`/evidencia en visita |
| `GeneradorRutasCobroService` | Agrupa cuotas por gestor/fecha y crea rutas + visitas |
| `RutaCobroBackgroundService` | Programador diario del generador |
| `GeocercaService` | Validación dentro/fuera de geocerca (puede envolver a `IGeoService`) |
| `VisitaEjecucionService` | Geocerca + duración + `RegistroGestion` automático al completar |
| `VisitaPagoService` | Pago vinculado a la visita |
| `RutaEstadisticasService` | KPIs para Torre de Control |
| SignalR hub `/hubs/visitas` | Eventos en tiempo real |
| UI ejecución de ruta (tarjetas móvil-first) y pago en visita | — |

---

## 4. Dependencias y Prerrequisitos

1. **Fase 6 cerrada** (Pagos UI): el pago dentro de la visita reutiliza `PagoService.RegistrarPagoAsync`.
2. **Coordenadas GPS** en `Cliente.Ubicacion` para poder optimizar y validar geocerca.
3. **Parámetros generales** nuevos: `RutaCobroTiempoMinimoVisitaMinutos` (default 3) y `RutaCobroRadioGeocercaMts` (default 100).
4. **Catálogo de resultados de visita**: `Atendido`, `No atendido`, `Pago acordado`, `Dirección errónea`, etc.
5. **Catálogo de permisos/menú**: alta de `Visitas.*` y su seeding (mismo mecanismo de inferencia de permisos ya usado).

---

## 5. Cambios de Modelo de Datos

> Estrategia de BD: el proyecto usa `EnsureCreated()` para BD nuevas. Para bases existentes se aplica el script `docs/sql/rutas_cobro_dinamico.sql` (ver §13).

| Entidad | Campo nuevo | Tipo | Nota |
|---------|-------------|------|------|
| `RutaVisita` | `EsRutaCobroAutomatica` | `bool` default false | Diferencia rutas manuales de las automáticas |
| `AgendaGestion` | `RegistroGestionId` | `Guid?` | Registro de gestión creado al finalizar |
| `AgendaGestion` | `PagoId` | `Guid?` | Pago registrado dentro de la visita |
| `AgendaGestion` | `Resultado` | `string?` | Resultado de la visita |
| `AgendaGestion` | `FirmaBase64` / `EvidenciaFotografica` | `string?` | Evidencia (reutiliza patrón de `RegistroGestion`) |
| `Cliente` | `RadioGeocercaMts` | `int?` default 100 | Override por cliente de la geocerca |
| `RegistroGestion` | `AgendaGestionId` | `Guid?` | Relación inversa con la visita |

---

## 6. Fases de Implementación

### FASE A — Ciclo de vida de visita con geocerca, duración y RegistroGestion  `(README 7.1)`

**Objetivo:** las visitas existentes pasan a validar geocerca, calcular duración y generar `RegistroGestion` automáticamente.

- [ ] **A.1** Migración de campos (§5): `Cliente.RadioGeocercaMts`, `AgendaGestion.RegistroGestionId/Resultado/FirmaBase64/EvidenciaFotografica`, `RegistroGestion.AgendaGestionId`.
- [ ] **A.2** Nuevos parámetros generales (`RutaCobroTiempoMinimoVisitaMinutos`, `RutaCobroRadioGeocercaMts`) en seed.
- [ ] **A.3** Catálogo de resultados de visita (seed).
- [ ] **A.4** `GeocercaService`: `EsDentro(ubicacionCliente, gpsInicio, radioMts)` usando `IGeoService.CalcularDistancia`.
- [ ] **A.5** Extender `RutaVisitaService.IniciarVisitaAsync`: capturar y guardar `DentroGeocerca` + distancia (como advertencia, no bloqueo).
- [ ] **A.6** Extender `RutaVisitaService.CompletarVisitaAsync` (o nuevo `VisitaEjecucionService`): recibir `Resultado`, firma, foto; calcular duración (fin − inicio); crear `RegistroGestion` tipo "Visita" vinculado (`RegistroGestionId`) y persistir `FechaRealizada`.
- [ ] **A.7** Endpoints de ejecución de visita en `RutasVisitaController` (iniciar/completar con nueva carga).
- [ ] **A.8** UI: `CompletarVisitaDialog` ampliado (resultado, firma, foto) y vista móvil de ejecución de ruta (`/rutas/{id}/ejecutar`).

**Entregable:** visitas con GPS, geocerca, duración, resultado y `RegistroGestion` automático desde web.

**Criterios:** inicia/completa visita desde web; geocerca marcada como advertencia; duración calculada; se crea `RegistroGestion` vinculado.

---

### FASE B — Generador automático de rutas de cobro  `(README 7.2)`

**Objetivo:** cada noche se generan las rutas del día siguiente a partir de cuotas vencidas/próximas.

- [ ] **B.1** `GeneradorRutasCobroService`:
  - Consulta préstamos activos con cuotas Pendiente/Vencida y `GestionCobranza` con gestor asignado.
  - Agrupa por `(GestorId, FechaCobro)` y descarta duplicados.
  - Ordena cada grupo por vecino más cercano (TSP simple) usando `Cliente.Ubicacion` (ignora clientes sin coordenadas).
  - Crea `RutaVisita` (`EsRutaCobroAutomatica=true`, nombre auto "Cobro {fecha} - {gestor}") + `AgendaGestion` por préstamo.
- [ ] **B.2** `RutaCobroBackgroundService` programado a hora configurable (ej: 22:00 para el día siguiente).
- [ ] **B.3** Endpoint `POST /api/rutas/generar-cobro` (admin/supervisor) y `GET /api/rutas/pendientes-cobro`.
- [ ] **B.4** `RutaVisita.EsRutaCobroAutomatica` mostrado en el grid de `/rutas` (tab "Rutas automáticas").
- [ ] **B.5** UI de generación con preview de rutas sugeridas antes de confirmar.

**Entregable:** rutas de cobro generadas automáticamente cada noche, o bajo demanda desde la UI.

**Criterios:** al generar se crean rutas por gestor con visitas ordenadas por proximidad; los clientes sin GPS se excluyen de la optimización.

---

### FASE C — Registro de pago dentro de la visita  `(README 7.3)`

**Objetivo:** el gestor cobra y registra el pago sin salir de la visita.

- [ ] **C.1** `PagoService.RegistrarPagoAsync`: aceptar `AgendaGestionId` opcional y vincular el `Pago` resultante.
- [ ] **C.2** `VisitaPagoService`: registra el pago de la visita y setea `AgendaGestion.PagoId`.
- [ ] **C.3** Endpoint `POST /api/rutas/{rutaId}/visitas/{visitaId}/registrar-pago`.
- [ ] **C.4** UI de pago rápido dentro de la tarjeta de visita (reutiliza `PagoFormDialog`/flujo de Pagos).
- [ ] **C.5** Si hay pago en la visita, el `RegistroGestion` de Fase A referencia el `PagoId`.

**Entregable:** registro de pago integrado en la ejecución de la visita.

**Criterios:** el pago se registra con consecutivo RECIBO, actualiza saldo/estado del préstamo y queda visible en el historial de Pagos.

---

### FASE D — Base de supervisión para Torre de Control  `(base para README Fase 8)`

**Objetivo:** exponer rutas/visitas activas y estadísticas, con notificaciones en tiempo real, para que Fase 8 construya el dashboard completo.

- [ ] **D.1** `RutaEstadisticasService`: duración promedio, % visitas efectivas, visitas fuera de geocerca, cobros en ruta, por gestor/fecha.
- [ ] **D.2** Endpoints: `GET /api/rutas/activas`, `GET /api/rutas/{id}/recorrido`, `GET /api/rutas/estadisticas`, `GET /api/rutas/{id}/detalle`.
- [ ] **D.3** SignalR hub `/hubs/visitas`: `VisitaIniciada`, `VisitaFinalizada`, `AlertaGeocerca`, `AlertaVisitaProlongada`.
- [ ] **D.4** Página mínima `/torre-control` (mapa Leaflet + feed de alertas + estadísticas) — punto de partida de Fase 8.

**Entregable:** la información de rutas está disponible y en tiempo real para la Torre de Control.

---

### FASE E — MAUI offline-first para ejecución de rutas  `(README 7.4)`

**Objetivo:** el gestor de campo ejecuta su ruta del día sin internet.

> Solapada con [ROADMAP-MAUI-TORRE-CONTROL.md](./ROADMAP-MAUI-TORRE-CONTROL.md) Fase 1 (Visitas Offline + GPS + Geocerca) y Fase 2 (Sync). Los pasos marcados allí son la referencia de implementación.

- [ ] **E.1** `VisitaLocal` + `SyncQueueItem` en SQLite (ya diseñados en el roadmap MAUI §3).
- [ ] **E.2** Sync matutina de "Mi ruta de hoy" (catálogo de visitas del gestor).
- [ ] **E.3** Inicio/fin de visita offline con GPS, geocerca local (Haversine), firma y foto.
- [ ] **E.4** Cola de pagos offline (idempotencia por referencia para evitar doble cobro).
- [ ] **E.5** Sync automático al recuperar conexión (`SyncBackgroundService`).

**Entregable:** jornada completa de cobro offline con sincronización posterior.

---

## 7. API Endpoints (resumen)

| Método | Endpoint | Fase |
|--------|----------|------|
| POST | `/api/rutas/generar-cobro` | B |
| GET | `/api/rutas/pendientes-cobro` | B |
| POST | `/api/rutas/{id}/iniciar` · `/completar` · `/cancelar` | A (existe, ajustar) |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/iniciar` | A |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/completar` | A |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/registrar-pago` | C |
| GET | `/api/rutas/activas` · `/estadisticas` · `/{id}/recorrido` · `/{id}/detalle` | D |
| WS | `/hubs/visitas` (SignalR) | D |

## 8. Permisos Nuevos

| Permiso | Recurso | Acción | Uso |
|---------|---------|--------|-----|
| `Visitas.MenuView` | Visitas | MenuView | Menú MAUI |
| `Visitas.Read` / `Visitas.ReadAll` | Visitas | Read / ReadAll | Listar visitas propias / todas |
| `Visitas.Start` / `Visitas.Finish` | Visitas | Start / Finish | Iniciar / finalizar visita |
| `Visitas.ControlTower` | Visitas | ControlTower | Acceso a Torre de Control |
| `Visitas.GeocercaOverride` | Visitas | GeocercaOverride | Ignorar alerta de geocerca |
| `Rutas.GenerarCobro` | Rutas | GenerarCobro | Generar rutas automáticas (admin/supervisor) |

## 9. Servicios Nuevos / Modificados

| Servicio | Tipo | Responsabilidad |
|----------|------|-----------------|
| `GeocercaService` | nuevo | Distancia y validación dentro/fuera de geocerca |
| `GeneradorRutasCobroService` | nuevo | Agrupación, optimización y creación de rutas/visitas |
| `RutaCobroBackgroundService` | nuevo | Ejecución diaria del generador |
| `VisitaEjecucionService` | nuevo | Geocerca + duración + RegistroGestion al completar |
| `VisitaPagoService` | nuevo | Pago vinculado a la visita |
| `RutaEstadisticasService` | nuevo | KPIs para Torre de Control |
| `RutaVisitaService` | modificar | Delegar validaciones a `VisitaEjecucionService`; `EsRutaCobroAutomatica` |
| `PagoService` | modificar | Aceptar `AgendaGestionId` opcional |

## 10. Orden de Ejecución Recomendado

```
FASE A (7.1) → FASE B (7.2) → FASE C (7.3) → FASE D (base Torre) → FASE E (7.4 MAUI)
```

- A → B: el generador crea rutas que la Fase A ya sabe ejecutar con evidencia.
- B → C: las visitas de cobro pueden terminar con pago.
- D puede iniciarse en paralelo a C (solo necesita A para tener datos reales).
- E se ejecuta al final, aprovechando la API de A/B/C ya estable.

## 11. Criterios de Aceptación Globales (Fase 7)

- [ ] Generación automática de rutas de cobro desde cuotas vencidas/próximas (agrupadas por gestor y fecha, ordenadas por proximidad).
- [ ] Rutas manuales siguen funcionando; las automáticas se distinguen por flag.
- [ ] Inicio de ruta y de visita capturando GPS y hora.
- [ ] Validación de geocerca con radio por cliente o parámetro global (advertencia, no bloqueo).
- [ ] Finalización de visita con resultado, duración, firma, foto y notas.
- [ ] Creación automática de `RegistroGestion` tipo "Visita" vinculado a la visita.
- [ ] Registro de pago dentro de la visita (consecutivo RECIBO, saldo y estado actualizados).
- [ ] Endpoints y hub SignalR listos para la Torre de Control (Fase 8).
- [ ] MAUI: ruta del día descargada y ejecutable offline con sync posterior.

## 12. Migración de BD

Para BD existentes se aplicará el script `docs/sql/rutas_cobro_dinamico.sql` (nuevas columnas de §5 + seed de parámetros, resultados de visita y permisos). BD nuevas quedan cubiertas por `EnsureCreated()` + seed. Alternativa de desarrollo: recrear BD con `DB_RECREATION=true`.

## 13. Riesgos / Decisiones

| Tema | Decisión | Razón |
|------|----------|-------|
| Geocerca | Haversine + radio (cliente o global) | Simple, sin dependencias de mapas; `IGeoService` ya existe |
| Orden de visitas | Vecino más cercano (greedy TSP) | Suficiente para volúmenes de campo; sin externalizar optimización |
| Geocerca fuera | Advertencia, no bloqueo | El gestor puede tener GPS con error razonable |
| Visita efectiva | Duración mínima por parámetro (default 3 min) | Evita "visitas" fantasma |
| PDF/impresión | No bloquea; Fase 10 | Pendiente transversal a todas las fases |
| Torre de Control | Fase 7 entrega datos/hub/vista mínima; dashboard completo en Fase 8 | Evita duplicar alcance con TORRE-CONTROL.md |
