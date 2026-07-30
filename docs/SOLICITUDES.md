# Caso de Uso: Solicitudes de Crédito

| Campo | Valor |
|-------|-------|
| **Estado** | **Completado** (flujo base validado; refinanciación desde préstamo actual ✅; RF15 fotos de documentos ✅) |
| **Módulo** | Gestión |
| **Página** | `/solicitudes` |
| **Permisos clave** | `Solicitudes.Read`, `Solicitudes.Create`, `Solicitudes.Update`, `Solicitudes.Submit`, `Solicitudes.Approve`, `Solicitudes.Reject`, `Solicitudes.Assign` |

## 1. Objetivo

Registrar solicitudes de crédito desde campo o backoffice, enviarlas a revisión y aprobarlas para convertirlas en préstamos vigentes con plan de pagos y contrato.

## 2. Alcance

- Solicitudes para clientes nuevos o existentes.
- Renovaciones de préstamos activos/en mora.
- Flujo de estados: `Borrador` → `EnRevisión` → `Aprobado`/`Rechazado`/`Cancelado`.
- Asignación de gestor responsable.
- Generación de cliente y préstamo al aprobar.

## 3. Requisitos Funcionales

| ID | Requisito |
|----|-----------|
| RF1 | Listar solicitudes con estado, cliente, monto, plazo, tasa, fecha. |
| RF2 | Crear solicitud para cliente nuevo o existente, capturando datos personales, negocio y condiciones del crédito. |
| RF3 | Crear solicitud de renovación seleccionando préstamo anterior. |
| RF4 | Editar solicitud solo en estado `Borrador`. |
| RF5 | Enviar solicitud a revisión (`Submit`). |
| RF6 | Aprobar solicitud: genera cliente (si aplica), préstamo, plan de pagos y contrato. |
| RF7 | Rechazar solicitud con motivo. |
| RF8 | Cancelar solicitud antes de aprobación. |
| RF9 | Asignar/reasignar gestor responsable. |
| RF10 | Validar montos, tasas y plazos contra configuración del producto (ver [CONFIGURACION-PRESTAMOS.md](./CONFIGURACION-PRESTAMOS.md)). |
| RF11 | Simulador avanzado de crédito: calcular cuota/plazo, elegir método de interés (5 opciones), frecuencia de pago (6 opciones), cuota deseada y generar reporte completo con encabezado y tabla de amortización. |
| RF12 | Vencimiento automático de solicitudes: cada solicitud tiene un plazo configurable de días para ser revisada; al vencerse cambia estado a `Vencida` y queda fuera del flujo activo. |
| RF13 | Notificación de solicitud pendiente al crear: si un cliente ya tiene una solicitud en estado `Borrador` o `EnRevisión`, el sistema muestra un aviso antes de permitir crear otra. |
| RF14 | Notificación de solicitud pendiente en listado: el listado de solicitudes resalta/etiqueta las solicitudes próximas a vencer o ya vencidas para priorizar su revisión. |
| RF15 | ✅ Almacenamiento de fotos de documentos de identidad (cédulas): la solicitud permite adjuntar imágenes del documento del solicitante en la pestaña **Documentos** y se guardan como `base64` en la entidad `SolicitudDocumento` para sincronización offline. |
| RF16 | Tasas de interés por clasificación: el gestor selecciona la tasa de una lista predefinida (configurable por clasificación via ReglaNegocio `TasasDisponibles`). Si el cliente no tiene clasificación, se usa la clasificación `Estándar` como fallback. El campo es `MudSelect` no editable manualmente. |

## 4. Flujo Principal

