namespace Mikaela.Prestamos.UI.Shared.Models
{
    public class PlaceholderGroup
    {
        public string Category { get; set; } = string.Empty;
        public List<PlaceholderItem> Items { get; set; } = [];
    }

    public class PlaceholderItem
    {
        public string Label { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }

    public static class PlaceholderHelper
    {
        public static readonly List<PlaceholderGroup> ContractPlaceholders =
        [
            new()
            {
                Category = "Empresa / Acreedor",
                Items =
                [
                    new() { Label = "Nombre de la Empresa", Value = "{{nombre_empresa}}" },
                    new() { Label = "Slogan", Value = "{{slogan_empresa}}" },
                    new() { Label = "Nombre del Acreedor", Value = "{{acreedor_nombre}}" },
                    new() { Label = "Cédula del Acreedor", Value = "{{acreedor_cedula}}" },
                    new() { Label = "Domicilio del Acreedor", Value = "{{acreedor_domicilio}}" },
                ]
            },
            new()
            {
                Category = "Deudor",
                Items =
                [
                    new() { Label = "Nombre del Deudor", Value = "{{deudor_nombre}}" },
                    new() { Label = "Cédula del Deudor", Value = "{{deudor_cedula}}" },
                    new() { Label = "Estado Civil", Value = "{{deudor_estado_civil}}" },
                    new() { Label = "Profesión / Oficio", Value = "{{deudor_profesion}}" },
                    new() { Label = "Domicilio del Deudor", Value = "{{deudor_domicilio}}" },
                ]
            },
            new()
            {
                Category = "Monto y Cuotas",
                Items =
                [
                    new() { Label = "Monto (número)", Value = "{{monto_numero}}" },
                    new() { Label = "Monto (letras)", Value = "{{monto_letras}}" },
                    new() { Label = "Cuota (número)", Value = "{{cuota_numero}}" },
                    new() { Label = "Cuota (letras)", Value = "{{cuota_letras}}" },
                    new() { Label = "Tipo de Cuota", Value = "{{tipo_cuota}}" },
                    new() { Label = "Períodos", Value = "{{periodos}}" },
                ]
            },
            new()
            {
                Category = "Intereses",
                Items =
                [
                    new() { Label = "Interés Corriente %", Value = "{{interes_corriente}}" },
                    new() { Label = "Interés Moratorio %", Value = "{{interes_moratorio}}" },
                ]
            },
            new()
            {
                Category = "Fechas y Plazo",
                Items =
                [
                    new() { Label = "Ciudad", Value = "{{ciudad}}" },
                    new() { Label = "Día", Value = "{{dia}}" },
                    new() { Label = "Mes", Value = "{{mes}}" },
                    new() { Label = "Año", Value = "{{anio}}" },
                    new() { Label = "Fecha de Inicio", Value = "{{fecha_inicio}}" },
                    new() { Label = "Fecha de Fin", Value = "{{fecha_fin}}" },
                    new() { Label = "Plazo (ej: 5 mensual)", Value = "{{plazo}}" },
                ]
            },
            new()
            {
                Category = "Garantías",
                Items =
                [
                    new() { Label = "Ubicación Casa", Value = "{{ubicacion_casa}}" },
                    new() { Label = "Ubicación Negocio", Value = "{{ubicacion_negocio}}" },
                    new() { Label = "Tabla de Bienes", Value = "{{tabla_bienes}}" },
                    new() { Label = "Suma Total Estimada", Value = "{{suma_total}}" },
                ]
            },
            new()
            {
                Category = "Especiales",
                Items =
                [
                    new() { Label = "Nota de Renovación", Value = "{{renovacion_nota}}" },
                ]
            },
        ];

        public static readonly List<PlaceholderGroup> ReciboPlaceholders =
        [
            new()
            {
                Category = "Empresa",
                Items =
                [
                    new() { Label = "Nombre de la Empresa", Value = "{{nombre_empresa}}" },
                    new() { Label = "Slogan", Value = "{{slogan_empresa}}" },
                ]
            },
            new()
            {
                Category = "Identificación",
                Items =
                [
                    new() { Label = "Número de Recibo", Value = "{{numero_recibo}}" },
                    new() { Label = "Número de Contrato", Value = "{{numero_contrato}}" },
                    new() { Label = "Código de Préstamo", Value = "{{codigo_prestamo}}" },
                    new() { Label = "Tipo de Préstamo", Value = "{{tipo_prestamo}}" },
                ]
            },
            new()
            {
                Category = "Cliente",
                Items =
                [
                    new() { Label = "Nombre del Cliente", Value = "{{cliente_nombre}}" },
                    new() { Label = "Cédula del Cliente", Value = "{{cliente_cedula}}" },
                    new() { Label = "Dirección del Cliente", Value = "{{cliente_direccion}}" },
                ]
            },
            new()
            {
                Category = "Pago",
                Items =
                [
                    new() { Label = "Monto Pagado", Value = "{{monto_pagado}}" },
                    new() { Label = "Fecha de Pago", Value = "{{fecha_pago}}" },
                    new() { Label = "Método de Pago", Value = "{{metodo_pago}}" },
                    new() { Label = "Banco", Value = "{{banco}}" },
                    new() { Label = "Número de Transacción", Value = "{{numero_transaccion}}" },
                    new() { Label = "Cuota Aplicada", Value = "{{cuota_aplicada}}" },
                    new() { Label = "Saldo Pendiente", Value = "{{saldo_pendiente}}" },
                    new() { Label = "Usuario que Registra", Value = "{{usuario_registra}}" },
                    new() { Label = "Notas", Value = "{{notas}}" },
                ]
            },
            new()
            {
                Category = "Especiales",
                Items =
                [
                    new() { Label = "Tabla de Distribución", Value = "{{tabla_distribucion}}" },
                    new() { Label = "Fecha de Emisión", Value = "{{fecha_emision}}" },
                    new() { Label = "Sello ANULADO", Value = "{{sello_anulado}}" },
                ]
            },
        ];

        public static List<PlaceholderGroup> GetPlaceholders(string tipoContrato, string tipoPlantilla, string moduloAplicacion)
        {
            if (string.Equals(tipoContrato, "Recibo", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(tipoPlantilla, "Recibo", StringComparison.OrdinalIgnoreCase))
                return ReciboPlaceholders;

            return (tipoPlantilla, moduloAplicacion) switch
            {
                ("Contrato", "Prestamos") => ContractPlaceholders,
                _ => ContractPlaceholders,
            };
        }
    }
}
