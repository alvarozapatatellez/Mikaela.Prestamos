# Caso de Uso: Rutas de Cobro Dinámicas

| Campo | Valor |
|-------|-------|
| **Estado** | **En ejecución — Fases A, B, C, C.2 y D implementadas y verificadas E2E (Torre de Control con hub SignalR, activas/estadísticas/recorrido + mapa por pestañas y página `/torre-control`) (roadmap: [ROADMAP-FASE7-RUTAS-COBRO.md](./ROADMAP-FASE7-RUTAS-COBRO.md))** |
| **Módulo** | Cobranza / Rutas de Visita / Torre de Control |
| **Página** | `/rutas`, `/mis-rutas`, `/rutas/{id}/ejecutar`, `/actividades`, `/torre-control` |
| **Permisos clave** | `Rutas.Read`, `Rutas.Manage`, `Rutas.GenerarCobro`, `Cobranza.Read`, `Cobranza.Manage`, `Visitas.ControlTower` |

## 1. Objetivo

Automatizar y dinamizar el proceso de cobro físico de cuotas: generar rutas de visita optimizadas para los gestores, permitir que ejecuten cada visita desde web o MAUI, registrar evidencia (tiempo, geolocalización, resultado, firma, foto) y, opcionalmente, registrar el pago del cliente en el mismo momento. La meta es saber si el gestor realmente visitó al cliente, cuánto duró y si estuvo dentro de la zona permitida.

## 2. Alcance

- Generar automáticamente rutas de cobro a partir de cuotas próximas a vencer o vencidas.
- Agrupar clientes por gestor asignado y fecha de cobro común.
- Ordenar visitas por proximidad geográfica (ruta óptima básica).
- Ejecutar visitas desde web y MAUI: iniciar, finalizar, registrar resultado, firma, foto y GPS.
- Validar geocerca del cliente al inicio y final de la visita.
- Registrar pagos dentro de la visita (cuando el cliente cancela en el momento).
- Crear automáticamente un `RegistroGestion` vinculado a cada visita finalizada.
- Mostrar visitas activas, alertas y estadísticas en la Torre de Control.
- Soportar ejecución offline en MAUI con sincronización posterior (ahora **Fase 9**).

## 3. Requisitos Funcionales

| ID | Requisito |
|----|-----------|
| RF1 | Generar rutas automáticas diarias a partir de cuotas vencidas o próximas a vencer. |
| RF2 | Agrupar cuotas por gestor asignado y fecha común de vencimiento/cobro. |
| RF3 | Ordenar visitas de una ruta por proximidad geográfica (vecino más cercano / TSP simple). |
| RF4 | Crear `RutaVisita` + `AgendaGestion` automáticamente para el día siguiente. |
| RF5 | Permitir al gestor iniciar una visita desde web o MAUI, capturando GPS y hora de inicio. |
| RF6 | Validar si la ubicación de inicio está dentro de la geocerca del cliente. |
| RF7 | Permitir finalizar visita con resultado, firma, foto, notas y GPS de fin. |
| RF8 | Calcular duración automática de la visita (fin − inicio). |
| RF9 | Registrar automáticamente un `RegistroGestion` tipo "Visita" al finalizar la visita. |
| RF10 | Permitir registrar un pago dentro de la visita de cobro (crea `Pago` y distribuye cuotas). |
| RF11 | Alertar en Torre de Control si visita excede tiempo máximo o inicia fuera de geocerca. |
| RF12 | Mostrar estadísticas: duración promedio, % visitas efectivas, recorridos, pagos en ruta. |
| RF13 | Soportar sincronización offline en MAUI: descargar rutas, ejecutar visitas, subir cambios. |

## 4. Flujo Principal