```
1. Gestor inicia sesión y navega a /solicitudes.
2. Crea nueva solicitud: elige cliente (nuevo/existente) o renovación.
3. Captura monto, tipo de préstamo, tipo de cuota, tasa y moneda.
4. Abre el **Simulador Avanzado de Crédito** desde la pestaña Crédito.
5. En el simulador configura:
   - Método de interés (Francés / Alemán / Americano / Flat Fijo / Solo Interés)
   - Frecuencia de pago (Diario / Semanal / Quincenal / Mensual / Manual / Días Específicos)
   - Cuota deseada o plazo
   - Fecha del crédito
   - Días excluidos (Diario) o Días específicos (DíasEspecíficos)
6. El simulador muestra en vivo el reporte completo: encabezado con totales y tabla de amortización.
7. Presiona **"Aplicar a la solicitud"** para llevar plazo, tasa y tipo de cuota al formulario.
8. Guarda la solicitud en estado Borrador.
9. Gestor o supervisor envía la solicitud a EnRevisión.
10. Usuario con permiso Solicitudes.Approve revisa y aprueba/rechaza.
11. Al aprobar, el sistema:
    - Crea/actualiza el cliente (con GestorId propagado desde la solicitud)
    - Genera el préstamo (con GestorId propagado)
    - Genera el plan de pagos
    - Genera el contrato
    - Crea automáticamente una GestionCobranza (con GestorId y GestorNombre del gestor)
12. El préstamo queda disponible en /prestamos y la gestión en /cobranza.
```

## 5. Reglas de Negocio

- Solo solicitudes en estado `EnRevisión` pueden aprobarse/rechazarse.
- Solo solicitudes en estado `Borrador` pueden editarse o enviarse a revisión.
- El gestor que crea la solicitud queda registrado como `GestorId` y se propaga a `Cliente`, `Prestamo` y `GestionCobranza` al aprobar.
- Las renovaciones requieren un préstamo anterior activo o en mora.
- Renovaciones validan: % pagado mínimo, días de mora, monto cubra saldo, factor máximo de incremento.
- Al aprobarse se genera: `Cliente` (si nuevo), `Prestamo`, `PlanPago`, `Contrato` y `GestionCobranza`.
- El número de solicitud y préstamo provienen de consecutivos parametrizables.
- **Vencimiento de solicitud**: cada solicitud tiene una fecha límite calculada como `CreatedAt + Solicitud.DiasVencimiento` (configurable en `ParametroGeneral`, default 7 días). Al vencerse, el estado cambia automáticamente a `Vencida`. Un `BackgroundService` ejecuta la verificación cada 10 minutos (configurable con `VENCIMIENTO_INTERVALO_MINUTOS`). También hay endpoint manual `POST /api/solicitudes-credito/vencer`.
- **Notificación de solicitud pendiente**: al intentar crear una solicitud para un cliente que ya tiene una solicitud en `Borrador` o `EnRevisión`, el sistema retorna un aviso. El gestor puede decidir crear la nueva solicitud de todas formas (por ejemplo, si la anterior fue rechazada/cancelada y el cliente tiene nueva documentación).
- **Fotos de documentos**: las imágenes de cédula frontal, posterior y selfie se almacenan como `base64` en la entidad `SolicitudDocumento` vinculada a la solicitud. Se validan tipo MIME `image/*`, tamaño máximo 2 MB y se persisten atómicamente con la solicitud. En MAUI se capturan con la cámara; en web se cargan desde archivo.

## 6. Controles para evitar abuso

Los siguientes controles deben configurarse en [CONFIGURACION-PRESTAMOS.md](./CONFIGURACION-PRESTAMOS.md):

