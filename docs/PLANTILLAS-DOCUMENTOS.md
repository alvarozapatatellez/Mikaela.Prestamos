# Caso de Uso: Plantillas de Documentos

| Campo | Valor |
|-------|-------|
| **Estado** | **En progreso** (entidad, CRUD, editor, renderizado con plantilla DB y bienes reales ✅; PDF, recibo/solicitud e imágenes pendientes) |
| **Módulo** | Solicitudes / Préstamos |
| **Página** | Preview en solicitud, descarga desde préstamo |
| **Permisos clave** | `Solicitudes.Read`, `Prestamos.Read` |

## 1. Objetivo

Generar documentos imprimibles (PDF) a partir de plantillas con datos dinámicos del sistema. Los documentos se generan al aprobar una solicitud o durante la gestión del préstamo.

## 2. Documentos a Generar

| # | Documento | Momento de generación | Datos principales |
|---|-----------|----------------------|-------------------|
| 1 | **Solicitud de Crédito** | Al crear/enviar solicitud | Datos del solicitante, negocio, monto, tasa, plazo, firma |
| 2 | **Recibo de Desembolso** | Al aprobar y desembolsar | Monto desembolsado, fecha, cliente, referencia, firma de recibido |
| 3 | **Contrato de Préstamo con Garantía Mobiliaria** | Al aprobar solicitud | Datos del deudor, condiciones del préstamo, garantía, cláusulas, firmas |

## 3. Requisitos Funcionales

| ID | Requisito |
|----|-----------|
| RF1 | Definir plantillas HTML/CSS para cada documento con placeholders para datos dinámicos. |
| RF2 | Motor de reemplazo de placeholders: reemplazar `{Cliente.Nombre}`, `{Prestamo.Monto}`, etc. |
| RF3 | Generar PDF desde la plantilla HTML (usando librería como QuestPDF, PuppeteerSharp o wkhtmltopdf). |
| RF4 | Vista previa (preview) del documento en el navegador antes de descargar/imprimir. |
| RF5 | Descarga del documento como PDF. |
| RF6 | Impresión directa desde el navegador. |
| RF7 | Los documentos deben incluir logo de la empresa, datos del tenant y pie de página. |
| RF8 | La firma capturada en `FirmaBase64` debe insertarse como imagen en los documentos que la requieran. |
| RF9 | Contrato debe incluir tabla de amortización generada por el simulador. |
| RF10 | Las plantillas deben ser editables por el tenant (configuración en `ParametroGeneral` o tabla dedicada). |

## 4. Plantillas

### 4.1 Solicitud de Crédito

**Contenido típico:**
- Encabezado: logo empresa, nombre del tenant, título "SOLICITUD DE CRÉDITO"
- Datos personales: nombre, documento, teléfono, dirección, estado civil
- Datos del negocio: nombre, antigüedad, dirección
- Datos del crédito: monto solicitado, tasa, plazo, frecuencia de pago, método de cálculo
- Resultado del simulador: cuota, total intereses, total a pagar
- Firma del solicitante (imagen)
- Pie de página: fecha, número de solicitud

### 4.2 Recibo de Desembolso

**Contenido típico:**
- Encabezado: logo empresa, título "RECIBO DE DESEMBOLSO"
- Número de recibo / referencia
- Fecha de desembolso
- Nombre del cliente
- Monto desembolsado (en número y letras)
- Concepto: "Desembolso de préstamo #{código}"
- Firma de quien entrega
- Firma de quien recibe (del cliente)
- Pie de página

### 4.3 Contrato de Préstamo con Garantía Mobiliaria