```
=== GENERACIÓN AUTOMÁTICA (diaria, background) ===
1. Servicio revisa Préstamos con cuotas vencidas o próximas a vencer.
2. Filtra préstamos que tengan GestionCobranza asignada a un gestor.
3. Agrupa por (GestorId, FechaCobro) y descarta duplicados.
4. Ordena cada grupo por vecino más cercano usando latitud/longitud del cliente.
5. Crea una RutaVisita por grupo con nombre auto: "Cobro 2026-07-30 - {gestor}".
6. Crea una AgendaGestion por préstamo vinculada a la ruta y a la gestión de cobranza.

=== EJECUCIÓN DE RUTA (web / MAUI) ===
7. Gestor abre la ruta del día.
8. Inicia la ruta (RutaVisita pasa a EnCurso).
9. Llega al cliente e inicia la visita; el sistema captura GPS y hora.
10. Si el cliente paga, el gestor registra el pago dentro de la visita.
11. Finaliza la visita: captura GPS, firma, foto, resultado y notas.
12. Sistema calcula duración, valida geocerca y crea RegistroGestion.
13. Repite hasta completar todas las visitas.
14. Finaliza la ruta (RutaVisita pasa a Completada).

=== SUPERVISIÓN (Torre de Control) ===
15. Supervisor ve en el mapa las rutas activas y visitas en curso.
16. Recibe alertas si una visita se prolonga o inicia fuera de la geocerca.
17. Consulta estadísticas de productividad del gestor.
```

## 5. Estados de Ruta y Visita

### RutaVisita

| Estado | Descripción | Transición |
|--------|-------------|------------|
| **Programada** | Ruta creada automáticamente o manualmente, lista para ejecutar | → EnCurso |
| **EnCurso** | Gestor ya inició la ruta | → Completada / Cancelada |
| **Completada** | Todas las visitas fueron gestionadas | Estado terminal |
| **Cancelada** | Ruta cancelada por supervisor | Estado terminal |

### AgendaGestion (Visita)

| Estado | Descripción | Transición |
|--------|-------------|------------|
| **Pendiente** | Visita programada en ruta | → EnCurso |
| **EnCurso** | Visita iniciada, GPS y hora de inicio capturados | → Realizada / Cancelada |
| **Realizada** | Visita finalizada con resultado, duración y evidencia | Estado terminal |
| **Cancelada** | Visita cancelada | Estado terminal |

## 6. Reglas de Negocio

- Una ruta automática solo incluye préstamos activos con gestor asignado y cuotas pendientes/vencidas.
- El cliente debe tener coordenadas GPS válidas para ser incluido en la optimización.
- La geocerca de un cliente se define por un radio configurable en metros (default: 100 m).
- Una visita se considera "dentro de geocerca" si la distancia entre el GPS de inicio y las coordenadas del cliente es menor o igual al radio.
- La duración mínima de una visita efectiva se define por parámetro (default: 3 minutos).
- Si el gestor inicia una visita fuera de la geocerca, se registra como advertencia pero no se bloquea.
- Al finalizar una visita se crea un `RegistroGestion` tipo "Visita" con el resultado capturado; adicionalmente se crea un `RegistroGestion` por cada **actividad** seleccionada (multi-actividad) excepto la propia "Visita".
- El `Resultado` es obligatorio y se valida contra el parámetro `RutaCobro.ResultadosVisita` (`Atendido`, `No atendido`, `Pago acordado`, `Dirección errónea`).
- La geocerca se valida por Haversine (`IGeoService.CalcularDistancia`) usando el radio por cliente (`Cliente.RadioGeocercaMts`) o el global (`RutaCobro.RadioGeocercaMts`, default 100 m).
- Las actividades seleccionables al completar una visita se administran en `/actividades` (catálogo `TipoGestion` con flag `ActivaParaVisita`).
- Si dentro de la visita se registra un pago, el `RegistroGestion` debe referenciar el `PagoId`.
- Una visita de cobro puede derivar en: pago registrado, acuerdo de pago, cliente no atendido, dirección errónea, etc.
- Las rutas manuales (creadas en `/rutas`) siguen funcionando igual; las automáticas se distinguen por un flag `EsRutaCobroAutomatica`.

## 7. API Endpoints

### Generación de rutas

| Método | Endpoint | Descripción | Estado |
|--------|----------|-------------|--------|
| POST | `/api/rutas/generar-cobro` | Generar rutas automáticas para una fecha objetivo (admin/supervisor) | ✅ |
| GET | `/api/rutas/pendientes-cobro` | Listar préstamos/cuotas pendientes de cobro para una fecha | ✅ |

### Ejecución de rutas y visitas

