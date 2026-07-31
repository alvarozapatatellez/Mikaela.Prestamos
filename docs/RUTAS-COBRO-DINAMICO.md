# Caso de Uso: Rutas de Cobro Dinámicas

| Campo | Valor |
|-------|-------|
| **Estado** | **En diseño — Roadmap definido (Fase 7: [ROADMAP-FASE7-RUTAS-COBRO.md](./ROADMAP-FASE7-RUTAS-COBRO.md))** |
| **Módulo** | Cobranza / Rutas de Visita / Torre de Control |
| **Página** | `/rutas`, `/rutas/{id}/ejecutar`, `/torre-control` |
| **Permisos clave** | `Rutas.Read`, `Rutas.Manage`, `Cobranza.Read`, `Cobranza.Manage`, `Visitas.ControlTower` |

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
- Soportar ejecución offline en MAUI con sincronización posterior.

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
- Al finalizar una visita se crea un `RegistroGestion` con tipo "Visita" y el resultado capturado.
- Si dentro de la visita se registra un pago, el `RegistroGestion` debe referenciar el `PagoId`.
- Una visita de cobro puede derivar en: pago registrado, acuerdo de pago, cliente no atendido, dirección errónea, etc.
- Las rutas manuales (creadas en `/rutas`) siguen funcionando igual; las automáticas se distinguen por un flag `EsRutaCobroAutomatica`.

## 7. API Endpoints

### Generación de rutas

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| POST | `/api/rutas/generar-cobro` | Generar rutas automáticas para una fecha objetivo (admin/supervisor) |
| GET | `/api/rutas/pendientes-cobro` | Listar préstamos/cuotas pendientes de cobro para una fecha |

### Ejecución de rutas y visitas

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| POST | `/api/rutas/{id}/iniciar` | Iniciar ruta |
| POST | `/api/rutas/{id}/completar` | Completar ruta |
| POST | `/api/rutas/{id}/cancelar` | Cancelar ruta |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/iniciar` | Iniciar visita (captura GPS inicio) |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/completar` | Completar visita (resultado, firma, foto, GPS fin) |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/registrar-pago` | Registrar pago dentro de la visita |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/cancelar` | Cancelar visita |

### Torre de Control / estadísticas

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| GET | `/api/rutas/activas` | Rutas y visitas en curso para el mapa |
| GET | `/api/rutas/{id}/recorrido` | Puntos GPS del recorrido de una ruta |
| GET | `/api/rutas/estadisticas` | Estadísticas de visitas (por fecha, gestor) |
| GET | `/api/rutas/{id}/detalle` | Detalle completo de ruta con visitas |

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

| Entidad | Cambio |
|---------|--------|
| `RutaVisita` | Agregar `bool EsRutaCobroAutomatica` (default false) |
| `AgendaGestion` | Agregar `Guid? RegistroGestionId` (para vincular el registro de gestión creado al finalizar) |
| `AgendaGestion` | Agregar `Guid? PagoId` (si se registró pago en la visita) |
| `Cliente` | Agregar `int? RadioGeocercaMts` (default 100) |
| `ParametroGeneral` | Agregar `RutaCobroTiempoMinimoVisitaMinutos` y `RutaCobroRadioGeocercaMts` |
| `RegistroGestion` | Agregar `Guid? AgendaGestionId` (relación inversa) |

## 9. Servicios Nuevos / Modificados

### Nuevos

| Servicio | Responsabilidad |
|----------|-----------------|
| `GeneradorRutasCobroService` | Revisa cuotas, agrupa, optimiza orden y crea rutas/visitas |
| `GeocercaService` | Calcular distancia GPS, validar dentro/fuera de geocerca |
| `RutaCobroBackgroundService` | Ejecuta `GeneradorRutasCobroService` diariamente (ej: 22:00 para el día siguiente) |
| `VisitaEjecucionService` | Iniciar/finalizar visita, calcular duración, crear RegistroGestion |
| `VisitaPagoService` | Registrar pago asociado a una visita |
| `RutaEstadisticasService` | KPIs de rutas y visitas |

### Modificados

| Servicio | Cambio |
|----------|--------|
| `RutaVisitaService` | Delegar inicio/completado de visita a `VisitaEjecucionService`, agregar validación de geocerca |
| `PagoService` | Permitir recibir `AgendaGestionId` opcional para vincular pago con visita |
| `RegistroGestionService` | Permitir recibir `AgendaGestionId` opcional para vincular registro con visita |
| `MoraBackgroundService` | No cambia; continúa detectando mora, pero ahora las rutas automáticas también la usarán como input |

## 10. UI/UX

### Web: `/rutas`

- Tab "Rutas automáticas de cobro" separado de rutas manuales.
- Botón "Generar rutas de cobro" para mañana (solo admin/supervisor).
- Preview de rutas sugeridas antes de confirmar generación.
- Grid: fecha, gestor, cantidad de visitas, estado, acciones.

### Web: `/rutas/{id}/ejecutar`

- Vista móvil-optimizada (lista de tarjetas por visita).
- Botón "Iniciar ruta".
- Por cada visita:
  - Info del cliente, dirección, monto a cobrar, teléfono.
  - Botón "Iniciar visita" (captura GPS).
  - Botón "Registrar pago" (abre formulario simplificado de pago).
  - Botón "Finalizar visita" (resultado, firma, foto, notas).
  - Botón "Navegar" (abre Google Maps con dirección).