| Control | Descripción |
|---------|-------------|
| Tasa | Las tasas disponibles se definen por clasificación vía `ReglaNegocioClasificacion` con clave `TasasDisponibles`; fallback a `ParametroGeneral Solicitud.TasasDisponibles`. El gestor selecciona de un `MudSelect`, sin edición manual. |
| Plazo máximo | `TipoPrestamo.PlazoMaximoMeses` limita el plazo. |
| Monto máximo | `ParametroGeneral` `Solicitud.MontoMaximo` o reglas por clasificación. |
| Aprobador obligatorio | Solo usuarios con `Solicitudes.Approve` pueden convertir solicitud en préstamo. |
| Monto aprobado <= solicitado | El aprobador no puede aprobar más del monto solicitado (a menos que se agregue permiso de override). |
| Vencimiento automático | `Solicitud.DiasVencimiento` (días) controla cuánto tiempo tiene una solicitud para ser procesada. |
| Una solicitud pendiente por cliente | Alerta al crear si el cliente ya tiene solicitud activa (configurable: bloquear o solo advertir). |

## 7. API Endpoints

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| GET | `/api/solicitudes-credito` | Listar solicitudes |
| GET | `/api/solicitudes-credito/{id}` | Detalle |
| POST | `/api/solicitudes-credito` | Crear solicitud |
| PUT | `/api/solicitudes-credito/{id}` | Editar solicitud borrador |
| POST | `/api/solicitudes-credito/{id}/submit` | Enviar a revisión |
| POST | `/api/solicitudes-credito/{id}/aprobar` | Aprobar y generar préstamo |
| POST | `/api/solicitudes-credito/{id}/rechazar` | Rechazar solicitud |
| POST | `/api/solicitudes-credito/{id}/cancelar` | Cancelar solicitud |
| POST | `/api/solicitudes-credito/{id}/asignar-gestor` | Asignar gestor |
| POST | `/api/solicitudes-credito/vencer` | Ejecutar vencimiento de solicitudes manualmente |
| POST | `/api/simulador/calcular` | Simular cuota/plazo |

## 8. Entidades Involucradas

- `SolicitudCredito` (campos: `FechaVencimiento`, `BienesGarantia`, `Documentos`)
- `SolicitudDocumento` (fotos de documentos de identidad en base64)
- `BienGarantia` (bienes en garantía asociados a la solicitud)
- `Prestamo`
- `PlanPago`
- `Contrato`
- `Cliente`
- `GestionCobranza` (auto-creada al aprobar)
- `GestorCobranza`
- `TipoPrestamo`
- `TipoCuota`
- `Moneda`
- `ReglaNegocioClasificacion`
- `ParametroGeneral`

## 9. UI/UX