| Método | Endpoint | Descripción | Estado |
|--------|----------|-------------|--------|
| POST | `/api/rutas/{id}/iniciar` | Iniciar ruta | ✅ |
| POST | `/api/rutas/{id}/completar` | Completar ruta | ✅ |
| POST | `/api/rutas/{id}/cancelar` | Cancelar ruta | ✅ |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/iniciar` | Iniciar visita (captura GPS inicio + valida geocerca) | ✅ |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/completar` | Completar visita (resultado, firma, foto, GPS fin; crea `RegistroGestion` por actividad) | ✅ |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/registrar-pago` | Registrar pago dentro de la visita (real: `/api/rutasvisita/visitas/{agendaId}/registrar-pago`) | ✅ |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/cancelar` | Cancelar visita | 🔜 |

### Torre de Control / estadísticas

| Método | Endpoint | Descripción | Estado |
|--------|----------|-------------|--------|
| GET | `/api/rutas/activas` | Rutas y visitas en curso para el mapa | 🔜 |
| GET | `/api/rutas/{id}/recorrido` | Puntos GPS del recorrido de una ruta | 🔜 |
| GET | `/api/rutas/estadisticas` | Estadísticas de visitas (por fecha, gestor) | 🔜 |
| GET | `/api/rutas/{id}/detalle` | Detalle completo de ruta con visitas | ✅ |

## 8. Entidades Involucradas

### Existentes (a reutilizar)

- `RutaVisita`
- `AgendaGestion`
- `GestionCobranza`
- `Prestamo`
- `Cliente` (con latitud/longitud)
- `Cuota` / `PlanPago`
- `Pago`
- `RegistroGestion`
- `TipoGestion` (catálogo)
- `EstadoAgenda` (catálogo)
- `EstadoRuta` (catálogo)
- `GestorCobranza`

### Nuevos / Modificaciones

| Entidad | Cambio | Estado |
|---------|--------|--------|
| `RutaVisita` | Agregar `bool EsRutaCobroAutomatica` (default false) | ✅ |
| `AgendaGestion` | Agregar `Guid? RegistroGestionId` (para vincular el registro de gestión creado al finalizar) | ✅ |
| `AgendaGestion` | Agregar `Resultado`, `PersonaContacto`, `FirmaBase64`, `EvidenciaFotografica`, `DentroGeocerca`, `DistanciaGeocercaMts` | ✅ |
| `Cliente` | Agregar `int? RadioGeocercaMts` (default 100) | ✅ |
| `ParametroGeneral` | Agregar `RutaCobro.RadioGeocercaMts`, `RutaCobro.TiempoMinimoVisitaMinutos`, `RutaCobro.ResultadosVisita`, `RutaCobro.HoraGeneracion`, `Sistema.ZonaHoraria` | ✅ |
| `TipoGestion` | Agregar `bool ActivaParaVisita` (catálogo de actividades de visita) | ✅ |
| `RegistroGestion` | Agregar `Guid? AgendaGestionId` (relación inversa) | ✅ |
| `RegistroGestion` | Agregar `Guid? PagoId` (pago registrado durante la visita) | ✅ |
| `AgendaGestion` | Agregar `Guid? PagoId` (pago asociado a la visita) | ✅ |
| `Pago` | Agregar `Guid? AgendaGestionId` (visita que originó el pago) | ✅ |

## 9. Servicios Nuevos / Modificados

### Nuevos

| Servicio | Responsabilidad | Estado |
|----------|-----------------|--------|
| `GeneradorRutasCobroService` | Revisa cuotas, agrupa, optimiza orden y crea rutas/visitas | ✅ |
| `GeocercaService` | Calcular distancia GPS, validar dentro/fuera de geocerca y resultados de visita | ✅ |
| `ZonaHorariaService` | Zona horaria del negocio (`Sistema.ZonaHoraria`) para fechas de calendario | ✅ |
| `RutaCobroBackgroundService` | Ejecuta `GeneradorRutasCobroService` diariamente a la hora configurada (default 22:00) | ✅ |
| `VisitaEjecucionService` | Iniciar/finalizar visita, calcular duración, crear RegistroGestion (absorbido en `RutaVisitaService`) | ✅ |
| `VisitaPagoService` | Registrar pago asociado a una visita (valida visita `EnCurso` y préstamo, vincula `AgendaGestion.PagoId` y `Pago.AgendaGestionId`) | ✅ |
| `RutaEstadisticasService` | KPIs de rutas y visitas | 🔜 |

### Modificados

