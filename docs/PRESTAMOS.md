# Caso de Uso: Préstamos

| Campo | Valor |
|-------|-------|
| **Estado** | **Completado** |
| **Módulo** | Gestión |
| **Página** | `/prestamos` |
| **Permisos clave** | `Prestamos.Read`, `Prestamos.ReadAll`, `Prestamos.Assign`, `Prestamos.Authorize` |

## 1. Objetivo

Administrar los préstamos vigentes: consultar estado, saldo, cuotas pendientes, historial de pagos y gestionar refinanciaciones o ajustes.

## 2. Alcance

- Consulta de préstamos por cliente, estado, gestor asignado.
- Vista de detalle: cuotas, pagos, saldo, estado.
- Asignación de gestor de cobranza al préstamo.
- Cálculo de mora e intereses según reglas del tenant.

## 3. Requisitos Funcionales

| ID | Requisito |
|----|-----------|
| RF1 | Listar préstamos con saldo, cuotas pendientes y estado. |
| RF2 | Ver detalle completo de un préstamo: cliente, monto, tasa, plazo, plan de pagos. |
| RF3 | Asignar/reasignar gestor de cobranza. |
| RF4 | Calcular mora e intereses de cuotas vencidas. |
| RF5 | Mostrar historial de pagos asociados. |
| RF6 | Generar estado de cuenta. |
| RF7 | ✅ Refinanciar préstamo: crea solicitud de renovación vinculada al préstamo actual; valida que el préstamo esté Activo/Mora y copia datos del cliente.

## 4. Flujo Principal

```
1. Usuario navega a /prestamos.
2. Sistema muestra grid de préstamos del tenant.
3. Usuario filtra por cliente, estado o gestor.
4. Al abrir detalle se ve plan de pagos y pagos realizados.
5. Usuario con permiso asigna gestor.
6. Sistema actualiza asignación.
```

> El préstamo se genera automáticamente al aprobar una `SolicitudCredito`. El `GestorId` se propaga desde la solicitud al préstamo.

## 5. Reglas de Negocio

- El préstamo se genera automáticamente al aprobar una `SolicitudCredito`.
- El plan de pagos se calcula con amortización francesa según `TipoCuota`, `TasaInteres` y `PlazoMeses`.
- El saldo se calcula a partir del plan de pagos y los pagos registrados.
- Una cuota vencida genera mora según tasa configurada en `ReglaNegocioClasificacion` (Categoría `Prestamo`, Clave `TasaMoraDefault`), con fallback a `ParametroGeneral.Prestamo.TasaMoraDefault`.
- Los días de gracia antes de marcar mora se configuran en `ReglaNegocioClasificacion` (Categoría `Prestamo`, Clave `DiasGraciaMora`), con fallback a `ParametroGeneral.Prestamo.DiasGraciaMora`.
- El préstamo puede estar: `Activo`, `Mora`, `Refinanciado`, `Cancelado`, `Castigado`.
- Solo un gestor activo puede estar asignado.
- La asignación/reasignación de gestor en un préstamo se propaga a la gestión de cobranza asociada.

## 6. Amortización

La aplicación usa **amortización francesa** (cuota fija) calculada por `AmortizacionHelper.CalcularAmortizacion`.

- `tasaPeriodica = tasaInteresAnual / 100 / periodosPorAnio`
- Cuota fija = `monto * tasaPeriodica * (1 + tasaPeriodica)^n / ((1 + tasaPeriodica)^n - 1)`
- Frecuencias soportadas: diario, semanal, quincenal, mensual, mensual de 30 días y días específicos del mes.
- Redondeo a 2 decimales.
- Las fechas del plan se generan a partir de la fecha de desembolso en `AmortizacionHelper.CalcularFechas`:
  - **Diario**: suma un día por cuota y salta los días excluidos (`DiasExcluidosJson`, domingo=0) y los días específicos (`DiasEspecificosJson`).
  - **Mensual**: suma un mes por cuota (`AddMonths`).
  - **Mensual 30**: suma un día por cuota y salta los días excluidos.
  - **Semanal / Quincenal**: suma 7/15 días por cuota y salta los días excluidos.
  - **Días específicos**: para cada cuota busca el siguiente día del mes en `DiasEspecificosJson` (clamped al último día del mes); si no queda ninguno en el mes, salta al primer día específico del mes siguiente.
- `DiasExcluidosJson` y `DiasEspecificosJson` viajan como JSON string de `List<int>` y se deserializan con `AmortizacionHelper.DeserializarDias`.
- El recálculo del plan (`POST /api/prestamos/{id}/recalcular-plan`) regenera las fechas con las mismas reglas, re-vincula los pagos existentes a las nuevas cuotas y recalcula saldos y estados de cuota.

Ver detalles completos en [CONFIGURACION-PRESTAMOS.md](./CONFIGURACION-PRESTAMOS.md).

## 7. API Endpoints

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| GET | `/api/prestamos` | Listar préstamos |
| GET | `/api/prestamos/{id}` | Detalle de préstamo |
| GET | `/api/prestamos/cliente/{clienteId}` | Préstamos por cliente |
| GET | `/api/prestamos/{id}/plan-pagos` | Plan de pagos |
| GET | `/api/prestamos/{id}/pagos` | Pagos del préstamo |
| POST | `/api/prestamos/{id}/asignar-gestor` | Asignar gestor |
| POST | `/api/prestamos/{id}/estado-cuenta` | Generar estado de cuenta |

## 8. Entidades Involucradas

- `Prestamo`
- `PlanPago`
- `Pago`
- `Contrato`
- `Cliente`
- `TipoPrestamo`
- `TipoCuota`
- `GestorCobranza`
- `ReglaNegocioClasificacion`
- `ParametroGeneral`

## 9. UI/UX

- **Web**: grid principal, detalle en drawer o página separada, tabla de cuotas.
- **MAUI**: optimizar el detalle para scroll vertical; evitar tablas anchas.

## 10. Consideraciones MAUI

- Plan de pagos y pagos deben sincronizarse para consulta offline.
- Asignación de gestor requiere conexión.
- El cálculo de mora puede hacerse local con los parámetros cacheados.

## 11. Criterios de Aceptación

- [x] Lista préstamos con saldo y estado.
- [x] Muestra detalle con plan de pagos.
- [x] Permite asignar gestor.
- [x] Calcula mora correctamente.
- [x] Genera contrato al aprobar solicitud.
- [x] Funciona en web y MAUI.

## 12. Problemas Conocidos

### 12.1 EF Core concurrency dentro de transacciones explícitas

Ver [CONFIGURACION-PRESTAMOS.md §7.1](./CONFIGURACION-PRESTAMOS.md#71-ef-core-concurrency-dentro-de-transacciones-expl%C3%ADcitas).

## 13. Próximos Pasos / Mejoras

- [x] Refinanciación (validación de préstamo Activo/Mora y copia de datos del cliente).
- Castigo de cartera.
- Reporte de cartera vencida.
