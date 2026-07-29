# Caso de Uso: Cobranza (Gestión de Cartera)

| Campo | Valor |
|-------|-------|
| **Estado** | **En progreso** (CRUD base completado; pendiente flujo de desembolso, dashboard, mora automática, refinanciación) |
| **Módulo** | Cobranza / Gestión de Cartera |
| **Página** | `/cobranza` |
| **Permisos clave** | `Cobranza.Read`, `Cobranza.Manage`, `Cobranza.AsignarGestor` |

## 1. Objetivo

Gestionar el ciclo de vida completo del préstamo después de la aprobación: desde el desembolso hasta la recuperación. Funciona como un CRM de campo para que el gestor registre todas sus actividades (entregas, llamadas, visitas, acuerdos) y el supervisor dé seguimiento a la cartera.

## 2. Alcance

- Dashboard de cobranza con métricas.
- Asignación de préstamos/cuentas a gestores.
- Registro de gestiones de cobranza.
- Vista de compromisos de pago y seguimiento.

## 3. Requisitos Funcionales

| ID | Requisito |
|----|-----------|
| RF1 | Dashboard con cartera vencida, recuperación del día, gestiones realizadas. |
| RF2 | Listar cuentas pendientes por gestor, supervisor o toda la cartera. |
| RF3 | Asignar cuentas a gestores de cobranza. |
| RF4 | Registrar gestión: tipo (llamada, visita, mensaje), resultado, observación, próximo compromiso. |
| RF5 | Registrar acuerdo de pago con fecha y monto comprometido. |
| RF6 | Alertar cuentas sin gestión en X días. |
| RF7 | Filtrar por días de atraso, monto, clasificación de cliente, zona. |

## 4. Flujo Principal

```
=== APROBACIÓN ===
1. Se aprueba SolicitudCredito.
2. Sistema crea: Cliente, Prestamo, PlanPago, Contrato, GestionCobranza.
3. Sistema auto-crea un RegistroGestion tipo "Desembolso" y una AgendaGestion
   en la FechaDesembolso. Esto aparece en la ruta del gestor.

=== DESEMBOLSO ===
4. El día de la fecha de desembolso, el gestor lo ve en su ruta (móvil).
5. Gestor entrega el dinero, marca como "Realizado", sube evidencia
   (foto, firma del cliente, GPS).
6. Préstamo pasa a estado "Activo". GestionCobranza actualizada.

=== GESTIÓN DIARIA ===
7. Gestor registra actividades: llamadas, visitas, mensajes.
8. Todo queda en el historial de RegistroGestion con fecha, resultado,
   persona de contacto, evidencia.
9. El supervisor ve lo que hace su equipo.

=== MORA ===
10. Si una cuota vence sin pago, un background service cambia
    GestionCobranza a "Mora".
11. Dashboard prioriza estas cuentas para el gestor.

=== REFINANCIACIÓN ===
12. Si el cliente no puede pagar, se crea una nueva SolicitudCredito
    vinculada al préstamo actual.
```

> La `GestionCobranza` se crea automáticamente al aprobar una `SolicitudCredito`, con estado inicial `PendienteDesembolso`, el `GestorId` y `GestorNombre` propagados desde la solicitud. Junto con ella se crea el primer `RegistroGestion` ("Desembolso pendiente") y una `AgendaGestion` en la `FechaDesembolso`.

## 5. Estados de Gestión de Cartera

| Estado | Descripción | Transición |
|--------|-------------|------------|
| **PendienteDesembolso** | Solicitud aprobada, gestor debe entregar el desembolso | → AlDía (gestor marca desembolso realizado) |
| **AlDía** | Desembolso entregado, cliente pagando puntualmente | → EnMora (cuota vencida sin pago) |
| **EnMora** | Una o más cuotas vencidas | → AlDía (se ponen al día) / Refinanciado / Castigado |
| **Refinanciado** | Deuda trasladada a un nuevo préstamo | Estado terminal |
| **Castigado** | Cartera incobrable | Estado terminal |

## 6. Reglas de Negocio

- Un gestor solo ve las cuentas que le están asignadas, salvo que tenga permiso `Cobranza.ReadAll`.
- Un supervisor ve las cuentas de sus subordinados.
- Cada gestión debe tener tipo, resultado y observación.
- El compromiso de pago genera una alerta si no se cumple.
- Al aprobar una solicitud se crea automáticamente:
  - `GestionCobranza` con estado "PendienteDesembolso" y gestor asignado.
  - `RegistroGestion` tipo "Desembolso" como primera actividad.
  - `AgendaGestion` en la `FechaDesembolso` para que aparezca en la ruta del gestor.
- El desembolso debe marcarse como "Realizado" por el gestor desde la ruta para que la gestión pase a "AlDía" y el préstamo a "Activo".
- La mora se activa automáticamente cuando una cuota del plan de pagos vence sin pago registrado.

## 7. API Endpoints

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| GET | `/api/cobranza/dashboard` | Métricas de cobranza |
| GET | `/api/cobranza/cuentas` | Cuentas pendientes |
| POST | `/api/cobranza/{id}/asignar-gestor` | Asignar gestor a préstamo |
| GET | `/api/gestiones` | Listar gestiones |
| POST | `/api/gestiones` | Registrar gestión |
| POST | `/api/gestiones/{id}/acuerdo` | Registrar acuerdo de pago |

## 8. Entidades Involucradas

- `Prestamo`
- `GestionCobranza`
- `GestorCobranza`
- `Cliente`
- `Pago`
- `RutaVisita`

## 9. UI/UX

- **Web**: dashboard con tarjetas, grid de cuentas, formulario de gestión lateral.
- **MAUI**: vista resumida por gestor, botón rápido "Registrar gestión".

## 10. Consideraciones MAUI

- Registro de gestiones offline se encola y sincroniza.
- Las cuentas asignadas deben estar en SQLite local.
- El dashboard puede calcularse localmente con datos sincronizados.

## 11. Criterios de Aceptación

- [x] CRUD base: listar, crear, asignar gestor, registrar gestiones.
- [x] Se visualizan los registros históricos de una gestión.
- [ ] Auto-crear RegistroGestion "Desembolso" + AgendaGestion al aprobar solicitud.
- [ ] Botón "Realizar Desembolso" en ruta con evidencia (foto, firma, GPS).
- [ ] Dashboard con métricas (cuentas por estado, gestiones del día, desembolsos pendientes).
- [ ] Background service de mora automática conectado al plan de pagos.
- [ ] Refinanciación desde préstamo actual.
- [ ] Vista del gestor filtrando solo sus cuentas con prioridad por días sin gestión.

## 12. Próximos Pasos / Mejoras

### Pendiente inmediato (FASE 5)
- [ ] 5.1 Auto-crear RegistroGestion + AgendaGestion al aprobar solicitud.
- [ ] 5.2 Botón "Realizar Desembolso" en ruta con evidencia.
- [ ] 5.3 Dashboard de Cobranza con métricas.
- [ ] 5.4 Background service de mora automática.
- [ ] 5.5 Refinanciación.

### Futuro
- Automatizar asignación masiva por algoritmo (zona, saldo, etc.).
- Recordatorios de compromisos vencidos.
- Integración con WhatsApp/SMS para gestiones.
