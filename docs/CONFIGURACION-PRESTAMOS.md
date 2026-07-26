# Configuración de Préstamos

| Campo | Valor |
|-------|-------|
| **Estado** | **Completado** |
| **Módulo** | Configuración / Gestión |

## 1. Objetivo

Centralizar la configuración que controla cómo se originan, aprueban y cobran los préstamos. Esta configuración evita que usuarios con permisos de creación (ej. gestores en campo) puedan capturar solicitudes con condiciones arbitrarias fuera de la política de la empresa.

## 2. Entidades de Configuración

### 2.1 Tipo de Préstamo (`TipoPrestamo`)

Catálogo que define cada producto de crédito.

| Campo | Descripción |
|-------|-------------|
| `Codigo` | Código corto único por tenant |
| `Nombre` | Nombre descriptivo |
| `Descripcion` | Detalle del producto |
| `Activo` | ¿Está disponible para nuevas solicitudes? |
| `TasaDefecto` | Tasa máxima/de defecto permitida para este producto (%) |
| `PlazoMaximoMeses` | Plazo máximo en meses (o número máximo de cuotas según frecuencia) |

> **Nota:** `TasaDefecto` se usa como tasa máxima que un gestor puede capturar en el formulario de solicitud. El formulario precarga este valor al seleccionar el tipo de préstamo.

### 2.2 Tipo de Cuota (`TipoCuota`)

Catálogo que define la frecuencia de pago. Los campos `DiasPeriodo` y `PeriodosPorAnio` reemplazan cualquier lógica quemada en el cálculo de amortización.

| Campo | Descripción | Ejemplo semanal |
|-------|-------------|-----------------|
| `Nombre` | Nombre descriptivo | `Semanal` |
| `DiasPeriodo` | Días entre cada cuota | `7` |
| `PeriodosPorAnio` | Períodos de pago en un año | `52` |
| `Activo` | ¿Está disponible? | `true` |

Valores por defecto del seed:

| Nombre | `DiasPeriodo` | `PeriodosPorAnio` |
|--------|---------------|-------------------|
| Diario | 1 | 365 |
| Semanal | 7 | 52 |
| Quincenal | 15 | 26 |
| Mensual | 30 | 12 |

**Frecuencias adicionales soportadas en el Simulador Avanzado** (no stored en `TipoCuota`, configuradas en el frontend):

| Frecuencia | Descripción |
|------------|-------------|
| Manual | Intervalo personalizado en días (ej: cada 20 días) |
| Días Específicos | Selección de días del mes (ej: 5, 15, 25) — pago recurrente en esos días cada mes |

> Las frecuencias Diario, Semanal, Quincenal y Mensual se definen en el catálogo `TipoCuota` de la BD y aplican tanto al simulador como al plan de pagos real. Las frecuencias Manual y Días Específicos son solo para el simulador; al aplicar a la solicitud se convierten a la frecuencia `TipoCuota` más cercana.

### 2.3 Parámetros Generales (`ParametroGeneral`)

Tabla clave-valor por tenant para configuraciones misceláneas.

| Clave | Ejemplo | Descripción |
|-------|---------|-------------|
| `Solicitud.MontoMaximo` | `50000` | Monto máximo de solicitud para nuevos clientes |
| `Solicitud.MontoMaximoClienteExistente` | `100000` | Monto máximo para clientes con historial |
| `Solicitud.DiasVencimiento` | `7` | Días que tiene una solicitud para ser revisada antes de vencerse automáticamente |
| `Solicitud.BloquearSolicitudPendiente` | `false` | Si `true`, impide crear solicitud cuando el cliente ya tiene una pendiente; si `false`, solo advierte |
| `Solicitud.FotoCedulaRequerida` | `true` | Si `true`, la solicitud exige foto frontal y posterior de la cédula antes de enviarse a revisión |

