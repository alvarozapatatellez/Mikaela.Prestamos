# Caso de Uso: Cobranza (Gestión de Cartera)

| Campo | Valor |
|-------|-------|
| **Estado** | **Completado** (CRUD base ✓, desembolso con transición automática ✓, resumen visual ✓, registros de gestión con firma/evidencia/GPS ✓) |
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
3. GestionCobranza se crea con estado "PendienteDesembolso" y gestor asignado.

=== DESEMBOLSO (vía web) ===
4. En la página `/cobranza`, el gestor o supervisor ve la cuenta en estado "PendienteDesembolso".
5. Hace clic en "Nuevo Registro", selecciona tipo "Desembolso".
6. Completa el formulario: fecha, resultado, notas, persona de contacto.
7. Opcional: captura firma (SignaturePad), evidencia fotográfica (MudFileUpload) y GPS.
8. Al guardar, el sistema cambia automáticamente GestionCobranza a "AlDía".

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

> La `GestionCobranza` se crea automáticamente al aprobar una `SolicitudCredito`, con estado inicial `PendienteDesembolso`, el `GestorId` y `GestorNombre` propagados desde la solicitud.
> Al registrar un `RegistroGestion` con tipo "Desembolso", el estado transiciona automáticamente a "AlDía" en el mismo `SaveChanges`.

## 5. Estados de Gestión de Cartera

| Estado | Descripción | Transición |
|--------|-------------|------------|
| **PendienteDesembolso** | Solicitud aprobada, gestor debe entregar el desembolso | → AlDía / Cancelado |
| **AlDía** | Desembolso entregado, cliente pagando puntualmente | → EnMora (cuota vencida sin pago) |
| **EnMora** | Una o más cuotas vencidas | → AlDía (se ponen al día) / Refinanciado / Castigado |
| **Refinanciado** | Deuda trasladada a un nuevo préstamo | Estado terminal |
| **Cancelado** | Gestión cancelada antes del desembolso | Estado terminal |
| **Castigado** | Cartera incobrable | Estado terminal |

## 6. Reglas de Negocio

- Un gestor solo ve las cuentas que le están asignadas, salvo que tenga permiso `Cobranza.ReadAll`.
- Un supervisor ve las cuentas de sus subordinados.
- Cada gestión debe tener tipo, resultado y observación.
- El compromiso de pago genera una alerta si no se cumple.
- Al aprobar una solicitud se crea automáticamente:
  - `GestionCobranza` con estado "PendienteDesembolso" y gestor asignado.
- Al registrar un desembolso (tipo "Desembolso"), la gestión pasa automáticamente a "AlDía".
- El botón cancelar solo se muestra cuando el estado es "PendienteDesembolso".
- La mora se activa automáticamente cuando una cuota del plan de pagos vence sin pago registrado.

## 7. API Endpoints

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| GET | `/api/gestiones` | Listar gestiones de cobranza |
| GET | `/api/gestiones/{id}` | Obtener gestión por ID (con detalles) |
| POST | `/api/gestiones` | Crear gestión de cobranza |
| POST | `/api/gestiones/{id}/asignar-gestor` | Asignar gestor a una gestión |
| GET | `/api/gestiones/{id}/registros` | Obtener registros de una gestión |
| POST | `/api/gestiones/{id}/registros` | Crear registro de gestión |
| GET | `/api/gestiones/gestor/{gestorId}` | Listar gestiones por gestor |
| GET | `/api/gestiones/prestamo/{prestamoId}` | Listar gestiones por préstamo |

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

### Diálogo: Nueva Gestión (`GestionCobranzaFormDialog`)
- Buscador de préstamo filtrado (solo préstamos sin gestión de cobranza asociada + sin estado Cancelado/Castigado).
- Selector de gestor con búsqueda.
- Selector de estado con chips (opcional, default "PendienteDesembolso").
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

- Al crear un `RegistroGestion` con `TipoGestion.Nombre == "Desembolso"` y `GestionCobranza.Estado.Nombre == "PendienteDesembolso"`:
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
- [ ] Auto-crear RegistroGestion + AgendaGestion al aprobar solicitud.
- [x] Dashboard con métricas (cuentas por estado, gestiones del día, desembolsos pendientes).
- [x] Background service de mora automática conectado al plan de pagos.
- [ ] Refinanciación desde préstamo actual.
- [ ] Vista del gestor filtrando solo sus cuentas con prioridad por días sin gestión.

## 12. Próximos Pasos / Mejoras

### Pendiente inmediato (FASE 5)
- [✅] 5.1 Auto-crear RegistroGestion ("Desembolso pendiente") + AgendaGestion en FechaDesembolso + generar PlanPago y Contrato al aprobar solicitud.
  - PlanPago ✅ generado vía AmortizacionHelper, cuotas almacenadas en DB
  - Contrato ✅ creado con HTML generado (ContratoHtmlGenerator)
  - GestionCobranza ✅ creada con estado PendienteDesembolso
  - RegistroGestion ✅ tipo "Desembolso" con resultado "Pendiente"
  - AgendaGestion ✅ creada en FechaDesembolso para ruta del gestor
  - ContratoTemplate ✅ entidad creada para plantillas configurables por empresa en DB
  - **Pendiente**: modificar generador de contrato para usar plantilla de DB en lugar de HTML duro
  - **Pendiente**: pasar BienesGarantia reales de la solicitud al contrato
  - **Pendiente**: UI de preview/impresión del contrato
  - **Pendiente**: botón "Compartir" en PlanPago y Contrato que abra las opciones de compartir del SO (Web Share API, nativo Android/Windows)
- [✅] 5.2 Diálogo "Nuevo Registro de Gestión" con firma digital, evidencia fotográfica y GPS; transición automática PendienteDesembolso → AlDía al registrar desembolso (COMPLETADO)
- [✅] 5.3 Dashboard de Cobranza con métricas (cuentas por estado, gestiones del día, desembolsos pendientes)
- [✅] 5.4 Background service de mora automática (MoraBackgroundService cada 60min, detecta cuotas vencidas +3 días gracia, cambia Prestamo→Mora y GestionCobranza→EnMora).
- [ ] 5.5 Refinanciación desde préstamo actual.

### Futuro
- Automatizar asignación masiva por algoritmo (zona, saldo, etc.).
- Recordatorios de compromisos vencidos.
- Integración con WhatsApp/SMS para gestiones.
