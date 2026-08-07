# Caso de Uso: Cobranza (Gestión de Cartera)

| Campo | Valor |
|-------|-------|
| **Estado** | **Completado** (CRUD base ✓, auto-creación al aprobar ✓, desembolso con transición automática ✓, resumen visual ✓, registros de gestión con firma/evidencia/GPS ✓, refinanciación desde préstamo actual ✓). Pendiente vista de gestor con prioridad por días sin gestión. |
| **Módulo** | Cobranza / Gestión de Cartera |
| **Página** | `/cobranza` |
| **Permisos clave** | `Cobranza.Read`, `Cobranza.Manage`, `Cobranza.Assign`, `Prestamos.Update` (cancelar) |

## 1. Objetivo

Gestionar el ciclo de vida completo del préstamo después de la aprobación: desde el desembolso hasta la recuperación. Funciona como un CRM de campo para que el gestor registre todas sus actividades (entregas, llamadas, visitas, acuerdos) y el supervisor dé seguimiento a la cartera.

## 2. Alcance

- Vista de resumen con tarjetas de conteo por estado.
- Asignación de préstamos/cuentas a gestores.
- Registro de gestiones de cobranza con firma digital, evidencia fotográfica y geolocalización.
- Transición automática de estado al registrar un desembolso.
- Cancelación de préstamos (solo mientras están en PendienteDesembolso).

## 3. Requisitos Funcionales

| ID | Requisito |
|----|-----------|
| RF1 | Dashboard con cartera vencida, recuperación del día, gestiones realizadas. |
| RF2 | Listar cuentas pendientes por gestor, supervisor o toda la cartera. |
| RF3 | Asignar cuentas a gestores de cobranza. |
| RF4 | Registrar gestión: tipo (llamada, visita, mensaje, desembolso), resultado, observación, próximo compromiso. |
| RF5 | Registrar acuerdo de pago con fecha y monto comprometido. |
| RF6 | Alertar cuentas sin gestión en X días. |
| RF7 | Filtrar por días de atraso, monto, clasificación de cliente, zona. |

## 4. Flujo Principal

```
=== APROBACIÓN ===
1. Se aprueba SolicitudCredito.
2. Sistema crea: Cliente, Prestamo, PlanPago, Contrato, GestionCobranza.
3. GestionCobranza se crea con estado "PendienteDesembolso".
   - Si la solicitud tiene `GestorId`, se propina el gestor y su nombre.
   - Si no tiene gestor, `GestorId` queda vacío y se muestra "Sin gestor asignado" hasta asignación manual.
4. Además se crean automáticamente:
   - Un `RegistroGestion` de tipo "Desembolso" con `Resultado = "Pendiente"` (se usa para el timeline, no para marcar el desembolso como efectuado).
   - Una `AgendaGestion` programada para la `FechaDesembolso` con tipo de visita "PrimeraVisita".

=== DESEMBOLSO (vía web) ===
5. En la página `/cobranza`, el gestor o supervisor ve la cuenta en estado "PendienteDesembolso".
6. Hace clic en "Desembolsar" (icono de banco); se abre el diálogo de registro en modo desembolso.
7. El tipo de gestión se fija automáticamente en "Desembolso" y el resultado en "Completado".
8. Completa fecha, notas, persona de contacto y opcionalmente firma, evidencia fotográfica y GPS.
9. Al guardar, el sistema cambia automáticamente GestionCobranza a "AlDía".

=== GESTIÓN DIARIA ===
9. Gestor registra actividades: llamadas, visitas, mensajes.
10. Todo queda en el historial de RegistroGestion con fecha, resultado,
    persona de contacto, evidencia.
11. El supervisor ve lo que hace su equipo.

=== MORA ===
12. Si una cuota vence sin pago, un background service cambia
    GestionCobranza a "Mora".
13. Dashboard prioriza estas cuentas para el gestor.

=== REFINANCIACIÓN ===
14. Si el cliente no puede pagar, se crea una nueva SolicitudCredito
    vinculada al préstamo actual.
```