| Servicio | Cambio | Estado |
|----------|--------|--------|
| `RutaVisitaService` | Validación de geocerca al iniciar visita; resultado/duración/firma/foto al completar; crea `RegistroGestion` por actividad; vincula `RegistroGestion.PagoId` cuando la visita tiene pago; transacción | ✅ |
| `PagoService` | Permitir recibir `AgendaGestionId` opcional para vincular pago con visita | ✅ |
| `RegistroGestionService` | Permitir recibir `AgendaGestionId` opcional para vincular registro con visita | 🔜 |
| `MoraBackgroundService` | No cambia; continúa detectando mora, pero ahora las rutas automáticas también la usarán como input | — |
| `DashboardService` / `ManualTipoCambioProvider` / `SimuladorService` | Métricas y fechas en zona horaria local (`Sistema.ZonaHoraria`) | ✅ |

## 10. UI/UX

### Web: `/rutas`

- ✅ Botón "Generar Rutas de Cobro" (solo `Rutas.Manage`) con diálogo de fecha + preview de sugerencias por gestor.
- ✅ Chip **Automática/Manual** en el grid según `EsRutaCobroAutomatica`.
- ⏳ Tab "Rutas automáticas de cobro" separado de rutas manuales (pendiente de refinar la segmentación del grid).

### Web: detalle de ruta / ejecución de visita

- ✅ `RutaVisitaDetalleDialog`: columna geocerca (Dentro/Fuera + distancia), duración y resultado por visita; GPS automático al iniciar.
- ✅ `CompletarVisitaDialog` ampliado: actividades multi-select, resultado (obligatorio), persona de contacto, notas, GPS de fin, firma (SignaturePad) y evidencia fotográfica. Recibe `ActividadPreseleccionadaIds` para preseleccionar los chips elegidos en la tarjeta de la visita.
- ✅ Flujo guiado móvil-first en `UI.Shared` (compartido web + MAUI):
  - `/mis-rutas` (`MisRutas.razor`): rutas del gestor autenticado vía `GET /api/rutasvisita/gestor/{gestorId}`, tarjetas con progreso (X/Y visitas), secciones "Por ejecutar" (Programada/EnCurso) y "Finalizadas", auto-refresh 30 s con `PeriodicTimer`.
  - `/rutas/{id}/ejecutar` (`EjecutarRuta.razor`): header con progreso, tarjetas por visita ordenadas por fecha programada con borde de color por estado, chips dinámicos de actividades (`TiposGestion.ActivaParaVisita`), botones inline (iniciar ruta/visita, registrar pago si `PrestamoId`, completar visita), footer sticky, aviso de geocerca y scroll automático a la siguiente visita pendiente.
  - `/rutas` (`Rutas.razor`): botón "Mis Rutas" + acción "Ejecutar ruta" por fila.

### Web: `/actividades`

- ✅ Página de administración del catálogo de actividades de visita (`TipoGestion.ActivaParaVisita`): crear/editar/desactivar actividades y alternar su disponibilidad en el `CompletarVisitaDialog`.

### Web: `/torre-control`

- ✅ Mapa Leaflet con pines de rutas/visitas activas y KPIs (`KpiCard`: rutas en curso, visitas en curso/completadas, fuera de geocerca, cobros y monto del día, alertas prolongadas, gestores en campo).
- ✅ Feed de actividades y alertas en tiempo real (SignalR): `VisitaIniciada`, `VisitaFinalizada`, `AlertaGeocerca`, `AlertaVisitaProlongada` (grupos por tenant).
- ✅ Página rediseñada por **pestañas de flujo del usuario** sobre un único mapa Leaflet compartido: **En vivo** (KPIs + visitas/rutas activas), **Clientes** (cartera con geocercas, switch Geocercas, selector "Centrar en cliente", lista lateral clickeable), **Histórico** (desde/hasta/gestor con Aplicar/Limpiar, puntos por estado, lista clickeable) y **Ruta por día** (fecha/gestor + tarjetas de ruta con "Ver recorrido", polyline con puntos numerados). Labels permanentes en los puntos + popup con el resumen al hacer clic; leyenda y panel lateral contextual por vista.
- ✅ Backend: `GET /api/rutasvisita/activas`, `GET /api/rutasvisita/estadisticas`, `GET /api/rutasvisita/{rutaId}/recorrido`, y los endpoints de mapa `GET /api/rutasvisita/clientes`, `GET /api/rutasvisita/visitas?desde=&hasta=&gestorId=`, `GET /api/rutasvisita/rutas-dia?fecha=&gestorId=` (política `Visitas.ControlTower`); auth del hub vía `?access_token=` y token desde `GET /api/torre-control/token` (cookie Web / fetch Web.Client / SecureStorage MAUI).
- ✅ Alertas de visita prolongada emitidas por `VisitaProlongadaBackgroundService` (con `ITenantContext` fijado por scope).
- ✅ Leaflet self-hosted en `UI.Shared/wwwroot/lib/leaflet` (se eliminó el CDN; `init` con diagnóstico y reintento en `TorreControl.razor`).
- Panel de estadísticas ampliado, recorridos por gestor y reportes quedan para la Fase 8 (TORRE-CONTROL.md).

