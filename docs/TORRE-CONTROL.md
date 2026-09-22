# Caso de Uso: Torre de Control

| Campo | Valor |
|-------|-------|
| **Estado** | **Base Fase D implementada y verificada E2E** (hub SignalR + activas/estadísticas/recorrido + página `/torre-control` con mapa, KPIs y feed). **Página rediseñada por pestañas de flujo del usuario** (En vivo, Clientes, Histórico, Ruta por día, Trazabilidad) con filtros por vista, leyenda, labels permanentes y panel lateral contextual. El dashboard completo (recorridos por gestor con tracking continuo, reportes) queda para la Fase 8. |
| **Módulo** | Cobranza / Supervisión |
| **Página** | `/torre-control` |
| **Permisos clave** | `Visitas.ControlTower`, `Visitas.ReadAll` |

## 1. Objetivo

Proporcionar a supervisores y gerentes un dashboard web de supervisión en tiempo real de las actividades de los gestores de cobranza: visitas activas, ubicación en mapa, recorridos, alertas y reportes.

## 2. Alcance

- Mapa en vivo con pines de gestores y clientes.
- Feed de actividades en tiempo real (SignalR).
- Alertas de visitas prolongadas, fuera de geocerca y gestor sin GPS.
- Reportes de visitas y actividades.
- Filtros por gestor, supervisor, fecha, estado y geocerca.
- Detalle de visita con timeline y recorrido.

## 3. Requisitos Funcionales

| ID | Requisito |
|----|-----------|
| RF1 | Mostrar mapa con ubicación actual de gestores activos. |
| RF2 | Mostrar pines de clientes con geocerca (círculo). |
| RF3 | Mostrar recorrido del gestor durante el día (polyline). |
| RF4 | Feed de actividades en tiempo real: visita iniciada, visita finalizada, entra/sale geocerca. |
| RF5 | Alertas visuales y sonoras para visitas fuera de geocerca o prolongadas. |
| RF6 | Grid de visitas activas e históricas con filtros. |
| RF7 | Detalle de visita: inicio, fin, duración, coordenadas, observación, resultado geocerca. |
| RF8 | Reporte de visitas por gestor/supervisor: duración promedio, % dentro geocerca, visitas completadas. |
| RF9 | Reporte de actividades diario/semanal/mensual. |
| RF10 | Exportar reportes a Excel/CSV. |

## 4. Flujo Principal

```
1. Supervisor con permiso Visitas.ControlTower navega a /torre-control.
2. Sistema carga mapa con clientes y gestores activos.
3. SignalR se conecta al hub de visitas.
4. Al iniciar una visita, el mapa y el feed se actualizan en tiempo real.
5. Supervisor filtra por gestor o fecha.
6. Supervisor consulta detalle de visita y recorrido.
```

## 5. Reglas de Negocio

- Solo usuarios con `Visitas.ControlTower` pueden acceder.
- Un supervisor solo ve gestores y clientes de su jurisdicción (subordinados).
- Las visitas se consideran "prolongadas" si exceden el tiempo configurado por parámetro.
- Fuera de geocerca se determina al inicio de la visita (no tracking continuo).
- El recorrido se compone de los puntos GPS registrados al inicio/fin de cada visita.

## 6. API Endpoints

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| GET | `/api/rutasvisita/activas` | Visitas en curso (implementado, `Visitas.ControlTower`) |
| GET | `/api/rutasvisita/estadisticas` | KPIs de rutas/visitas (implementado) |
| GET | `/api/rutasvisita/{rutaId}/recorrido` | Recorrido de una ruta (implementado) |
| GET | `/api/rutasvisita/clientes` | Clientes con ubicación para el mapa (implementado, `Visitas.ControlTower`) |
| GET | `/api/rutasvisita/visitas?desde=&hasta=&gestorId=` | Histórico de visitas por rango de fechas y gestor para el mapa (implementado, `Visitas.ControlTower`) |
| GET | `/api/rutasvisita/rutas-dia?fecha=&gestorId=` | Rutas de un día por fecha y gestor con sus visitas con ubicación (implementado, `Visitas.ControlTower`) |
| GET | `/api/registrosgestion/gestor/{gestorId}?desde=&hasta=` | Trazabilidad completa del gestor (visitas, pagos, captación, cierre…): lista de `RegistroGestionDto` con firma/evidencia (implementado, `Visitas.ControlTower`; el cliente web la consume vía BFF `api/proxy/registrosgestion/...`) |
| GET | `/api/torre-control/token` | Token SignalR + hubUrl para el hub (Web Server, cookie `access_token`) |
| GET | `/api/visitas/historial` | Historial de visitas (Fase 8) |
| GET | `/api/visitas/{id}` | Detalle de visita (Fase 8) |
| GET | `/api/gestores/ubicacion` | Última ubicación GPS de gestores (Fase 8) |
| GET | `/api/reportes/visitas` | Métricas de visitas (Fase 8) |
| GET | `/api/reportes/actividades` | Resumen de actividades (Fase 8) |
| GET | `/api/clientes/{id}/geocerca` | Datos de geocerca del cliente (Fase 8) |

### SignalR Hub