- **Web**: tabla de solicitudes, formulario con tabs (Persona/Cónyuge/Negocio/Crédito/Firma/Garantía/Documentos), diálogo de aprobación.
  - El mismo diálogo `SolicitudCreditoFormDialog` se reutiliza para **crear**, **editar** y **revisar** (multi-modo controlado por `SoloLectura` booleano; sin enum `ModoSolicitud`).
  - En la pestaña **Crédito** hay un botón **"Simular crédito"** que abre el `SimuladorCreditoDialog`.
  - El simulador contiene:
    - **Inputs**: monto, tasa interés, método de interés (5 opciones), frecuencia (6 opciones), intervalo manual o días específicos, cuota deseada o plazo, fecha del crédito, días excluidos (Diario), selector de 31 días (DíasEspecíficos).
    - **Reporte en vivo**: encabezado con totales (préstamo+interés, total intereses, cuotas 0/N, próx fecha, etc.) y tabla de amortización completa (#, capital, interés, total, fecha, saldo).
    - Todo se recalcula automáticamente al cambiar cualquier campo (sin botón "calcular").
  - Botón **"Aplicar a la solicitud"**: cierra el simulador y transfiere los valores seleccionados al formulario.
  - Captura de firma con `SignaturePad`; se persiste como `Base64` y se restaura al cambiar entre pestañas.
  - Pestaña **Garantía**: tabla de bienes con Ubicación, Descripción, Marca/Modelo, Valor Estimado, Condición (Nuevo/Usado), total al pie. Se permite agregar/eliminar filas. En solo lectura se muestra sin botones.
  - Pestaña **Documentos**: permite subir/visualizar/quitar fotos de cédula frontal, cédula posterior y selfie con la cámara o archivo (imágenes hasta 2 MB). En solo lectura se muestra la vista previa sin botones.
- **MAUI**: formulario simplificado para captura en campo; firma táctil; simulador offline con la misma lógica de cálculo local.

## 10. Consideraciones MAUI

- Registro de solicitudes requiere conexión (operación transaccional).
- Lectura de historial puede funcionar offline si se sincroniza.
- El cálculo de cuotas debe poder hacerse localmente para vista previa offline.
- Las validaciones de tasa/plazo/monto deben aplicarse también en el cliente antes de enviar.

## 11. Criterios de Aceptación

- [x] Se lista solicitudes con filtros por estado.
- [x] Se crea solicitud para cliente nuevo/existente y renovación.
- [x] Se edita/envía/aprueba/rechaza/cancela correctamente.
- [x] Al aprobarse se genera préstamo, plan de pagos y contrato.
- [x] Se asigna gestor a la solicitud.
- [x] Validar tasa/plazo/monto contra configuración en backend.
- [x] Mostrar simulador de cuota en el formulario.
- [x] Simulador avanzado con 5 métodos de interés y 6 frecuencias de pago.
- [x] Reutilizar el formulario de solicitud para crear, editar y revisar según permisos.
- [x] Reporte con encabezado de totales y tabla de amortización en vivo.
- [x] Botón "Aplicar a la solicitud" transfiere valores al formulario.
- [x] Vencimiento automático de solicitudes según `Solicitud.DiasVencimiento`.
- [x] Notificación al crear solicitud si el cliente ya tiene una pendiente.
- [x] Listado resalta solicitudes próximas a vencer o vencidas.
- [x] Tasas de interés por clasificación (`TasasDisponibles` — MudSelect).
- [x] Captura y persistencia de firma del solicitante en `SolicitudCredito.FirmaBase64`.
- [x] Firma se restaura al cambiar entre pestañas (persistencia en `SignaturePad`).
- [x] Bienes en garantía se capturan en pestaña Garantía y se persisten.
- [x] GestorId se propaga a Cliente, Préstamo y GestionCobranza al aprobar.
- [x] GestionCobranza se crea automáticamente al aprobar con estado "AlDía".
- [x] `DiasExcluidos` (Diario) y `DiasEspecificos` se serializan como JSON y se persisten en la solicitud y resultado de simulación.
- [x] Captura y almacenamiento de fotos de cédula y selfie en `SolicitudDocumento` (base64, validadas en API).
- [x] Flujo funciona en web y MAUI.

## 12. Problemas Conocidos

### 12.1 EF Core concurrency dentro de transacciones explícitas

Ver [CONFIGURACION-PRESTAMOS.md §7.1](./CONFIGURACION-PRESTAMOS.md#71-ef-core-concurrency-dentro-de-transacciones-expl%C3%ADcitas).

## 13. Próximos Pasos / Mejoras

- [x] Simulador avanzado con 5 métodos de interés, 6 frecuencias y reporte completo.
- [x] Vencimiento automático de solicitudes (ver §5).
- [x] Notificación de solicitud pendiente al crear y en listado (ver §5).
- [x] Propagación de GestorId a Cliente/Prestamo/GestionCobranza.
- [x] Auto-creación de GestionCobranza al aprobar.
- [x] Bienes en garantía (tabla dinámica en pestaña Garantía).
- [x] Fotos de documentos de identidad en solicitud (ver §5).
- [x] Tasas de interés por clasificación (`TasasDisponibles` — select por clasificación, fallback a global).
- [x] Reutilizar formulario de solicitud para revisión/edición según permisos.
- [ ] Adjuntar documentos adicionales a la solicitud.
- [ ] Flujo de aprobación por múltiples niveles según monto.
- [ ] Score crediticio interno.
- [ ] Refinanciación: crear solicitud vinculada a préstamo activo/en mora.