> La `GestionCobranza` se crea automáticamente al aprobar una `SolicitudCredito`, con estado inicial `PendienteDesembolso`; el `GestorId` y `GestorNombre` se propagan desde la solicitud cuando existe, de lo contrario queda sin gestor asignado.
> Se crean automáticamente un `RegistroGestion` tipo "Desembolso" con `Resultado = "Pendiente"` y una `AgendaGestion` en `FechaDesembolso`.
> Al registrar un `RegistroGestion` con tipo "Desembolso" y resultado distinto de "Pendiente", el estado transiciona automáticamente a "AlDía" en el mismo `SaveChanges`.

## 5. Estados de Gestión de Cartera

| Estado | Descripción | Transición |
|--------|-------------|------------|
| **PendienteDesembolso** | Solicitud aprobada, gestor debe entregar el desembolso | → AlDía / Cancelado |
| **AlDía** | Desembolso entregado, cliente pagando puntualmente | → EnMora (cuota vencida sin pago) |
| **EnMora** | Una o más cuotas vencidas | → AlDía (se ponen al día) / Refinanciado / Castigado |
| **Refinanciado** | Deuda trasladada a un nuevo préstamo | Estado terminal |
| **Cancelado** | Gestión cancelada antes del desembolso | Estado terminal |
| **Castigado** | Cartera incobrable | Estado terminal |

### Relación con Rutas de Visita

- `AgendaGestion` es el punto de enlace entre `GestionCobranza` y `RutaVisita`.
- `AgendaGestion.GestionCobranzaId` vincula la visita a una gestión de cobranza (cliente/préstamo).
- `AgendaGestion.RutaVisitaId` vincula la visita a una ruta de visita específica.
- **Al aprobar una solicitud** se crea una `AgendaGestion` para la fecha de desembolso, pero **queda sin `RutaVisitaId`** (es una agenda suelta que espera ser incluida en una ruta manual o automática).
- **Al crear una ruta** (`/rutas`) el supervisor selecciona gestiones de cobranza y el sistema genera `AgendaGestion` con `RutaVisitaId` asignado.
- **Generación automática de rutas de cobro:** cuando una cuota vence o está atrasada, el `RutaCobroBackgroundService` (nocturno) y el botón "Generar Rutas de Cobro" crean/agregan visitas de cobro a las rutas del gestor. Si un préstamo con cuotas atrasadas no tiene `GestionCobranza`, el generador la crea automáticamente en estado `EnMora`.

## 6. Reglas de Negocio

- Un gestor solo ve las cuentas que le están asignadas, salvo que tenga permiso `Cobranza.ReadAll`.
- Un supervisor ve las cuentas de sus subordinados.
- Cada gestión debe tener tipo, resultado y observación.
- El compromiso de pago genera una alerta si no se cumple.
- Al aprobar una solicitud se crea automáticamente:
  - `GestionCobranza` con estado "PendienteDesembolso" (gestor asignado solo si la solicitud lo tenía).
  - `RegistroGestion` tipo "Desembolso" con resultado "Pendiente".
  - `AgendaGestion` programada para la fecha de desembolso.
- Al registrar un desembolso (tipo "Desembolso") con resultado distinto de "Pendiente", la gestión pasa automáticamente a "AlDía".
- Un gestor sin permiso `Cobranza.ReadAll` solo ve cuentas asignadas a él o a sus subordinados; las cuentas sin gestor solo son visibles para usuarios con `Cobranza.ReadAll`.
- El botón cancelar solo se muestra cuando el estado es "PendienteDesembolso".
- La mora se activa automáticamente cuando una cuota del plan de pagos vence sin pago registrado; solo se evalúan préstamos no terminales (no Pagado/Cancelado/Castigado/Refinanciado).
- Al reasignar gestor en una gestión de cobranza, el cambio se propaga al préstamo asociado. Al reasignar en un préstamo o solicitud, se propaga a la gestión de cobranza cuando existe.

### Origen de los Cobros (Plan de Pagos)

Los "cobros" no son una entidad aparte: **surgen del `PlanPago` generado al aprobar el préstamo**.