**Contenido típico:**
- Encabezado: logo empresa, título "CONTRATO DE PRÉSTAMO CON GARANTÍA MOBILIARIA"
- Número de contrato
- Fecha de suscripción
- **DATOS DEL ACREEDOR**: razón social, RUC, dirección, representante legal
- **DATOS DEL DEUDOR**: nombre, documento, dirección, teléfono
- **CLÁUSULAS**:
  - Primera: Objeto del contrato (monto del préstamo)
  - Segunda: Plazo y forma de pago (tabla de amortización)
  - Tercera: Tasa de interés
  - Cuarta: Garantía mobiliaria (descripción de bienes en garantía)
  - Quinta: Obligaciones del deudor
  - Sexta: Mora y penalidades
  - Séptima: Vencimiento anticipado
  - Octava: Jurisdicción y competencia
- **GARANTÍA MOBILIARIA**: descripción de bienes, valor estimado
- Tabla de amortización
- Firmas: acreedor, deudor, fiador (si aplica)
- Pie de página

## 5. Tecnología Propuesta

| Componente | Opción | Justificación |
|-----------|--------|---------------|
| Motor de plantillas | Razor Templates o Scriban | Permite lógica condicional y loops en la plantilla |
| Generación PDF | QuestPDF | Libre, moderno, buena integración con .NET |
| Alternativa PDF | PuppeteerSharp (headless Chrome) | Si se quiere renderizar HTML+CSS completo |
| Vista previa | HTML embebido en MudDialog | El usuario ve el documento antes de generar PDF |
| Almacenamiento | Generación on-demand (no guardar PDF) | Se genera cada vez que se necesita, con datos actuales |

## 6. API Endpoints (Propuestos)

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| GET | `/api/solicitudes-credito/{id}/documento/solicitud` | Genera PDF de solicitud de crédito |
| GET | `/api/prestamos/{id}/documento/contrato` | Genera PDF del contrato |
| GET | `/api/prestamos/{id}/documento/recibo-desembolso` | Genera PDF del recibo |
| GET | `/api/solicitudes-credito/{id}/preview/solicitud` | Preview HTML de solicitud |
| GET | `/api/prestamos/{id}/preview/contrato` | Preview HTML de contrato |

## 7. UI/UX

- En la vista de solicitud (modo revisión): botón **"Ver Solicitud"** que abre preview en dialog.
- En la vista de préstamo: botones **"Ver Contrato"** y **"Ver Recibo"**.
- Los previews se muestran en un `MudDialog` maximizado con botones de **Descargar PDF** e **Imprimir**.
- La firma se muestra como imagen inline en el documento.

## 8. Entidades Involucradas

- `SolicitudCredito` (fuente de datos para solicitud)
- `Prestamo` (fuente de datos para contrato y recibo)
- `Cliente` (datos personales)
- `PlanPago` (tabla de amortización)
- `ContratoTemplate` — entidad dedicada con los campos:
  - `Nombre`, `Descripcion`
  - `TipoContrato` (ej: "Personal") — vincula al tipo de préstamo
  - `TipoPlantilla` ("Contrato", "Reporte", "Carta", "General")
  - `ModuloAplicacion` ("Prestamos", "Cobranza", "General")
  - `ContenidoPlantilla` (HTML con placeholders `{{...}}`)
  - `EstaActiva`, `Orden`
- `Tenant` (logo, datos de la empresa)

## 9. Implementación Actual

### 9.1 ContratoTemplate (Completado)

Se creó la entidad `ContratoTemplate` con su tabla, CRUD API y UI de gestión.

### 9.2 Editor de Plantillas con Quill.js (Completado)

Se implementó un **RichTextEditor WYSIWYG** basado en Quill.js v1.3.7 integrado vía JS interop:

**Componentes creados:**
- `RichTextEditor.razor` — componente Blazor reutilizable con:
  - Toolbar completo: headers, bold/italic/underline/strike, listas ordenadas/bullets, alineación
  - `@bind-Value` para two-way binding del HTML
  - Lista de placeholders categorizados con botón de inserción
  - Soporte para `PlaceholderGroups` (categorías + items)