### MAUI (Fase 9)

> El alcance MAUI offline-first se movió de la Fase 7 a la **Fase 9** ([FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md)).
> Incluye: pantalla "Mi ruta de hoy", lista de visitas ordenadas, inicio/fin de visita con GPS/firma/foto, registro de pago offline, captura de clientes, recorrido optimizado, dashboard del gestor, impresión de recibos vía Bluetooth y sincronización automática.

## 11. Criterios de Aceptación

- [ ] Generación automática de rutas de cobro a partir de cuotas vencidas/próximas.
- [ ] Agrupación por gestor y fecha, ordenación por proximidad geográfica.
- [ ] Inicio de ruta desde web y MAUI (web ✅).
- [x] Inicio de visita capturando GPS y hora de inicio.
- [ ] Validación de geocerca del cliente (advertencia, no bloqueo).
- [ ] Finalización de visita con resultado, duración, firma, foto y notas (resultado/duración ✅).
- [x] Creación automática de `RegistroGestion` vinculado a la visita (uno por actividad seleccionada).
- [x] Registro de pago dentro de una visita de cobro.
- [x] Flujo guiado de ejecución de ruta móvil-first desde web (`/mis-rutas` + `/rutas/{id}/ejecutar`), reutilizable en MAUI.
- [x] Torre de Control muestra rutas/visitas activas, mapa, feed y alertas en tiempo real (SignalR).
- [x] Estadísticas de rutas y visitas (`GET /api/rutasvisita/estadisticas`).
- [ ] Funcionamiento offline en MAUI. (movido a **Fase 9**)

**Verificado E2E (ciclo completo, Fases A/B):** crear ruta → `201`; iniciar ruta → `200`; iniciar visita → `200`; completar visita con `ActividadIds=[Visita, Georreferencia]` y `Resultado="Pago acordado"` → `200` y **2 filas** en `prestamos.registros_gestion` (una por actividad). `Resultado` se valida contra los valores permitidos (`Atendido`, `No atendido`, `Pago acordado`, `Dirección errónea`); cualquier otro devuelve `400`.

**Verificado E2E (flujo guiado, Fase C + UI ejecución):** ruta `Cobro 2026-08-05 - David Rodriguez Zapata` → `iniciar` → `200`; visita 1 (`PRES000002`) → `iniciar` (dentro de geocerca, 0 m) → `registrar-pago` (cuota 983.33) → `200` con `PagoId` → `completar` con `ActividadIds=[Visita, Desembolso]` y `Resultado="Atendido"` → `200` (**2** `RegistroGestion` con `pago_id`); visita 2 (`PRES000001`) → `iniciar` → `completar` con `ActividadIds=[Visita]` y `Resultado="Pago acordado"` → `200` (**1** `RegistroGestion`, sin pago); ruta → `completar` → `200` y queda **Completada**. El endpoint `GET /api/rutasvisita/gestor/{gestorId}` ahora devuelve visitas completas con `DireccionCliente`/`TelefonoCliente`.

## 12. Plan de Implementación

### Fase A — Ciclo de vida de visita con geocerca (base) ✅