- Al aprobarse una solicitud, `AmortizacionHelper` genera las `Cuota` del préstamo con sus fechas de vencimiento y montos.
- Cada `Cuota` representa un cobro programado.
- El cliente paga a través de `PagoService` (`/api/pagos`), que distribuye el monto entre cuotas `Pendiente`, `Vencida` o `Parcial`.
- `MoraBackgroundService` revisa periódicamente las cuotas vencidas y cambia el préstamo y la gestión a `EnMora`.
- `RutaCobroBackgroundService` y el botón "Generar Rutas de Cobro" generan/agregan automáticamente visitas de cobro a partir de cuotas `Pendiente`/`Vencida` con fecha de vencimiento menor o igual a la fecha objetivo, incluyendo todo lo atrasado.

## 7. API Endpoints

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| GET | `/api/gestionescobranza` | Listar gestiones de cobranza |
| GET | `/api/gestionescobranza/{id}` | Obtener gestión por ID (con detalles) |
| POST | `/api/gestionescobranza` | Crear gestión de cobranza |
| PATCH | `/api/gestionescobranza/{id}/asignar-gestor` | Asignar gestor a una gestión |
| GET | `/api/gestionescobranza/{id}/registros` | Obtener registros de una gestión |
| POST | `/api/gestionescobranza/{id}/registros` | Crear registro de gestión |
| GET | `/api/gestionescobranza/gestor/{gestorId}` | Listar gestiones por gestor |
| GET | `/api/gestionescobranza/prestamo/{prestamoId}` | Listar gestiones por préstamo |

## 8. Entidades Involucradas

- `Prestamo`
- `GestionCobranza`
- `RegistroGestion`
- `TipoGestion` (catálogo)
- `EstadoGestionCobranza` (catálogo)
- `GestorCobranza`
- `Cliente`

## 9. UI/UX

### Página `/cobranza`
- **Tarjetas de resumen**: 5 cards mostrando el conteo de cuentas por estado (PendienteDesembolso, AlDía, EnMora, Refinanciado, Cancelado/Castigado).
- **DataGrid**: columnas Préstamo, Cliente, Monto, Gestor, Estado (chip coloreado), Fch. Desembolso, Acciones.
- **Estado como chip**: colores semánticos — Warning (Pendiente), Success (AlDía), Error (EnMora), Info (Refinanciado), Default (Cancelado/Castigado).
- **Acciones contextuales**:
  - Asignar Gestor (siempre).
  - Cancelar (solo si PendienteDesembolso).
  - Nuevo Registro (solo si no está Cancelado/Castigado).
  - Ver Gestiones (siempre).

### Diálogo: Nueva Gestión (`GestionClienteFormDialog`)
- Selector de cliente (carga sus préstamos y dirección).
- Selector de préstamo opcional (clearable).
- Selector de tipo de gestión (catálogo).
- Selector de estado con chips (opcional, default "Pendiente").
- Selector de gestor.
- Fecha programada (default hoy), prioridad numérica 1–5 (default 3).
- Notas (textarea opcional).
- Validación en `OnAfterRenderAsync`.

### Diálogo: Nuevo Registro de Gestión (`CreateRegistroGestionDialog`)
- Header con contexto: "Préstamo {codigo} — {cliente}".
- Selector de tipo de gestión (dropdown).
- Date picker.
- Resultado (textarea).
- Notas (textarea).
- Persona de contacto.
- Botón GPS para capturar ubicación.
- Firma digital (SignaturePad).
- Evidencia fotográfica (MudFileUpload con preview).
- Validación en `OnAfterRenderAsync`.

### Diálogo: Ver Gestiones (`RegistrosGestionListDialog`)
- Lista de registros históricos con tipo, fecha, resultado, notas.

## 10. Reglas de Transición Automática

- Al crear un `RegistroGestion` con `TipoGestion.Nombre == "Desembolso"`, `GestionCobranza.Estado.Nombre == "PendienteDesembolso"` y `Resultado != "Pendiente"`:
  - `GestionCobranza.EstadoId` → `EstadoGestionCobranza "AlDía"`
  - `GestionCobranza.UpdatedAt` → `DateTime.UtcNow`
  - `GestionCobranza.UpdatedBy` → `CurrentUser.UserId`