Los siguientes parámetros actúan como **fallback global**. Pueden sobrescribirse por clasificación de cliente (ver [2.4 Reglas de Negocio por Clasificación](#24-reglas-de-negocio-por-clasificación)):

| Clave | Ejemplo | Descripción |
|-------|---------|-------------|
| `Prestamo.TasaMoraDefault` | `2.0` | Tasa moratoria mensual por defecto (%) |
| `Prestamo.DiasGraciaMora` | `3` | Días de gracia antes de marcar cuota vencida como mora |
| `Renovacion.PorcentajeMinimoPagado` | `0.50` | % mínimo pagado del préstamo anterior para renovar |
| `Renovacion.PermitirEnMora` | `false` | ¿Permitir renovar préstamos en mora? |
| `Renovacion.DiasMoraMaximo` | `0` | Días máximos de mora permitidos para renovar |
| `Renovacion.MontoDebeCubrirSaldo` | `true` | ¿El monto de renovación debe cubrir el saldo anterior? |
| `Renovacion.FactorMaximoMonto` | `1.5` | Factor máximo de incremento sobre saldo anterior |

#### Campo `EsSistema`

Los parámetros de sistema tienen `EsSistema = true`. Esto significa:
- **No se pueden editar ni eliminar** desde la UI de `/parametros` (el botón de editar muestra un badge "Sistema" y todos los campos quedan deshabilitados).
- **No se pueden modificar vía API** (`PUT /api/parametros/{clave}` retorna 403 Forbidden).
- Los parámetros de sistema se seedean automáticamente y se protegen con `MarkSystemParameters()` en cada ejecución del seed.
- Prefijos protegidos: `Consecutivo.*`, `ReglaNegocio.*`.
- Los parámetros sin `EsSistema` (valores de negocio como `Solicitud.MontoMaximo`, `Renovacion.PorcentajeMinimoPagado`, `Prestamo.TasaMoraDefault`, etc.) son **editables libremente** desde la UI y la API.
- Al crear un parámetro desde la UI, se puede marcar como "Sistema" con un switch. Solo se permite marcar como sistema si la clave empieza con `Consecutivo.*` o `ReglaNegocio.*`.

El intervalo del job de vencimiento se configura por variable de entorno `VENCIMIENTO_INTERVALO_MINUTOS` (default: 10, rango: 5–1440).

### 2.4 Reglas de Negocio por Clasificación (`ReglaNegocioClasificacion`)

Permite ajustar límites según la clasificación de riesgo del cliente.

| Campo | Descripción |
|-------|-------------|
| `ClasificacionId` | Clasificación de cliente a la que aplica |
| `Categoria` | Grupo de regla (ej. `Renovacion`, `Solicitud`, `Prestamo`) |
| `Clave` | Nombre específico (ej. `MontoMaximo`, `TasaMaxima`, `TasaMoraDefault`) |
| `Valor` | Valor de la regla |

Las reglas por clasificación **tienen prioridad** sobre los `ParametrosGenerales`. Si una clasificación no tiene una regla configurada, se aplica el parámetro global.

**Validación de integridad**: al crear o actualizar una `ReglaNegocioClasificacion`, el service valida que:
1. La `Categoria` exista en `ReglaNegocio.Categorias` (parámetro de sistema con JSON array).
2. La `Clave` exista en `ReglaNegocio.Claves.{Categoria}` (parámetro de sistema con JSON array).
3. Si no existe, retorna error: _"La categoría 'X' no está configurada en Parámetros Generales"_.

Esto evita que un usuario agregue categorías o claves inválidas que el sistema no sabe procesar.

Categorías soportadas:

- `Solicitud`: montos máximo/mínimo, días de vencimiento, bloqueo por solicitud pendiente, fotos de cédula requerida, **tasas de interés disponibles**.
- `Renovacion`: `% pagado mínimo`, `permitir en mora`, `días de mora máximo`, `cubrir saldo`, `factor máximo de monto`.
- `Prestamo`: `TasaMoraDefault`, `DiasGraciaMora`.

### 2.5 Tasas de Interés por Clasificación (`TasasDisponibles`)

**Objetivo:** Controlar las tasas de interés que un gestor puede seleccionar al crear una solicitud. En vez de capturar una tasa manualmente, el gestor **selecciona** de una lista predefinida por clasificación.

**Flujo:**

1. El usuario con permiso de parámetros crea la clave `ReglaNegocio.Claves.Solicitud.TasasDisponibles` en Parámetros Generales con el valor JSON: `["18.00", "21.00", "24.00"]`.
2. Al crear una clasificación (ej. `Bueno`, `Regular`, `Malo`), el sistema **crea automáticamente** la regla `TasasDisponibles` copiando el valor del parámetro general.
3. El usuario puede editar las tasas por clasificación desde `/clasificaciones` → Reglas.
4. Al crear una solicitud, el sistema carga las tasas de la clasificación del cliente (o la clasificación `Estándar` si no tiene clasificación).
5. El campo de tasa en el formulario es un `MudSelect` con las tasas disponibles — **no editable manualmente**.

**Formato del valor:** JSON array de strings decimales representando porcentajes anuales.

```json
["18.00", "21.00", "24.00"]
```

**Comportamiento de fallback:**

| Escenario | Tasas mostradas |
|-----------|-----------------|
| Cliente tiene clasificación con `TasasDisponibles` | Tasas de esa clasificación |
| Cliente tiene clasificación sin `TasasDisponibles` | Tasas de clasificación `Estándar` |
| Clasificación `Estándar` no tiene `TasasDisponibles` | Tasas del parámetro general `ReglaNegocio.Claves.Solicitud.TasasDisponibles` |
| No existe ningún `TasasDisponibles` | Campo editable manualmente (fallback legacy) |

**Clasificación `Estándar`:** Clasificación por defecto que se crea en el seed. Funciona como fallback universal para clientes sin clasificación específica o sin regla configurada.

**Validaciones:**

- El valor debe ser un array JSON válido con al menos un elemento.
- Cada elemento debe ser un número decimal positivo.
- Al crear/editar desde la UI de parámetros, se valida el formato antes de guardar.
- Al crear la regla por clasificación, se hereda del parámetro general automáticamente.

**UI en solicitud:**

```
┌─────────────────────────────────┐
│ Tasa de interés                 │
│ ┌─────────────────────────────┐ │
│ │ 18.00% ▼                    │ │
│ ├─────────────────────────────┤ │
│ │ 18.00%                      │ │
│ │ 21.00%                      │ │
│ │ 24.00%                      │ │
│ └─────────────────────────────┘ │
└─────────────────────────────────┘
```

**⚠ UI de Administración PENDIENTE (Clasificaciones y Reglas):** La UI administrativa para crear/editar clasificaciones de cliente y reglas de negocio por clasificación ya está implementada en `/clasificaciones/reglas` (ver [SOLICITUDES.md](./SOLICITUDES.md)).

## 3. Cálculo de Amortización

El sistema soporta **3 métodos de cálculo de interés** seleccionables en el Simulador Avanzado. El plan de pagos real al aprobar una solicitud usa el **método francés** (interés a cada cuota).

### 3.1 Método 1: Interés al Capital Inicial (Simple/Flat)

El interés se calcula siempre sobre el capital original, no sobre el saldo pendiente.

```
interesPorPeriodo = capitalOriginal * (tasaAnual / 100 / periodosPorAnio)
capitalPorPeriodo = capitalOriginal / n
cuotaTotal = capitalPorPeriodo + interesPorPeriodo
```

- Cuota de capital constante, interés constante.
- El pago total por período es fijo.
- Es el método más simple; el prestatario paga el mismo interés cada cuota independientemente del saldo restante.

### 3.2 Método 2: Interés a Cada Cuota (Francés — Actual)

Método por defecto. Interés sobre saldo pendiente, cuota total fija.

```
tasaPeriodica = tasaAnual / 100 / periodosPorAnio
cuotaFija = monto * tasaPeriodica * (1 + tasaPeriodica)^n / ((1 + tasaPeriodica)^n - 1)
interes_i = saldo_i * tasaPeriodica
capital_i = cuotaFija - interes_i
saldo_i+1 = saldo_i - capital_i
```

### 3.3 Método 3: Interés Compuesto Bancario

Capitalización diaria sobre saldo pendiente con pagos periódicos.

```
tasaDiaria = tasaAnual / 100 / 360
interesDiario_i = saldo_i * tasaDiaria
saldoDiario_i+1 = saldo_i + interesDiario_i
(El saldo se capitaliza diariamente hasta la fecha de pago)
Al llegar la fecha de pago:
  pago = cuotaCalculada
  interesAcumulado = saldoDiario - saldoInicialPeriodo
  capital = pago - interesAcumulado
  saldo = saldoDiario - pago
```

- La tasa nominal anual se convierte a tasa diaria (base 360 días, convención bancaria).
- El interés se acumula diariamente y se descuenta del pago al vencimiento de cada cuota.
- El cálculo de la cuota fija usa la tasa efectiva equivalente.

### Frecuencias soportadas

Las frecuencias se leen del catálogo `TipoCuota` (`DiasPeriodo` y `PeriodosPorAnio`). Los valores iniciales del seed son:

| Tipo de cuota | Periodos por año | Días por periodo |
|---------------|------------------|------------------|
| Diario | 365 | 1 |
| Semanal | 52 | 7 |
| Quincenal | 26 | 15 |
| Mensual | 12 | 30 |

> Cada tenant puede personalizar estos valores desde el catálogo sin modificar código.

**Frecuencias adicionales del Simulador Avanzado:**

| Frecuencia | Descripción |
|------------|-------------|
| Manual | Intervalo en días definido por el usuario (ej: cada 20 días). El `DiasPeriodo` se calcula dinámicamente. |
| Días Específicos | Días del mes seleccionados (5, 15, 25). Las fechas de pago se generan en esos días cada mes desde la fecha del crédito. |

### Redondeo

- Cada cuota se redondea a 2 decimales.
- El capital, interés y saldo restante también se redondean a 2 decimales.
- La última cuota puede requerir ajuste por centavos (mejora pendiente).
- En el método compuesto bancario, el saldo capitalizado diariamente se calcula con máxima precisión y solo se redondea al aplicar el pago.

## 4. Controles y Validaciones

### 4.1 Controles existentes

- Una solicitud solo puede aprobarse si está en estado `EnRevisión`.
- Solo usuarios con `Solicitudes.Approve` pueden aprobar.
- Al aprobarse se genera el préstamo, plan de pagos y contrato.
- Renovaciones validan: % pagado mínimo, días de mora, monto cubra saldo, factor máximo.

### 4.2 Validaciones pendientes recomendadas

Para evitar que un gestor capture solicitudes fuera de política:

| Regla | Fuente | Cuándo aplicar |
|-------|--------|----------------|
| `TasaInteres <= TipoPrestamo.TasaDefecto` | `TipoPrestamo` | Crear/actualizar solicitud |
| `Plazo <= TipoPrestamo.PlazoMaximoMeses` | `TipoPrestamo` | Crear/actualizar solicitud |
| `MontoSolicitado <= MontoMaximo` | `ReglaNegocioClasificacion` o `ParametroGeneral` | Crear/actualizar solicitud |
| `MontoSolicitado >= MontoMinimo` | `ParametroGeneral` | Crear/actualizar solicitud |
| `Cliente no tenga préstamo activo` | `Prestamo` | Crear solicitud (configurable) |
| `TasaInteresAprobada <= TasaInteresSolicitada` | Aprobación | Aprobar solicitud |
| `MontoAprobado <= MontoSolicitado` | Aprobación | Aprobar solicitud |
| `PlazoAprobado <= PlazoSolicitado` | Aprobación | Aprobar solicitud |

### 4.3 Propuesta de permisos adicionales

| Permiso | Descripción |
|-----------|-------------|
| `Solicitudes.OverrideRate` | Permitir capturar tasa superior a la configurada |
| `Solicitudes.OverrideAmount` | Permitir capturar monto superior al límite |
| `Solicitudes.OverrideTerm` | Permitir capturar plazo superior al límite |
| `Prestamos.AuthorizeDisbursement` | Autorizar desembolso después de aprobación |

## 5. Configuración Recomendada para Pruebas

Antes de hacer el flujo de prueba, asegúrate de tener:

1. **Moneda**: `NIO` (Córdoba Nicaragüense) creada.
2. **Tipo de cuota**: `Mensual`.
3. **Tipo de préstamo**: ejemplo `Personal` con `TasaDefecto = 15`, `PlazoMaximoMeses = 24`.
4. **Clasificación de cliente**: `Standard`.
5. **Parámetros generales**:
   - `Solicitud.MontoMaximo` = `50000`
   - `Prestamo.TasaMoraDefault` = `2.0`

## 6. Criterios de Aceptación

- [x] Existe catálogo de tipos de préstamo con tasa y plazo máximo.
- [x] Existe tabla de parámetros generales por tenant.
- [x] Existen reglas de negocio por clasificación de cliente.
- [x] Se calcula amortización francesa según frecuencia de pago configurada en BD.
- [x] Validar tasa/plazo/monto al crear/editar solicitud.
- [x] Mostrar simulador/calculadora de cuota en la UI.
- [ ] Simulador avanzado con 3 métodos de interés documentados.
- [ ] Frecuencias Manual y Días Específicos documentadas.
- [ ] UI de administración de clasificaciones y reglas de negocio.
- [ ] Agregar permisos de override para excepciones.

## 7. Problemas Conocidos

### 7.1 EF Core concurrency dentro de transacciones explícitas

Al aprobar una solicitud, el endpoint `POST /api/solicitudes-credito/{id}/approve` abre una transacción explícita y ejecuta múltiples `SaveChangesAsync`. EF Core genera `UPDATE` en vez de `INSERT` para entidades hijas (`PlanPago`, `Contrato`) cuando se agregan a través de una navegación de una entidad principal ya trackeada (`prestamo.PlanPagos.Add(plan)`, `prestamo.Contrato = new Contrato`).

**Solución**: usar `await _unitOfWork.AddRangeAsync(entities, ct)` (método agregado a `IUnitOfWork`) para agregar entidades hijas directamente al `DbSet` correspondiente, forzando el estado `Added`.

**Archivos modificados**:
- `IUnitOfWork.cs` — nuevo método `AddRangeAsync<T>`
- `UnitOfWork.cs` — implementación
- `SolicitudCreditoService.cs` — `ApproveAsync` usa `AddRangeAsync` para `PlanPago` y `Contrato`

## 8. Próximos Pasos

1. Mostrar tasa/plazo/monto máximo en el formulario de solicitud.
2. Agregar pantalla de calculadora en MAUI para gestores.
3. Documentar límites legales de tasa por país/región.
4. ~~UI de administración de clasificaciones y reglas de negocio~~ — **Completado** (`/clasificaciones/reglas`).
5. Integrar Simulador Avanzado en la UI de solicitudes (ver [SOLICITUDES.md](./SOLICITUDES.md)).
6. **[NUEVO]** Implementar vencimiento automático de solicitudes (cron job + `Solicitud.DiasVencimiento`).
7. **[NUEVO]** Notificación de solicitud pendiente al crear y en listado (`Solicitud.BloquearSolicitudPendiente`).
8. **[NUEVO]** Captura y almacenamiento de fotos de cédula (`FotoCedulaRequerida`, campos `FotoCedulaFrontal`/`FotoCedulaPosterior`).

## 9. Relación con otros módulos

- **Clientes**: la clasificación del cliente determina reglas de negocio.
- **Solicitudes**: origen del préstamo; aquí se aplican los primeros controles.
- **Préstamos**: recibe los datos aprobados y genera el plan de pagos.
- **Cobranza**: usa `TasaMoraDefault` y `DiasGraciaMora` para cálculo de mora.
- **Pagos**: distribuye capital, intereses y mora según el plan de pagos.
