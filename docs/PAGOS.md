# Caso de Uso: Pagos

| Campo | Valor |
|-------|-------|
| **Estado** | **Completado** |
| **Módulo** | Gestión |
| **Página** | `/pagos` |
| **Permisos clave** | `Pagos.Read`, `Pagos.Manage` |

## 1. Objetivo

Registrar y consultar los pagos realizados por los clientes a sus préstamos, distribuyendo el monto entre capital, intereses y mora según el plan de pagos.

## 2. Alcance

- Registro de pagos individuales.
- Distribución automática del pago en cuotas vencidas/pendientes.
- Consulta de historial de pagos por préstamo y cliente.
- Anulación de pagos (con permiso y control).

## 3. Requisitos Funcionales

| ID | Requisito |
|----|-----------|
| RF1 | Listar pagos del tenant con filtros por fecha, cliente, préstamo. |
| RF2 | Registrar pago seleccionando préstamo, fecha, monto y moneda. |
| RF3 | Aplicar pago automáticamente a cuotas vencidas primero (capital + intereses + mora). |
| RF4 | ✅ Permitir pago parcial o total; rechaza pagos que excedan el saldo pendiente.
| RF5 | ✅ Generar recibo de pago (plantilla HTML con preview y compartir; PDF/impresión pendiente en Fase 10).
| RF6 | ✅ Anular pago con motivo (solo usuarios autorizados `Pagos.Manage`).
| RF7 | ✅ Validar que el préstamo esté vigente; al pagar se actualiza el estado del préstamo y la gestión de cobranza (Activo/AlDía, Mora/EnMora o Pagado).

## 4. Flujo Principal

```
1. Usuario navega a /pagos (grid de préstamos vigentes con buscador por cliente/cédula/No.).
2. Selecciona "Registrar Pago" sobre un préstamo.
3. El diálogo muestra 3 pestañas: Cuotas, Pagar e Historial.
4. En "Cuotas" solo la cuota vigente (vencida o la primera pendiente) muestra el botón "Pagar".
5. "Pagar" precarga el monto de la cuota y cambia a la pestaña Pagar (si la cuota es parcial, precarga el saldo restante).
6. Usuario confirma método, fecha y monto; el sistema distribuye el pago y actualiza saldo/estado.
7. Snackbar de éxito informa monto, nuevo saldo pendiente y cuotas impactadas, y se abre automáticamente el preview del recibo del pago registrado.
```

## 5. Reglas de Negocio

- El pago se aplica a las cuotas vencidas/pendientes en orden de número, completando cada una antes de pasar a la siguiente.
- Si el monto cubre la cuota completa → se marca `Pagada`; si no, la cuota queda `Parcial` con su saldo restante.
- El botón "Pagar" aparece únicamente en la cuota vigente a pagar (vencida o primera pendiente), nunca en cuotas ya pagadas ni en las pendientes posteriores.
- No se permite un monto superior al saldo pendiente total (rechazo explícito).
- Al registrar el pago se recalcula el estado del préstamo:
  - Todas las cuotas pagadas → `Pagado`.
  - Algunas cuotas vencidas → `Mora` y la gestión pasa a `EnMora`.
  - Sin cuotas vencidas y no todas pagadas → `Activo` y la gestión pasa a `AlDía` (si estaba en mora se corrige).
- `SaldoPendiente` = suma de lo que resta de cada cuota no pagada (cuota completa si está Pendiente/Vencida, saldo restante si está Parcial).
- `SaldoRestante` de cada cuota mantiene el saldo corrido de capital para la tabla de amortización.
- Las fechas de pago se persisten en UTC (el cliente envía offset local).
- Al registrar el pago se captura la distribución por cuota en `PagoCuota` (monto aplicado, estado anterior/nuevo y `SaldoRestanteAnterior`), necesaria para anular correctamente.
- El número de recibo se genera con el **consecutivo general** `RECIBO` (configurable en Administración > Consecutivos, por defecto `R` + 6 dígitos → `R000001`, `R000002`...). Es una serie única por tenant, no se reinicia por préstamo (los recibos son documentos financieros de la empresa).
- Anulación de pagos:
  - Requiere permiso `Pagos.Manage` y un motivo obligatorio.
  - Restaura cada cuota a su estado y saldo restante anteriores, y recalcula saldo/estado del préstamo y gestión de cobranza.
  - Un pago anulado queda marcado (`Anulado`, fecha, usuario y motivo) y se distingue en el historial; no se permite anular dos veces.
  - El recibo de un pago anulado muestra el sello "ANULADO".
- Al inicializar un tenant se seedea automáticamente la plantilla "Recibo de Pago" (`TipoContrato = "Recibo"`), editable desde el módulo Plantillas; mientras no exista, el generador usa la plantilla por defecto.

## 6. API Endpoints

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| GET | `/api/pagos/prestamo/{prestamoId}` | Listar pagos de un préstamo |
| GET | `/api/pagos/{id}` | Detalle de pago |
| POST | `/api/pagos/registrar` | Registrar pago |
| GET | `/api/pagos/{id}/recibo` | Generar HTML del recibo de pago (`Pagos.Read`) |
| POST | `/api/pagos/{id}/anular` | Anular pago con motivo (`Pagos.Manage`) |