```csharp
// Hub: /hubs/visitas  (implementado: grupos por tenant `tenant-{tenantId}`,
// JWT vía `?access_token=` solo en rutas /hubs; eventos emitidos por
// SignalRVisitaEventoPublisher; AlertaVisitaProlongada por VisitaProlongadaBackgroundService)
public interface IVisitHubClient
{
    Task VisitaIniciada(VisitaActivaDto visita);
    Task VisitaFinalizada(VisitaFinalizadaDto visita);
    Task GestorEntroGeocerca(string gestorId, string clienteId);
    Task GestorSalioGeocerca(string gestorId, string clienteId);
    Task AlertaVisitaProlongada(AlertaDto alerta);
}
```

Eventos implementados en el cliente (`TorreControl.razor`): `VisitaIniciada`, `VisitaFinalizada`, `AlertaGeocerca`, `AlertaVisitaProlongada`. Auth del cliente por `accessTokenFactory` (re-fetch del token en cada reconnect).

## 7. Entidades Involucradas

- `RutaVisita`
- `GestionCobranza`
- `VisitaLocal` (MAUI)
- `Cliente`
- `GestorCobranza`
- `UserSupervisionAssignment`

## 8. UI/UX

- **Web**: página `/torre-control` organizada en **pestañas por flujo del usuario**, con un solo mapa compartido (Leaflet, self-hosted en `wwwroot/lib/leaflet`) y panel lateral contextual por vista:
  - **En vivo**: KPIs (`KpiCard`) + mapa con rutas/visitas activas y feed/alertas en tiempo real (SignalR).
  - **Clientes**: mapa de la cartera con geocercas (switch para mostrar/ocultar), selector "Centrar en cliente" y lista lateral clickeable con resumen.
  - **Histórico**: filtros desde/hasta/gestor + botones Aplicar/Limpiar; puntos de visitas por estado (color) y lista lateral clickeable con centrado en el punto.
  - **Ruta por día**: fecha/gestor + tarjetas de ruta (gestor, visitas totales/con ubicación) con botón "Ver recorrido" (polyline con puntos numerados y estado/resultado de cada visita).
  - **Trazabilidad**: uno o varios gestores + desde/hasta; las actividades se **agrupan por gestor y por día** en **cards responsivas** (1 columna en celular, grid de 2-4 columnas en web). Cada card: tipo, hora, duración, cliente, resultado, notas, GPS y **firma + evidencia fotográfica** con **preview en miniatura y botón de descarga** (`EvidenciaImagen` con `PermitirDescarga` + `downloadDataUri` en `app.js`; en línea se descargan por el proxy firmado `/api/archivos`, sin conexión se avisa "Disponible al conectarse a internet").
  - Labels permanentes breves en los puntos (nombre del cliente, o índice en el recorrido) + **popup** con el resumen completo al hacer clic. Leyenda y descripción por pestaña.
- **MAUI**: la Torre de Control es principalmente web; en MAUI se puede ofrecer una vista reducida de "Mi actividad" o notificaciones push.

## 9. Consideraciones MAUI

- MAUI envía eventos de GPS al servidor vía API/WebSocket.
- Las visitas se registran offline y se sincronizan; el servidor dispara eventos SignalR.
- El mapa web usa Leaflet/MapLibre vía JSInterop.
- Los reportes requieren datos ya sincronizados al servidor.

## 10. Criterios de Aceptación

- [x] Mapa carga clientes y visitas activas (Leaflet + JSInterop). — base Fase D
- [x] Feed de actividades se actualiza en tiempo real (SignalR). — base Fase D
- [x] Se generan alertas de geocerca y visitas prolongadas. — base Fase D
- [x] Se filtran visitas por gestor, fecha y estado. — pestañas Clientes / Histórico / Ruta por día
- [x] Mapa de clientes con geocercas y centrado por cliente (pestaña Clientes).
- [x] Recorrido por ruta en el mapa con puntos numerados (pestaña Ruta por día).
- [x] Labels permanentes + popup con resumen al hacer clic en un punto.
- [ ] Reportes muestran métricas correctas. — Fase 8
- [x] Funciona en web (MAUI solo recibe notificaciones; página compartida en `UI.Shared` con token desde SecureStorage). — base Fase D

## 11. Próximos Pasos / Mejoras

- [x] Base Fase D: hub, endpoints, página `/torre-control` (mapa + KPIs + feed), verificado E2E.
- [x] Página rediseñada por pestañas (En vivo / Clientes / Histórico / Ruta por día) con endpoints `clientes`, `visitas` y `rutas-dia`, labels permanentes, popups, geocercas y panel lateral contextual.
- Recorrido del gestor por día en el mapa (polyline por gestor, no solo por ruta).
- Tracking continuo de gestor (no solo inicio/fin de visita).
- Filtros por supervisor, estado y geocerca (los filtros de gestor/fecha ya existen por pestaña).
- Reportes de visitas/actividades y exportación Excel/CSV.
- Geocercas poligonales.
- Video/foto de evidencia en visita.
- Notificaciones push a supervisores.

## 12. Dependencias

- ✅ Fase D de Rutas de Cobro (hub SignalR + endpoints + página base) — implementada.
- MAUI (Fases 1-2 del roadmap MAUI): el gestor inicia/finaliza visitas con GPS desde la app; la Torre de Control los ve en vivo vía el hub.
- Los reportes y filtros de la Fase 8 dependen de que las visitas se sincronicen desde MAUI.
