# Caso de Uso: Torre de Control

| Campo | Valor |
|-------|-------|
| **Estado** | **PENDIENTE** |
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
| GET | `/api/visitas/activas` | Visitas en curso |
| GET | `/api/visitas/historial` | Historial de visitas |
| GET | `/api/visitas/{id}` | Detalle de visita |
| GET | `/api/gestores/ubicacion` | Última ubicación GPS de gestores |
| GET | `/api/reportes/visitas` | Métricas de visitas |
| GET | `/api/reportes/actividades` | Resumen de actividades |
| GET | `/api/clientes/{id}/geocerca` | Datos de geocerca del cliente |

### SignalR Hub

```csharp
// Hub: /hubs/visitas
public interface IVisitHubClient
{
    Task VisitaIniciada(VisitaActivaDto visita);
    Task VisitaFinalizada(VisitaFinalizadaDto visita);
    Task GestorEntroGeocerca(string gestorId, string clienteId);
    Task GestorSalioGeocerca(string gestorId, string clienteId);
    Task AlertaVisitaProlongada(AlertaDto alerta);
}
```

## 7. Entidades Involucradas

- `RutaVisita`
- `GestionCobranza`
- `VisitaLocal` (MAUI)
- `Cliente`
- `GestorCobranza`
- `UserSupervisionAssignment`

## 8. UI/UX

- **Web**: layout de dos columnas (mapa grande + panel de alertas/actividades), grids de reportes, filtros en toolbar.
- **MAUI**: la Torre de Control es principalmente web; en MAUI se puede ofrecer una vista reducida de "Mi actividad" o notificaciones push.

## 9. Consideraciones MAUI

- MAUI envía eventos de GPS al servidor vía API/WebSocket.
- Las visitas se registran offline y se sincronizan; el servidor dispara eventos SignalR.
- El mapa web usa Leaflet/MapLibre vía JSInterop.
- Los reportes requieren datos ya sincronizados al servidor.

## 10. Criterios de Aceptación

- [ ] Mapa carga clientes y gestores.
- [ ] Feed de actividades se actualiza en tiempo real.
- [ ] Se generan alertas de geocerca y visitas prolongadas.
- [ ] Se filtran visitas por gestor, fecha y estado.
- [ ] Reportes muestran métricas correctas.
- [ ] Funciona en web (MAUI solo recibe notificaciones).

## 11. Próximos Pasos / Mejoras

- Tracking continuo de gestor (no solo inicio/fin de visita).
- Geocercas poligonales.
- Video/foto de evidencia en visita.
- Notificaciones push a supervisores.

## 12. Dependencias

- Finalizar Fase 1 del roadmap MAUI: visitas offline + GPS + geocerca.
- Finalizar Fase 2: sync operaciones bidireccional.
- Luego implementar Fase 3: Torre de Control Web.
