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
| RF5 | Generar recibo de pago.
| RF6 | Anular pago con motivo (solo usuarios autorizados). |
| RF7 | ✅ Validar que el préstamo esté vigente; al pagar se actualiza el estado del préstamo y la gestión de cobranza (Activo/AlDía, Mora/EnMora o Pagado).

## 4. Flujo Principal

```
1. Usuario navega a /pagos.
2. Registra nuevo pago seleccionando préstamo.
3. Sistema muestra cuotas pendientes y monto sugerido.
4. Usuario ingresa monto pagado.
5. Sistema distribuye el pago y actualiza saldo del préstamo.
6. Genera recibo y actualiza estado de cuotas.
```

## 5. Reglas de Negocio

- El pago se aplica primero a mora, luego intereses, luego capital.
- Si el monto es menor a la cuota, se registra pago parcial.
- Una cuota se marca como pagada cuando el capital + intereses + mora están cubiertos.
- No se permite un monto superior al saldo pendiente total (rechazo explícito).
- Al registrar el pago se recalcula el estado del préstamo:
  - Todas las cuotas pagadas → `Pagado`.
  - Algunas cuotas vencidas → `Mora` y la gestión pasa a `EnMora`.
  - Sin cuotas vencidas y no todas pagadas → `Activo` y la gestión pasa a `AlDía` (si estaba en mora se corrige).
- La anulación revierte la distribución y recalcula saldo.

## 6. API Endpoints

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| GET | `/api/pagos` | Listar pagos |
| GET | `/api/pagos/{id}` | Detalle de pago |
| POST | `/api/pagos` | Registrar pago |
| POST | `/api/pagos/{id}/anular` | Anular pago |
| GET | `/api/pagos/{id}/recibo` | Generar recibo |

## 7. Entidades Involucradas

- `Pago`
- `Prestamo`
- `PlanPago`
- `Cliente`

## 8. UI/UX

- **Web**: grid de pagos, formulario de registro con selector de préstamo, resumen de aplicación.
- **MAUI**: formulario simplificado para registro rápido en campo.

## 9. Consideraciones MAUI

- Registro de pago offline se encola en `SyncQueue` y se envía al servidor al reconectar.
- El recibo puede generarse offline y sincronizarse.
- Debe evitar doble registro del mismo pago (idempotencia por referencia).

## 10. Criterios de Aceptación

- [x] Lista pagos con filtros.
- [x] Registra pago y distribuye correctamente.
- [x] Actualiza saldo del préstamo.
- [x] Rechaza pagos que excedan el saldo pendiente.
- [x] Actualiza estado del préstamo y la gestión de cobranza tras el pago.
- [x] Genera recibo.
- [x] Funciona en web y MAUI.

## 11. Próximos Pasos / Mejoras

- Pagos recurrentes / domiciliación.
- Múltiples métodos de pago (efectivo, transferencia, tarjeta).
- Conciliación bancaria.
