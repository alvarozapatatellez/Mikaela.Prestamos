using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Helpers
{
    public static class ContratoInfoHelper
    {
        public static void SetEmpresaDefaults(ContratoModeloDto modelo)
        {
            modelo.EmpresaNombre = "MerakodeSoft";
            modelo.EmpresaSlogan = "Soluciones Financieras";
            modelo.Acreedor = new AcreedorContratoDto
            {
                Representante = "Representante Legal AL INSTANTE",
                Cedula = "000-000000-0000X",
                Domicilio = "Chinandega, Nicaragua",
            };
        }

        public static void SetClienteDefaults(ClienteContratoDto cliente, string? estadoCivil, string? direccion)
        {
            cliente.EstadoCivil = estadoCivil ?? "Soltero";
            cliente.ProfesionOficio = "Comerciante";
            cliente.Direccion = direccion ?? "Chinandega";
        }

        public static string GetCiudadDefault() => "Chinandega";
        public static string GetTipoCuotaDefault() => "Mensual";
        public static string GetProfesionDefault() => "Comerciante";
    }
}