## 11. Criterios de Aceptación

- [x] CRUD base: listar, crear, asignar gestor, registrar gestiones.
- [x] Se visualizan los registros históricos de una gestión.
- [x] Tarjetas de resumen por estado.
- [x] Estado como chip coloreado en la grilla.
- [x] Botón cancelar contextual (solo PendienteDesembolso).
- [x] Diálogo de nueva gestión con buscador de préstamo y estado por defecto PendienteDesembolso.
- [x] Diálogo de registro de gestión con firma digital, evidencia fotográfica y GPS.
- [x] Transición automática PendienteDesembolso → AlDía al registrar un desembolso.
- [x] PrestamoCodigo y ClienteNombre visibles en el diálogo de registro.
- [x] Auto-crear RegistroGestion + AgendaGestion al aprobar solicitud.
- [x] Dashboard con métricas (cuentas por estado, gestiones del día, desembolsos pendientes).
- [x] Background service de mora automática conectado al plan de pagos.
- [ ] Refinanciación desde préstamo actual.
- [ ] Vista del gestor filtrando solo sus cuentas con prioridad por días sin gestión.

## 12. Próximos Pasos / Mejoras

### Pendiente inmediato (FASE 5)
- [✅] 5.1 Auto-crear RegistroGestion ("Desembolso pendiente") + AgendaGestion en FechaDesembolso + generar PlanPago y Contrato al aprobar solicitud.
  - PlanPago ✅ generado vía AmortizacionHelper, cuotas almacenadas en DB
  - Contrato ✅ creado con HTML generado (ContratoHtmlGenerator)
  - GestionCobranza ✅ creada con estado PendienteDesembolso (con o sin gestor asignado)
  - RegistroGestion ✅ tipo "Desembolso" con resultado "Pendiente"
  - AgendaGestion ✅ creada en FechaDesembolso para ruta del gestor
  - Listado `/cobranza` ✅ corregido para no ocultar gestiones PendienteDesembolso cuyo único registro de desembolso aún tenga resultado "Pendiente"
- [✅] 5.2 Diálogo "Nuevo Registro de Gestión" con firma digital, evidencia fotográfica y GPS; transición automática PendienteDesembolso → AlDía al registrar desembolso (COMPLETADO)
- [✅] 5.3 Dashboard de Cobranza con métricas (cuentas por estado, gestiones del día, desembolsos pendientes)
- [✅] 5.4 Background service de mora automática (MoraBackgroundService cada 60min, detecta cuotas vencidas +3 días gracia, cambia Prestamo→Mora y GestionCobranza→EnMora).
- [✅] 5.5 Refinanciación desde préstamo actual (backend `PrestamoService.RefinanciarAsync` + UI `RefinanciarDialog` desde `/prestamos` detalle).
- [✅] 5.6 Plantillas de documentos:
  - Entidad `ContratoTemplate` + CRUD + RichTextEditor Quill.js ✅
  - Generador de contrato lee plantilla activa de DB (`GetActivaByTipoAsync`) y fallback a HTML por defecto ✅
  - `BienesGarantia` reales pasados al contrato ✅
  - Preview/impresión/compartir de Contrato y Plan de Pagos en `PrestamoDetalleDialog` ✅

### Pendiente fuera de FASE 5 (ver PLANTILLAS-DOCUMENTOS.md)
> Postergado: generación de PDF, plantillas de Recibo/Solicitud e imágenes logo/firma se harán después de consolidar flujos operativos.

- Generación de PDF desde HTML
- Plantillas para Recibo de Desembolso y Solicitud de Crédito
- Inserción de logo de la empresa y firma como imágenes en el documento

### Futuro
- Automatizar asignación masiva por algoritmo (zona, saldo, etc.).
- Recordatorios de compromisos vencidos.
- Integración con WhatsApp/SMS para gestiones.
- Vista del gestor con prioridad por días sin gestión.
