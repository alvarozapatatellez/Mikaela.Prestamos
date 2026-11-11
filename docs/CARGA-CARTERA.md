# Carga incremental de cartera (importación desde Excel)

Herramienta web para cargar cartera de forma **incremental**: de **1 a 5 préstamos por archivo**,
no todo el histórico de una vez. Sirve tanto para la carga inicial como para incorporar casos
sueltos sin volver a cargar el resto de la cartera.

La carga es **todo o nada**: primero valida el archivo completo (solo lectura) y solo escribe si
todas las filas son correctas. Cualquier error en una fila detiene la importación completa.

## Antes de la primera carga (prerrequisito)

La empresa debe configurar primero sus usuarios y gestores; la carga **no los crea**:

1. **Usuarios**: crear en Auth los usuarios del equipo de cobranza con rol `Gestor`.
2. **Gestores**: en **Gestión General → Gestores**, crear cada gestor y vincularlo a su usuario
   de Auth (o crear el usuario desde el mismo formulario). El **código de gestor** que se escribe
   en el Excel es el `userName` de Auth (por ejemplo `jperez`).
3. **Verificar**: en el modal de carga, "Ver gestores disponibles" debe listar el gestor como
   `Disponible`. Si la lista está vacía, la importación se bloquea: no hay a quién asignar la
   cartera.

Producción arranca con **0 gestores**; hay que crearlos antes de la primera carga real.

## Plantilla

La plantilla se descarga desde la propia app: **`/plantilla_carga_cartera.xlsx`**
(botón "Descargar plantilla" en el modal de carga). El archivo vive en
`UI.Web/wwwroot/plantilla_carga_cartera.xlsx` y se sirve por `MapStaticAssets`;
**no** usar más `docs/plantilla_carga_cartera.xlsx` (no existe en el contenedor de staging/producción).

Hojas:

- **Instrucciones**: guía de llenado (15 reglas).
- **Prestamos** (1 fila por préstamo): cliente (nombre completo, número de documento, tipo
  documento, tipo persona, teléfono, email, dirección) + préstamo (código, fecha desembolso,
  monto prestado, interés %, n.º pagos, valor cuota, frecuencia, moneda, tipo préstamo,
  saldo pendiente, estado, código gestor).
- **Pagos Historicos** (opcional, 1 fila por pago): código préstamo, fecha pago, monto pagado,
  método de pago.
- **Gestores**: **solo referencia**. Ya no crea gestores; se eliminó su fila de ejemplo para
  no confundir.

> Las columnas se leen **por encabezado**, no por posición: se toleran tildes, mayúsculas y
> pequeños cambios de nombre de columna. Las columnas obligatorias son cliente, documento,
> código de préstamo, fecha de desembolso, monto, n.º pagos, saldo pendiente y código de gestor.
>
> La fila de ejemplo de la hoja de préstamos y los códigos que empiezan con `EJEMPLO` se omiten.

## Flujo / endpoints

1. En **Préstamos → botón "Cargar cartera"** (permiso `Cartera.Import`) se abre el modal.
2. `GET api/cartera/gestores`: lista de gestores **disponibles** (ya existen y tienen usuario de
   Auth activo) con su código, nombre, email y estado. El usuario puede consultarla antes de
   escribir el código en el Excel.
3. `POST api/cartera/validar`: parsea el archivo y devuelve la **previsualización** fila por fila
   (cliente nuevo/existente, gestor resuelto, monto, saldo, cuotas, pagos, estado OK/Error).
   No escribe nada.
4. `POST api/cartera/importar`: vuelve a validar y, si todo está correcto, escribe en una sola
   transacción. Si algo falla, hace rollback y no deja datos a medias.
5. El botón "Importar cartera" permanece bloqueado hasta que la previsualización marque
   `PuedeImportar = true`.

### Mensajes de la previsualización

- `Cliente nuevo.` — el documento no existía en la base ni en el archivo.
- `Cliente creado en este archivo (reutilizado).` — ya apareció en una fila anterior del mismo
  archivo (el chip sigue diciendo "nuevo" porque el cliente aún no existía en la base).