- `quillEditor.js` — módulo JS que maneja:
  - Inicialización de Quill en un div, set/get de contenido
  - Inserción de `{{placeholder}}` en la posición del cursor
  - Callback `OnContentChanged` vía `DotNetReference` para sincronizar con Blazor
  - Cleanup al destruir el componente
- `PlaceholderHelper.cs` — placeholders categorizados para contratos:
  - Empresa/Acreedor, Deudor, Monto/Cuotas, Intereses, Fechas, Garantías, Especiales

**Placeholders disponibles en plantilla:**
```
{{nombre_empresa}}, {{slogan_empresa}}, {{acreedor_nombre}}, {{acreedor_cedula}},
{{acreedor_domicilio}}, {{deudor_nombre}}, {{deudor_cedula}}, {{deudor_estado_civil}},
{{deudor_profesion}}, {{deudor_domicilio}}, {{monto_numero}}, {{monto_letras}},
{{cuota_numero}}, {{cuota_letras}}, {{tipo_cuota}}, {{periodos}},
{{interes_corriente}}, {{interes_moratorio}}, {{ciudad}}, {{dia}}, {{mes}}, {{anio}},
{{fecha_inicio}}, {{fecha_fin}}, {{ubicacion_casa}}, {{ubicacion_negocio}},
{{tabla_bienes}}, {{renovacion_nota}}
```

### 9.3 Plantilla por Defecto (Completado)

- `DefaultContractTemplate` en Domain — raw string con el contrato HTML completo usando placeholders
- Al crear un nuevo tenant se seedea automáticamente una plantilla "Contrato de Préstamo Personal" activa
- Al crear una nueva plantilla desde la UI, se pre-puebla con el contenido por defecto
- API endpoint `GET /api/contrato-templates/default` devuelve la plantilla por defecto

### 9.4 Motores de Reemplazo

- `ContratoHtmlGenerator.RenderizarPlantilla(templateHtml, modelo)` — reemplaza `{{placeholders}}` con valores reales usando `StringBuilder.Replace`
- La generación de HTML del contrato se mantiene en `ContratoHtmlGenerator.Generar(modelo)` que usa la plantilla seed + RenderizarPlantilla

### 9.5 Recibo de Pago (FASE 6.2 — Completado)

- `ReciboHtmlGenerator` (Helpers) — plantilla por defecto + `RenderizarPlantilla` con placeholders propios del recibo:
  ```
  {{nombre_empresa}}, {{slogan_empresa}}, {{numero_recibo}}, {{numero_contrato}},
  {{codigo_prestamo}}, {{tipo_prestamo}}, {{cliente_nombre}}, {{cliente_cedula}},
  {{cliente_direccion}}, {{fecha_pago}}, {{fecha_emision}}, {{monto_pagado}},
  {{metodo_pago}}, {{banco}}, {{numero_transaccion}}, {{cuota_aplicada}},
  {{saldo_pendiente}}, {{usuario_registra}}, {{notas}}, {{tabla_distribucion}},
  {{sello_anulado}}
  ```
- El recibo se genera on-demand desde `PagoService.GenerarReciboHtmlAsync(pagoId)`: intenta usar una plantilla activa de `ContratoTemplate` con `TipoContrato = "Recibo"` y, si no existe, usa la plantilla por defecto.
- Al inicializar el tenant (seed idempotente del `TenantMiddleware`), se crea automáticamente la plantilla **"Recibo de Pago"** (`TipoContrato = "Recibo"`, activa, con el HTML por defecto) para que el usuario tenga una base editable y no parta de cero. El HTML por defecto vive en `DefaultReciboTemplate` (Domain) y `ReciboHtmlGenerator` lo usa como fallback.
- El editor de plantillas (`ContratoTemplateFormDialog`) detecta `TipoContrato = "Recibo"` (o `TipoPlantilla = "Recibo"`): cambia el catálogo de placeholders a los del recibo y precarga el contenido por defecto del recibo al crear. El valor que el generador busca es exactamente `TipoContrato = "Recibo"`.
- La UI (`ReciboPagoDialog`) muestra el recibo en un iframe (preview) con botón **Compartir** (Web Share API). Impresión/PDF pendiente.
- Los recibos de pagos anulados muestran el sello ANULADO con motivo, usuario y fecha.

