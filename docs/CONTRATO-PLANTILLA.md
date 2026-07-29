# README - Plantilla Contrato de Préstamo con Garantía Mobiliaria

Este archivo describe el modelo de contrato en dos hojas.  
Los campos entre `{{ }}` son dinámicos y deben llenarse con los datos de la solicitud de préstamo aprobada.

---

## Hoja 1: CONTRATO DE PRÉSTAMO CON GARANTÍA MOBILIARIA

{{nombre_empresa}}   
{{slogan_empresa}}  

**CONTRATO DE PRÉSTAMO CON GARANTÍA MOBILIARIA**

Nosotros: **{{acreedor_nombre}}**, con número de cédula N°: **{{acreedor_cedula}}**, y del domicilio en **{{acreedor_domicilio}}**, quien actúa en nombre propio y en adelante se denominará “EL ACREEDOR”, y **{{deudor_nombre}}** (**{{deudor_estado_civil}}**, **{{deudor_profesion}}**, **{{deudor_domicilio}}**) con documento de identidad número: **{{deudor_cedula}}**, en adelante “EL DEUDOR”, hemos convenido en celebrar el presente contrato de Préstamo con Garantía Mobiliaria que se regirá por las siguientes cláusulas:

### CLÁUSULA PRIMERA: OTORGAMIENTO DEL CRÉDITO Y DESTINO
EL ACREEDOR otorga el presente crédito a EL DEUDOR por la cantidad de **{{monto_numero}}** (C$ **{{monto_letras}}**).

### CLÁUSULA SEGUNDA: TASA DE INTERÉS CORRIENTE Y MORATORIO
EL DEUDOR reconoce a favor de EL ACREEDOR una tasa de interés corriente fija equivalente al **{{interes_corriente}}%** mensual sobre el saldo de principal.  
Interés moratorio equivalente al 2%, calculado sobre saldo de capital vencido.

### CLÁUSULA TERCERA: PLAZO Y MONTO DE LAS CUOTAS
EL DEUDOR se obliga a pagar a EL ACREEDOR la cantidad de **{{cuota_numero}}** (Valor en letras **{{cuota_letras}}**) córdobas, en el plazo de **{{plazo}}**, comenzando el **{{fecha_inicio}}** y finalizando el **{{fecha_fin}}**.

### CLÁUSULA CUARTA: LUGAR, FORMA Y MEDIOS DE PAGO
Los pagos deberán realizarse en efectivo, en moneda de curso legal, entregados directamente al gestor de cobro autorizado.

### CLÁUSULA QUINTA: GARANTÍA MOBILIARIA
Para garantizar el pago del crédito, EL DEUDOR constituye a favor de EL ACREEDOR los bienes detallados en la Hoja 2.

---

## Hoja 2: DETALLE DE GARANTÍAS MOBILIARIAS

**AL INSTANTE**  
Préstamos Dentro y Fuera del País  

### UBICACIÓN DE LAS GARANTÍAS
- Casa de habitación: {{ubicacion_casa}}  
- Negocio/Local: {{ubicacion_negocio}}  

### TABLA DE BIENES EN GARANTÍA

| Item # | Descripción | Marca/Modelo | Valor estimado | Nuevo | Usado |
|--------|-------------|--------------|----------------|-------|-------|
| 1 | {{bien1_desc}} | {{bien1_marca}} | {{bien1_valor}} | {{bien1_nuevo}} | {{bien1_usado}} |
| 2 | {{bien2_desc}} | {{bien2_marca}} | {{bien2_valor}} | {{bien2_nuevo}} | {{bien2_usado}} |
| … | … | … | … | … | … |

**Suma Total estimada:** {{suma_total}}

---

### CLÁUSULA SEXTA: ACEPTACIÓN
Las partes contratantes, EL ACREEDOR y EL DEUDOR, en señal de aceptación de las obligaciones y estipulaciones contenidas en las cláusulas precedentes, firmamos en la ciudad de **{{ciudad}}**, a los **{{dia}}** días del mes de **{{mes}}** del año **{{anio}}**.

EL ACREEDOR: ___________________________  
EL DEUDOR: ___________________________

---

## 1. Objetivo
Crear una plantilla configurable, que podamos almacenar en la base de datos, por empresa, para diferentes formatos, en este caso Contratos, para que podamos realizar preview desde donde queramos mostrar y podamos imprimir