- `Cliente existente reutilizado.` — ya estaba en la base y el nombre coincide.

El mensaje también indica si los pagos se **reconstruyeron según el saldo** o se **tomaron de la
hoja de pagos históricos**.

Para comprobar los pagos creados: `GET api/pagos/prestamo/{prestamoId}` (la ruta
`api/pagos?prestamoId=...` no existe y devuelve 404).

## Vinculación estricta

- **Gestor**: debe existir previamente en `GestorCobranza` y estar vinculado a un usuario real de
  Auth (activo). No se crean gestores ni identificadores sintéticos. Se acepta como código el
  `userName`, el email, la parte local del email o el nombre completo del usuario; si el valor es
  ambiguo, la fila falla y se pide el código exacto.
- **Cliente**: se reutiliza por `TipoDocumentoId + NumeroDocumento`. Si ya existe, el nombre debe
  coincidir (comparación sin tildes, mayúsculas ni espacios repetidos). Si el documento aparece
  dos veces en el archivo con nombres distintos, la carga falla.
- **Sin huérfanos**: cada préstamo se crea junto con su `GestionCobranza` (gestor Auth, gestor de
  cobranza, nombre, estado y fecha de asignación). No se crean `Contrato` ni `ClienteDocumento`.

## Validaciones y duplicados

- El archivo debe traer entre 1 y 5 préstamos. Más de 5 se rechaza y se pide dividir la cartera.
- Código de préstamo único en el archivo y en la base.
- Duplicado potencial: mismo cliente + mismo monto + misma fecha de desembolso (en el archivo o
  ya existente en la base).
- Longitudes de columnas (código 30, documento 20, nombre 200, teléfono 20, email 200,
  dirección 500) se validan antes de escribir, para devolver un error de fila claro.
- Estados: `Activo`, `Mora`, `Pagado`, `Cancelado`, `Castigado`, `Refinanciado`.
- Frecuencia: `Diario`, `Semanal`, `Quincenal`, `Mensual` (catálogo `TipoCuota`).
- Moneda: `NIO`, `USD` (o la moneda base si se deja vacía).
- Los pagos de la hoja `Pagos Historicos` que referencian un código que no está en la hoja de
  préstamos se ignoran y se reportan como advertencia.

## Saldo y reconstrucción de pagos

El saldo pendiente declarado es la fuente de verdad:

- **Préstamo vigente (`Activo`/`Mora`)**: no puede declarar saldo 0 (si está pagado, debe usar
  `Pagado`) ni un saldo mayor que el total del plan.
- **Préstamo terminal (`Pagado`, `Cancelado`, `Castigado`, `Refinanciado`)**: debe declarar saldo
  0; el plan se completa al 100 % y el saldo de capital y pendiente quedan en 0.

Cuando la hoja `Pagos Historicos` viene vacía, el sistema **reconstruye** el historial: registra
un pago por cada cuota en su **fecha de vencimiento** hasta cubrir `total del plan - saldo
pendiente`. La cuota límite queda `Parcial` con su `SaldoRestante` pendiente. El método de pago
usado es `Efectivo` y la nota indica que el pago fue reconstruido.

Si el archivo trae pagos históricos, se aplican en orden FIFO sobre las cuotas y deben cuadrar
con el saldo declarado (tolerancia `0.05`). Un pago que excede el total del plan es un error.

Los estados de cuota y los saldos se calculan con la misma convención que `PagoService`:
`SaldoCapital` = capital de las cuotas no pagadas; `SaldoPendiente` = monto de las cuotas
pendientes más el pendiente de las parciales.

## Servicios / archivos

- `Core.Application/Services/ExcelLector.cs` — lector `.xlsx` (OOXML) sin dependencias.
- `Core.Application/Services/CarteraImportService.cs` + `Interfaces/ICarteraImportService.cs` —
  parseo, validación, reconstrucción de pagos y materialización.