## 10. Pendiente para Futuras Iteraciones

> **Nota de prioridad**: todo lo relacionado con generación de PDF, reportes e impresión de imágenes se posterga para después de garantizar los flujos operativos principales (solicitudes, préstamos, cobranza, rutas, MAUI). Se conserva en este documento como referencia para no perder el norte.

### Postergados (PDF, reportes e imágenes)
- [ ] Generación de PDF desde la plantilla HTML (QuestPDF / PuppeteerSharp)
- [ ] Plantillas para Recibo de Desembolso y Solicitud de Crédito
- [ ] Inserción de logo de la empresa y firma como imágenes en el documento

### Pendientes acordados (sesión 2026-09-10) — sin implementar aún

Análisis acordado para el tema de plantillas; se deja registrado y **no se implementa todavía**.

- [ ] **Cambiar la etiqueta "Tipo de contrato"** en el formulario de plantilla: hoy es texto libre y es la llave de selección (`GetActivaByTipoAsync`). Rediseño propuesto:
  - `TipoPlantilla` (Contrato/Recibo/Reporte/Carta/General) pasa a ser la **llave de selección** del renderizado.
  - `TipoContrato` queda como **subtipo opcional solo para plantillas de tipo Contrato** (ej. Personal/Comercial); el campo debe ocultarse/ignorarse cuando la plantilla no es contrato.
- [ ] **Catálogo de campos desde el servidor**: endpoint por tipo de plantilla (p. ej. `GET /api/plantillas/campos?tipoPlantilla=Recibo&modulo=Prestamos`) derivado de los modelos reales de renderizado (`ReciboPagoModeloDto`, `ContratoModeloDto`) + campos calculados (`tabla_bienes`, `tabla_distribucion`, `sello_anulado`, `notas`, `renovacion_nota`). El panel lateral de "campos disponibles" consume ese catálogo y muestra **solo lo que la API realmente devuelve**.
- [ ] **Validación de placeholders**: marcar en el editor los tokens desconocidos (los que el motor de reemplazo no puede llenar); dejar de mostrar `{{...}}` literales sin aviso.
- [ ] **Empresa real del tenant**: conectar `nombre_empresa`/`slogan_empresa` al tenant autenticado (hoy hardcodeado como "MerakodeSoft" en `ContratoInfoHelper`, `PagoService` y ticket); definir qué datos de empresa queremos (logo, RUC, teléfono, dirección, acreedor).
- [ ] **`monto_letras` / `cuota_letras`**: implementar conversión a letras real (hoy es un stub que devuelve el número formateado).
- [ ] Reescribir el catálogo actual de `PlaceholderHelper` para que salga del catálogo del servidor (fuente única de verdad), con fallback embebido para MAUI offline.
- [ ] **Formato Ticket/Web quedaría fuera (decisión)**: nada de formatos para MAUI por ahora; el ticket térmico 80 mm mantiene su formato fijo (`GeneradorEscPos`/`GeneradorTicketImagen`), ignorando plantillas. La personalización para clientes se evalúa luego.

### Completados en FASE 5.6
- [x] Entidad `ContratoTemplate` con CRUD y editor RichText (Quill.js)
- [x] Generador de contrato lee plantilla activa desde DB (`GetActivaByTipoAsync`) con fallback a HTML por defecto
- [x] Pasar `BienesGarantia` reales de la solicitud al modelo del contrato
- [x] Vista previa del contrato renderizado con datos reales en `PrestamoDetalleDialog`
- [x] Impresión directa desde el navegador (iframe + print)
- [x] Botón "Compartir" de Contrato y Plan de Pagos vía Web Share API