### Web: `/torre-control`

- Mapa con pines de rutas/visitas activas.
- Feed de actividades en tiempo real (SignalR).
- Alertas: visita fuera de geocerca, visita prolongada, ruta no iniciada.
- Panel de estadísticas: visitas efectivas, duración promedio, cobros en ruta.

### MAUI

- Pantalla "Mi ruta de hoy".
- Lista de visitas ordenadas por ruta optimizada.
- Inicio/fin de visita con GPS, firma y foto.
- Registro de pago offline con cola de sync.
- Sync automático al recuperar conexión.

## 11. Criterios de Aceptación

- [ ] Generación automática de rutas de cobro a partir de cuotas vencidas/próximas.
- [ ] Agrupación por gestor y fecha, ordenación por proximidad geográfica.
- [ ] Inicio de ruta desde web y MAUI.
- [ ] Inicio de visita capturando GPS y hora de inicio.
- [ ] Validación de geocerca del cliente.
- [ ] Finalización de visita con resultado, duración, firma, foto y notas.
- [ ] Creación automática de `RegistroGestion` vinculado a la visita.
- [ ] Registro de pago dentro de una visita de cobro.
- [ ] Torre de Control muestra rutas/visitas activas y alertas.
- [ ] Estadísticas de rutas y visitas.
- [ ] Funcionamiento offline en MAUI.

## 12. Plan de Implementación

### Fase A — Ciclo de vida de visita con geocerca (base)

1. Agregar campos a `Cliente` y `AgendaGestion`/`RegistroGestion` (migración).
2. Crear `GeocercaService` para cálculo de distancia y validación.
3. Refactorizar `RutaVisitaService.IniciarVisitaAsync` / `CompletarVisitaAsync` para:
   - Validar geocerca.
   - Calcular duración.
   - Crear `RegistroGestion` al finalizar.
4. Crear endpoints de ejecución de visita en `RutasController`.
5. Agregar UI web para ejecutar ruta (tarjetas móvil-first).
6. Ajustar catálogos: asegurar que existan `TipoGestion.Visita` y resultados de visita.

**Entregable:** visitas ejecutables desde web con GPS, duración, geocerca y RegistroGestion.

### Fase B — Generador automático de rutas de cobro

1. Crear `GeneradorRutasCobroService` con algoritmo de ordenación por proximidad.
2. Crear `RutaCobroBackgroundService` programado a una hora configurable.
3. Agregar endpoint `POST /api/rutas/generar-cobro` y preview de rutas sugeridas.
4. Agregar UI en `/rutas` para generar rutas automáticas.
5. Agregar `EsRutaCobroAutomatica` a `RutaVisita` y mostrarlo en el grid.

**Entregable:** rutas de cobro se generan automáticamente cada noche.

### Fase C — Registro de pago dentro de la visita

1. Modificar `PagoService` para aceptar `AgendaGestionId` opcional.
2. Crear `VisitaPagoService` o extender `VisitaEjecucionService`.
3. Agregar endpoint `POST /api/rutas/{rutaId}/visitas/{visitaId}/registrar-pago`.
4. Agregar UI de pago rápido dentro de la tarjeta de visita.
5. Vincular `RegistroGestion` con `PagoId` cuando corresponda.

**Entregable:** el gestor cobra y registra el pago sin salir de la visita.

### Fase D — Torre de Control en tiempo real

1. Crear SignalR hub `/hubs/visitas` con eventos: VisitaIniciada, VisitaFinalizada, AlertaGeocerca, AlertaVisitaProlongada.
2. Crear `RutaEstadisticasService` con KPIs.
3. Agregar endpoints `/api/rutas/activas`, `/api/rutas/{id}/recorrido`, `/api/rutas/estadisticas`.
4. Implementar `/torre-control` con mapa y feed de alertas.

**Entregable:** supervisor ve en vivo las rutas, alertas y estadísticas.

### Fase E — MAUI offline-first

1. Agregar entidades locales SQLite para rutas y visitas.
2. Implementar sync matutina de rutas del día.
3. Permitir inicio/fin de visita offline con GPS, firma, foto.
4. Cola de pagos offline para sync.
5. Sync al recuperar conexión.

**Entregable:** gestor de campo puede trabajar toda la jornada sin internet.

## 13. Dependencias

- ✅ Finalizar FASE 5 (gestión de cartera, refinanciación, plantillas) — completada.
- ✅ Finalizar FASE 6 (Pagos UI) — completada; el pago en visita reutilizará el flujo de `PagoService`.
- Disponer de coordenadas GPS actualizadas en `Cliente` para que la optimización funcione.
- Definir parámetros generales de geocerca y duración mínima.

## 14. Próximos Pasos

1. ✅ Roadmap operativo definido en [ROADMAP-FASE7-RUTAS-COBRO.md](./ROADMAP-FASE7-RUTAS-COBRO.md) (inventario del código, fases A–E y criterios).
2. ✅ Fase 6 (Pagos UI) cerrada; el pago dentro de la visita reutilizará `PagoService.RegistrarPagoAsync`.
3. Ajustar/alinear migraciones existentes o crear el script `docs/sql/rutas_cobro_dinamico.sql`.
4. Definir catálogo de resultados de visita (`Atendido`, `No atendido`, `Pago acordado`, `Dirección errónea`, etc.).
5. Empezar implementación de la Fase A (ciclo de vida de visita con geocerca).