- `Core.Application/Interfaces/IGestorDirectorio.cs` +
  `Api/Services/GestorDirectorio.cs` — directorio de gestores vinculados a Auth (paginado,
  `PageSize = 1000`).
- `Core.Application/DTOs/CarteraImportDtos.cs` — resultado, previsualización por fila y gestor
  disponible.
- `Api/Controllers/CarteraController.cs` — `GET gestores`, `POST validar`, `POST importar`.
- `Api/Authorization/Permissions.cs` — `Cartera.Import`.
- `UI.Shared/Services/CarteraImportService.cs` + `ApiService.UploadFileAsync` (multipart).
- `UI.Shared/Pages/Admin/Prestamos.razor` — botón "Cargar cartera" (modal `CarteraImportDialog`).
- `UI.Shared/Components/CarteraImportDialog.razor` — ayuda tras el icono de información, lista de
  gestores disponibles, previsualización y bloqueo de la importación si hay errores.
- `UI.Web/Controllers/ProxyController.cs` — reenvía `multipart/form-data` tal cual (el `IFormFile`
  se enlaza en el API de negocios).

## Modelo de amortización

El plan de cuotas se elige **por empresa** vía el parámetro general `Cartera.ModeloAmortizacion`:

- **`informal`** (por defecto): modelo simple del prestamista informal — interés fijo
  (`monto * (1 + tasa/100)` distribuido en `n` cuotas). Si la plantilla informa el **valor de
  cuota real**, ese manda y los intereses del plan se derivan de él para que
  `MontoCuota = Capital + Interes`.
- **`sistema`** (o `formal` / `sistematizado`): usa `AmortizacionHelper.CalcularAmortizacion`
  (cuota fija francesa por defecto; `Cartera.MetodoInteres` permite Francés=1, Alemán=2,
  Americano=3, Flat=4, SoloInterés=5; `Cartera.TipoTasa` opcional).

En ambos modelos la primera cuota vence **un período después del desembolso** (misma convención
que `AmortizacionHelper`).

Parámetros (todos en `ParametrosGenerales` por tenant):
- `Cartera.ModeloAmortizacion` → `informal` | `sistema`
- `Cartera.MetodoInteres` → int (default `1` = Francés)
- `Cartera.TipoTasa` → int (opcional)

## Consecutivo de recibos

Los pagos (reconstruidos o históricos) generan recibo con el consecutivo configurado para la
entidad `Recibo` (o el definido en `Consecutivo.Recibo`). Si no existe, la carga se detiene con un
mensaje claro antes de escribir.

## Permisos / menú

- Permiso único: **`Cartera.Import`** (recurso `Cartera`, acción `Import`). Protege los tres
  endpoints (`gestores`, `validar`, `importar`).
- Se declara en `Api/Authorization/Permissions.cs` (constante `Cartera.Import`) y se referencia
  directo en los endpoints y en el `AuthorizeView` del botón.
- **Seed de Auth (producción):** el permiso está en
  `Merakodesoft.Auth.Controller.Api/SeedData/seed-tenant.json` (sección `permissions`).
  Ojo: el rol **Admin del tenant de Préstamos** usa una lista explícita
  (`permissionNames`), no `assignAllPermissions`, así que el permiso debe estar
  también en esa lista. Si otro rol debe verlo, hay que añadirlo explícito en su
  `permissionNames` (o por la UI de Permisos).
- **En prueba (manual):** crear el permiso `Cartera.Import` desde la UI del módulo de Permisos del
  Auth y asignarlo al rol deseado.
- **No requiere nodo de menú**: es un botón dentro de la página de Préstamos, no una ruta propia.

## Limitaciones conocidas

- `GestoresCobranzaController.GetAll` sigue enriqueciendo con `GetAllAsync(null)` (solo primera
  página de Auth). No forma parte de este cambio; el directorio de la carga sí pagina completo.
- No existe libro de caja ni recargo monetario por mora: la carga no inventa movimientos.
