# Caso de Uso: Plantillas de Documentos

| Campo | Valor |
|-------|-------|
| **Estado** | **PENDIENTE** |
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
- `ParametroGeneral` o nueva entidad `PlantillaDocumento` (plantillas editables)
- `Tenant` (logo, datos de la empresa)

## 9. Próximos Pasos

- [ ] Definir contenido exacto de cada plantilla (requiere revisar imágenes de referencia).
- [ ] Seleccionar librería de generación de PDF.
- [ ] Crear las plantillas HTML/Razor.
- [ ] Implementar endpoints de generación.
- [ ] Implementar UI de preview y descarga.