1. ✅ Agregar campos a `Cliente` y `AgendaGestion`/`RegistroGestion` (`RadioGeocercaMts`, `Resultado`, `PersonaContacto`, `FirmaBase64`, `EvidenciaFotografica`, `DentroGeocerca`, `DistanciaGeocercaMts`, `RegistroGestionId`, `AgendaGestionId`).
2. ✅ Crear `GeocercaService` para cálculo de distancia y validación.
3. ✅ Refactorizar `RutaVisitaService.IniciarVisitaAsync` / `CompletarVisitaAsync` para:
   - Validar geocerca (advertencia, no bloqueo).
   - Calcular duración (fin − inicio).
   - Crear `RegistroGestion` tipo "Visita" al finalizar + uno por actividad adicional seleccionada (transacción).
4. ✅ Endpoints de ejecución de visita en `RutasVisitaController` (inician/completan y devuelven `AgendaGestionDto`).
5. ✅ UI web: `CompletarVisitaDialog` ampliado (actividades, resultado, firma, foto, GPS) y `RutaVisitaDetalleDialog` (geocerca/duración/resultado). Vista móvil `/rutas/{id}/ejecutar` + `/mis-rutas` implementada en `UI.Shared` (flujo guiado, compartido web + MAUI).
6. ✅ Catálogo de actividades: `TipoGestion.ActivaParaVisita` + seed `SeedActividadesVisita` + CRUD `/api/actividades` + página `/actividades`.

**Entregable:** visitas ejecutables desde web con GPS, duración, geocerca y RegistroGestion.

### Fase B — Generador automático de rutas de cobro ✅

1. ✅ Crear `GeneradorRutasCobroService` con algoritmo de ordenación por proximidad (vecino más cercano).
2. ✅ Crear `RutaCobroBackgroundService` programado a la hora configurable (`RutaCobro.HoraGeneracion`, default 22:00, por tenant).
3. ✅ Endpoint `POST /api/rutas/generar-cobro` y `GET /api/rutas/pendientes-cobro`.
4. ✅ `RutaVisita.EsRutaCobroAutomatica` mostrado en el grid de `/rutas` (chip Automática/Manual).
5. ✅ UI de generación con preview de rutas sugeridas antes de confirmar (`GenerarRutasCobroDialog`).

**Entregable:** rutas de cobro se generan automáticamente cada noche, o bajo demanda desde la UI.

**Notas de fixes / mejoras recientes (Fase B+):**
- `RutaVisitaService.CreateAsync` devolvía `500` (`DbUpdateConcurrencyException`) al crear la primera visita: agregar `AgendaGestion` solo vía `ruta.Visitas.Add(...)` dejaba la entidad en estado `Modified`. Se corrigió recopilando las agendas en una lista y usando `_unitOfWork.AddRangeAsync(agendas, ...)` antes del `SaveChanges`.
- `IniciarRutaAsync`/`CancelarRutaAsync` lanzaban `NullReferenceException` al leer `ruta.EstadoRuta.Nombre`: usaban `GetByIdAsync` (sin incluir navegaciones). Se cambiaron a `GetWithVisitasAsync`. El flujo completo quedó verificado E2E (crear → iniciar → completar).
- **Generación con todo lo atrasado:** `GeneradorRutasCobroService.ObtenerCuotasAtrasadasAsync` ahora incluye cuotas `Pendiente` o `Vencida` con `FechaVencimiento <= fecha objetivo` (todo lo atrasado, no solo las ya marcadas como `Vencida` por el background de mora). Anteriormente una cuota en gracia (ej. vence día 5, hoy día 6, aún no entra en mora) quedaba fuera.
- **Auto-crear GestionCobranza:** préstamos con cuotas atrasadas que no tienen gestión de cobranza ahora crean una automáticamente en estado `EnMora`, usando el gestor del préstamo. Si el préstamo no tiene gestor, la gestión se crea sin gestor y queda visible en `/cobranza` para asignación manual (no se agrega a ninguna ruta).
- **Agregar a ruta existente:** al generar para una fecha donde el gestor ya tiene una ruta automática, las nuevas visitas pendientes se **agregan** a esa ruta en lugar de omitir al gestor por completo. Se evita cargar/modificar la entidad `RutaVisita` existente para prevenir `DbUpdateConcurrencyException`; las nuevas `AgendaGestion` se insertan directamente con `RutaVisitaId` y las agendas `PrimeraVisita` sueltas se reasignan por FK.
- **Cierre diario de rutas abiertas:** `RutaCobroBackgroundService` invoca `CerrarRutasVencidasAsync` antes de generar. Rutas automáticas de días anteriores que quedaron `Programada` o `EnCurso` se cierran: pasan a `Completada` si tuvieron al menos una visita `Realizada` (visitas `EnCurso` se marcan `Realizada`); de lo contrario se marcan `Cancelada`. Los cobros no pagados se vuelven a incluir automáticamente al generar la ruta del día siguiente.

