# Carga inicial de cartera (importación desde Excel)

Herramienta web para cargar la **cartera inicial** de una empresa a partir de un archivo `.xlsx`.
Crea gestores, clientes, préstamos, plan de pagos y pagos históricos.

## Plantilla

La plantilla se descarga desde la propia app: **`/plantilla_carga_cartera.xlsx`**
(botón "Descargar plantilla" en el modal de carga). El archivo vive en
`UI.Web/wwwroot/plantilla_carga_cartera.xlsx` y se sirve por `MapStaticAssets`;
**no** usar más `docs/plantilla_carga_cartera.xlsx` (no existe en el contenedor de staging/producción).

Hojas (por orden):
- **Instrucciones**: guía de llenado.
- **Préstamos** (1 fila por préstamo): Cliente (nombre, documento, tipo documento, tipo persona, teléfono, email, dirección) + Préstamo (código, fecha desembolso, monto prestado, interés %, n° pagos, valor cuota, frecuencia, moneda, tipo préstamo, saldo pendiente, estado, nombre gestor).
- **Pagos Históricos** (1 fila por pago): código préstamo, fecha pago, monto, método de pago.
- **Gestores**: nombre, teléfono, email.

> El ejemplo de la plantilla (lienzo con "Ejemplo...") se omite automáticamente en la importación.

## Flujo / endpoint

1. En la página **Préstamos → botón "Cargar cartera"** (visible solo con el permiso `Cartera.Import`), que abre un modal.
2. En el modal se sube el `.xlsx` → `api/cartera/importar` (multipart, por tenant desde el JWT).
3. El backend parsea el `.xlsx` **sin librerías externas** (`System.IO.Compression` + `System.Xml.Linq`; soporta cadenas compartidas e inline), y materializa:
   - **Gestores** (hoja Gestores y/o el nombre en cada préstamo).
   - **Clientes** (dedup por tipo documento + número).
   - **Préstamos** con su **plan de pagos** y saldo inicial.
   - **Pagos históricos** aplicados sobre las cuotas (marcan Pagada/Parcial y generan `PagoCuota`).
4. Devuelve un resumen (creados/existentes, cuotas, pagos y errores por fila).

## Servicios / archivos

- `Core.Application/Services/ExcelLector.cs` — lector `.xlsx` (OOXML) sin dependencias.
- `Core.Application/Services/CarteraImportService.cs` + `Interfaces/ICarteraImportService.cs` — lógica de importación.
- `Core.Application/DTOs/CarteraImportDtos.cs` — DTOs de resultado y filas.
- `Api/Controllers/CarteraController.cs` — `POST api/cartera/importar`.
- `Api/Authorization/Permissions.cs` — `Cartera.Import`.
- `UI.Shared/Services/CarteraImportService.cs` + `ApiService.UploadFileAsync` (multipart).
- `UI.Shared/Pages/Admin/Prestamos.razor` — botón "Cargar cartera" (modal `CarteraImportDialog`).
- `UI.Shared/Components/CarteraImportDialog.razor` — modal de carga.
- `UI.Web/Controllers/ProxyController.cs` — se ajustó el proxy para reenviar `multipart/form-data` tal cual (el `IFormFile` se enlaza en el API de negocios).

## Modelo de amortización

El plan de cuotas se elige **por empresa** vía el parámetro general `Cartera.ModeloAmortizacion`:

- **`informal`** (por defecto): modelo simple del prestamista informal — interés fijo
  (`monto * (1 + tasa/100)` distribuido en `n` cuotas).
- **`sistema`** (o `formal` / `sistematizado`): usa `AmortizacionHelper.CalcularAmortizacion`
  (cuota fija francesa para valores; `Cartera.MetodoInteres` permite Francés=1, Alemán=2,
  Americano=3, Flat=4, SoloInterés=5; `Cartera.TipoTasa` opcional).

Parámetros (todos en `ParametrosGenerales` por tenant):
- `Cartera.ModeloAmortizacion` → `informal` | `sistema`
- `Cartera.MetodoInteres` → int (default `1` = Francés)
- `Cartera.TipoTasa` → int (opcional)

## Préstamos terminales / histórico

Los préstamos con estado `Pagado`, `Cancelado`, `Castigado` o `Refinanciado` se importan como
**registro histórico** y el sistema **cierra su saldo (capital y pendiente) en 0** aunque no
traigan pagos. Los pagos de la hoja `Pagos Históricos` se aplican sobre las cuotas
(`Pagada`/`Parcial`) y generan el recibo con consecutivo "Recibo".

## Permisos / menú

- Permiso único: **`Cartera.Import`** (recurso `Cartera`, acción `Import`).
- Se declara en `Api/Authorization/Permissions.cs` (constante `Cartera.Import`) y se referencia
  directo en el endpoint y en el `AuthorizeView` del botón.
- **Seed de Auth (producción):** el permiso se añadió a
  `Merakodesoft.Auth.Controller.Api/SeedData/seed-tenant.json` (sección `permissions`). El rol
  **Admin** lo obtiene automáticamente por `assignAllPermissions: true`; si otro rol debe verlo,
  hay que añadirlo explícito en su `permissionNames` (o por la UI de Permisos).
- **En prueba (manual):** crear el permiso `Cartera.Import` desde la UI del módulo de Permisos del
  Auth y asignarlo al rol deseado.
- **No requiere nodo de menú**: es un botón dentro de la página de Préstamos, no una ruta propia.