> En la web, todas las llamadas pasan por el proxy `/api/proxy/*` de la UI. El proxy reenvía el status code real de la API y el `ApiService` muestra el mensaje de error en la UI.

## 7. Entidades Involucradas

- `Pago` (ahora con `NumeroRecibo` y datos de anulación)
- `PagoCuota` (distribución por cuota del pago)
- `Prestamo`
- `PlanPago`
- `Cliente`

## 8. UI/UX

- **Web** (`/pagos`): grid de préstamos con buscador, diálogo de registro con 3 pestañas (Cuotas / Pagar / Historial), botón "Pagar" solo en la cuota vigente, validación del formulario en vivo y errores de la API mostrados en Snackbar. Las pestañas del diálogo se mantienen vivas (`KeepPanelsAlive="true"`) para que la validación del formulario "Pagar" corra al abrir el diálogo y el botón "Registrar Pago" se habilite correctamente.
- La lista de préstamos (`/prestamos`) muestra **Saldo Capital** y **Saldo a Pagar** como columnas separadas (transparencia de saldos).
- **Historial**: muestra número de recibo y estado (Vigente/Anulado); botones "Recibo" (vista previa en iframe + Compartir) y "Anular" (visible solo con `Pagos.Manage` y para pagos vigentes). La impresión/PDF del recibo queda pendiente (Fase 10).
- **MAUI**: formulario simplificado para registro rápido en campo (pendiente).

## 9. Consideraciones MAUI

- Registro de pago offline se encola en `SyncQueue` y se envía al servidor al reconectar.
- Debe evitar doble registro del mismo pago (idempotencia por referencia).

## 10. Criterios de Aceptación

- [x] Lista préstamos con buscador por cliente/cédula/No.
- [x] Registra pago y distribuye correctamente entre cuotas.
- [x] Botón "Pagar" solo en la cuota vigente (vencida o primera pendiente).
- [x] Pago parcial deja la cuota en `Parcial` con su saldo restante.
- [x] Actualiza saldo del préstamo correctamente (suma de lo que resta de cada cuota).
- [x] Rechaza pagos que excedan el saldo pendiente (con mensaje visible).
- [x] Actualiza estado del préstamo y la gestión de cobranza tras el pago.
- [x] Historial de pagos por préstamo ordenado del más reciente al más antiguo.
- [x] Los errores de la API se muestran en la UI (Snackbar).
- [x] Genera recibo con plantilla HTML, número de recibo, distribución del pago y saldo pendiente; preview y compartir desde la UI.
- [x] Al registrar el pago se abre automáticamente el preview del recibo.
- [x] El saldo se recalcula correctamente al registrar (se fuerza `DetectChanges` antes del recálculo para evitar que EF devuelva el estado de cuota sin refrescar).
- [x] Anula pagos con motivo, revierte cuotas y recalcula saldo/estado; el pago anulado queda marcado y no puede anularse de nuevo.
- [x] El recibo de un pago anulado muestra el sello ANULADO.

## 11. Próximos Pasos / Mejoras

- Impresión/exportación PDF del recibo (**pendiente transversal** para todas las fases; se hará en Fase 10 Plantillas).
- Pagos recurrentes / domiciliación.
- Conciliación bancaria.

## 12. Pagos Realizados (vista del gestor)

Página dedicada para que el gestor consulte **solo sus** pagos, sin pasar por el módulo Administración.

| Campo | Valor |
|-------|-------|
| **Ruta** | `/gestor/pagos-realizados` (`GestorLayout`) |
| **Endpoint** | `GET /api/rutasvisita/pagos-realizados` (`Permissions.Rutas_Read`) |
| **Alcance** | `Pago.Prestamo.GestorId == usuario actual` |

- **Solo online**: es una consulta de historial; no se encola en `SyncQueue` ni se cachea offline.
- **Una card por pago**: cliente, préstamo, fecha/hora, método, monto aplicado y número de recibo.
- **Filtro por cliente**: selector acotado a los clientes con pagos del gestor.
- **Una sola fecha de corte** (no rango): los pagos posteriores a la fecha se ocultan; los mostrados conservan su saldo real.
- **Saldo reconstruido hacia atrás**: no existe snapshot histórico, así que la corrida se calcula desde el `Prestamo.SaldoPendiente` actual más el total aplicado de los pagos posteriores. La fecha de corte solo filtra la lista, nunca altera el saldo de las cards visibles.
- **Pagos anulados**: se muestran marcados y no mueven el saldo.
- **Card compacta**: la ayuda de pantalla vive detrás del icono `Info` (toggle), igual que en `EjecutarRuta`; no ocupa espacio permanente.
- El nombre del gestor no se muestra porque vive en Auth y no se resuelve desde la BD de préstamos (`UsuarioRegistra` se retiró del DTO).

## 13. Migración de BD

El app usa `EnsureCreated()` (crea el esquema en BD nuevas desde el modelo). Para bases existentes, aplicar `docs/sql/pago_recibo_anulacion.sql` (nuevas columnas en `pagos` y tabla `pagos_cuotas`). Alternativa en desarrollo: recrear la BD con `DB_RECREATION=true`.