### Fase C — Registro de pago dentro de la visita ✅

1. ✅ Modificar `PagoService` para aceptar `AgendaGestionId` opcional (`Pago.AgendaGestionId`).
2. ✅ Crear `VisitaPagoService` (valida visita `EnCurso`, valida que el préstamo del pago corresponde a la visita y vincula `AgendaGestion.PagoId`).
3. ✅ Agregar endpoint `POST /api/rutasvisita/visitas/{agendaId}/registrar-pago`.
4. ✅ Agregar UI de pago rápido dentro de la tarjeta de visita (botón en `RutaVisitaDetalleDialog` + `PagoFormDialog` + recibo).
5. ✅ Vincular `RegistroGestion` con `PagoId` cuando corresponda (en `CompletarVisitaAsync`).

**Entregable:** el gestor cobra y registra el pago sin salir de la visita.

**Verificación E2E (Fase C):** ruta Programada → `iniciar` → `200`; visita → `iniciar` → `200` (EnCurso); `registrar-pago` (monto de la cuota) → `200`, recibo `R000004`, cuota 2 → `Pagada`, saldo actualizado; en BD `pagos.agenda_gestion_id` y `agendas_gestion.pago_id` apuntan al pago; `completar` → `200` y el `registros_gestion` de la visita queda con `pago_id` del recibo. Validación: pago en visita no `EnCurso` → `400` ("Solo se puede registrar pagos en visitas que estén en curso").

### Fase D — Torre de Control en tiempo real ✅

1. ✅ SignalR hub `/hubs/visitas` (`VisitaHub`) con eventos: `VisitaIniciada`, `VisitaFinalizada`, `AlertaGeocerca`, `AlertaVisitaProlongada`; grupos por tenant (`tenant-{tenantId}`); JWT vía `?access_token=` solo en rutas `/hubs`; `SignalRVisitaEventoPublisher` traduce los eventos de dominio.
2. ✅ `RutaEstadisticasService` con KPIs (rutas/visitas en curso, completadas hoy, duración promedio, % dentro de geocerca, cobros y monto del día, alertas prolongadas, gestores en campo).
3. ✅ Endpoints reales: `GET /api/rutasvisita/activas`, `GET /api/rutasvisita/{rutaId}/recorrido`, `GET /api/rutasvisita/estadisticas` (política `Visitas.ControlTower`).
4. ✅ `/torre-control` en `UI.Shared` (`TorreControl.razor`): mapa Leaflet + KPIs (`KpiCard`) + feed/alertas en vivo; auth del hub por `accessTokenFactory` con `GET /api/torre-control/token` (cookie Web / fetch Web.Client / SecureStorage MAUI).
5. ✅ `VisitaProlongadaBackgroundService` emite la alerta de visitas prolongadas (fija `ITenantContext` por scope).
6. ✅ Rediseño por pestañas de flujo del usuario (En vivo / Clientes / Histórico / Ruta por día) sobre un único mapa Leaflet: endpoints de mapa `GET /api/rutasvisita/clientes`, `GET /api/rutasvisita/visitas?desde=&hasta=&gestorId=` y `GET /api/rutasvisita/rutas-dia?fecha=&gestorId=` (`RutaEstadisticasService`), labels permanentes + popup, geocercas, selector de cliente, filtros de histórico y recorrido por ruta. Leaflet self-hosted. Fix `GetClientesMapaAsync` (gestor por `GestorCobranza.Id`).

**Entregable:** supervisor ve en vivo las rutas, alertas y estadísticas.

**Verificado E2E (Fase D):** JWT con claims `Visitas.*`; `activas` (1 visita EnCurso) / `estadisticas` / `recorrido` → 200, sin token → 401; negotiate del hub con token → 200, sin token → 401; Web Server `GET /api/torre-control/token` → 200 con sesión / 401 sin sesión; cliente SignalR recibió en vivo `VisitaIniciada`, `AlertaGeocerca`, `VisitaFinalizada` (ciclo iniciar ruta → iniciar visita → completar) y `AlertaVisitaProlongada` del background.

### Fase E — MAUI offline-first (movido a Fase 9)

El desarrollo MAUI offline-first ahora es la **Fase 9** del roadmap. Ver:

- [FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md) — roadmap ampliado (SQLite, sync, visitas, clientes, recorrido, dashboard, impresión BT).
- [ROADMAP-MAUI-TORRE-CONTROL.md](./ROADMAP-MAUI-TORRE-CONTROL.md) — diseño técnico histórico de entidades locales y arquitectura de sincronización.

**Entregable:** gestor de campo puede trabajar toda la jornada sin internet.

## 13. Dependencias

- ✅ Finalizar FASE 5 (gestión de cartera, refinanciación, plantillas) — completada.
- ✅ Finalizar FASE 6 (Pagos UI) — completada; el pago en visita reutilizará el flujo de `PagoService`.
- ✅ Definir parámetros generales de geocerca, duración mínima, resultados de visita y hora de generación (`RutaCobro.*`) + zona horaria (`Sistema.ZonaHoraria`).
- Disponer de coordenadas GPS actualizadas en `Cliente` para que la optimización funcione.

## 14. Próximos Pasos

1. ✅ Roadmap operativo definido en [ROADMAP-FASE7-RUTAS-COBRO.md](./ROADMAP-FASE7-RUTAS-COBRO.md) (inventario del código, fases A–E y criterios).
2. ✅ Fase 6 (Pagos UI) cerrada; el pago dentro de la visita reutilizará `PagoService.RegistrarPagoAsync`.
3. ✅ Definir catálogo de actividades de visita y resultados (`Atendido`, `No atendido`, `Pago acordado`, `Dirección errónea`).
4. ✅ Empezar implementación de la Fase A (ciclo de vida de visita con geocerca).
5. ✅ Implementar la Fase B (generador automático de rutas + background + UI con preview).
6. ✅ Verificar E2E el ciclo completo (crear ruta → iniciar ruta → iniciar visita → completar con multi-actividad → 2 `RegistroGestion`) y corregir los bugs detectados (`CreateAsync` 500 y NRE en iniciar/cancelar ruta).
7. ✅ Implementar la Fase C (registro de pago dentro de la visita): endpoint, `VisitaPagoService`, `Pago.AgendaGestionId`, `AgendaGestion.PagoId`, `RegistroGestion.PagoId` y botón "Registrar pago" en el detalle de ruta. Script para BD existentes: `docs/sql/rutas_cobro_fase_c_pago_visita.sql`.
8. ✅ Implementar el flujo guiado de ejecución móvil-first en `UI.Shared` (`/mis-rutas` + `/rutas/{id}/ejecutar`), verificado E2E (iniciar ruta → visita con pago y actividades → completar → finalizar ruta). `GetByGestorAsync` ahora incluye visitas completas (`DireccionCliente`/`TelefonoCliente`).
10. ✅ Implementar la Fase D (endpoints/estadísticas/hub SignalR + página `/torre-control` con mapa/KPIs/feed), verificada E2E en vivo (VisitaIniciada/AlertaGeocerca/VisitaFinalizada/AlertaVisitaProlongada). Fix: `VisitaProlongadaBackgroundService` fija `ITenantContext` por scope. Rediseño de la página por pestañas (En vivo / Clientes / Histórico / Ruta por día) con endpoints de mapa `clientes`, `visitas` y `rutas-dia`, labels permanentes + popup, geocercas, filtros y recorrido por ruta; Leaflet self-hosted y `init` con reintento; fix `GetClientesMapaAsync` (gestor por `GestorCobranza.Id`).
9. ✅ Resolver duplicación de agendas en `GenerarAsync`: el generador ahora **vincula** la agenda PrimeraVisita suelta (`RutaVisitaId` NULL) a la ruta en lugar de copiarla, y deduplica por gestión dentro de cada ruta (regla "una ruta no puede tener clientes duplicados"). Aplicable a BD existentes con `docs/sql/rutas_cobro_dedupe_fix.sql`. Verificado E2E: generar para 05/08 vinculó `d783752f`, `42b462e6` y `3010d537` a sus rutas (sin copias) y las rutas quedaron sin gestiones repetidas.
11. ➡️ Ajustar/alinear migraciones o crear el script `docs/sql/rutas_cobro_dinamico.sql` para BD existentes.
