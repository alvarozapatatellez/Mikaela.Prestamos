namespace Mikaela.Prestamos.Api.Authorization
{
    public static class Permissions
    {
        public const string Clientes_Read = "Clientes.Read";
        public const string Clientes_ReadAll = "Clientes.ReadAll";
        public const string Clientes_Create = "Clientes.Create";
        public const string Clientes_Update = "Clientes.Update";
        public const string Clientes_Delete = "Clientes.Delete";
        public const string Clientes_Assign = "Clientes.Assign";

        public const string Solicitudes_Read = "Solicitudes.Read";
        public const string Solicitudes_ReadAll = "Solicitudes.ReadAll";
        public const string Solicitudes_Create = "Solicitudes.Create";
        public const string Solicitudes_Update = "Solicitudes.Update";
        public const string Solicitudes_Approve = "Solicitudes.Approve";
        public const string Solicitudes_Reject = "Solicitudes.Reject";
        public const string Solicitudes_Assign = "Solicitudes.Assign";

        public const string Prestamos_Read = "Prestamos.Read";
        public const string Prestamos_ReadAll = "Prestamos.ReadAll";
        public const string Prestamos_Assign = "Prestamos.Assign";

        public const string Pagos_Read = "Pagos.Read";
        public const string Pagos_ReadAll = "Pagos.ReadAll";
        public const string Pagos_Register = "Pagos.Register";

        public const string Cobranza_Read = "Cobranza.Read";
        public const string Cobranza_ReadAll = "Cobranza.ReadAll";
        public const string Cobranza_Manage = "Cobranza.Manage";
        public const string Cobranza_Assign = "Cobranza.Assign";

        public const string Gestores_Read = "Gestores.Read";
        public const string Gestores_ReadAll = "Gestores.ReadAll";
        public const string Gestores_Manage = "Gestores.Manage";
        public const string Gestores_Assign = "Gestores.Assign";

        public const string Rutas_Read = "Rutas.Read";
        public const string Rutas_ReadAll = "Rutas.ReadAll";
        public const string Rutas_Manage = "Rutas.Manage";
        public const string Rutas_Execute = "Rutas.Execute";
        public const string Rutas_Assign = "Rutas.Assign";
        public const string Rutas_GenerarCobro = "Rutas.GenerarCobro";

        public const string Actividades_Read = "Actividades.Read";
        public const string Actividades_Manage = "Actividades.Manage";

        public const string Visitas_Read = "Visitas.Read";
        public const string Visitas_ReadAll = "Visitas.ReadAll";
        public const string Visitas_ControlTower = "Visitas.ControlTower";
        public const string Visitas_MenuView = "Visitas.MenuView";

        public const string Supervisores_Read = "Supervisores.Read";
        public const string Supervisores_Manage = "Supervisores.Manage";

        public const string Parametros_Read = "Parametros.Read";
        public const string Parametros_Manage = "Parametros.Manage";

        public const string Consecutivos_Read = "Consecutivos.Read";
        public const string Consecutivos_Manage = "Consecutivos.Manage";

        public const string Clasificaciones_Read = "ClasificacionesCliente.Read";
        public const string Clasificaciones_Manage = "ClasificacionesCliente.Manage";

        public const string TiposCambio_Read = "TiposCambio.Read";
        public const string TiposCambio_Manage = "TiposCambio.Manage";

        public const string Empresa_Read = "Empresa.Read";
        public const string Empresa_Manage = "Empresa.Manage";

        public const string Prestamos_Authorize = "Prestamos.Authorize";
        public const string Prestamos_Update = "Prestamos.Update";
        public const string Prestamos_Delete = "Prestamos.Delete";

        public const string Pagos_Manage = "Pagos.Manage";
        public const string Pagos_Delete = "Pagos.Delete";

        public const string Contratos_Read = "Contratos.Read";
        public const string Contratos_Create = "Contratos.Create";
        public const string Contratos_Update = "Contratos.Update";
        public const string Contratos_Delete = "Contratos.Delete";

        public const string Cartera_Import = "Cartera.Import";

        public const string PrestamosReportes_MenuView = "PrestamosReportes.MenuView";
        public const string PrestamosReportes_Read = "PrestamosReportes.Read";
        public const string PrestamosReportes_CarteraEstado = "PrestamosReportes.CarteraEstado";
        public const string PrestamosReportes_Mora = "PrestamosReportes.Mora";
        public const string PrestamosReportes_DesembolsosPagos = "PrestamosReportes.DesembolsosPagos";
        public const string PrestamosReportes_VencimientoClientes = "PrestamosReportes.VencimientoClientes";
        public const string PrestamosReportes_RankingGestores = "PrestamosReportes.RankingGestores";
        public const string PrestamosReportes_CarteraGestor = "PrestamosReportes.CarteraGestor";
        public const string PrestamosReportes_CobranzaDiaria = "PrestamosReportes.CobranzaDiaria";
        public const string PrestamosReportes_Export = "PrestamosReportes.Export";

        public const string Dashboard_MenuView = "Dashboard.MenuView";
        public const string Dashboard_Read = "Dashboard.Read";
        public const string Dashboard_Clientes = "Dashboard.Clientes";
        public const string Dashboard_Cartera = "Dashboard.Cartera";
        public const string Dashboard_Solicitudes = "Dashboard.Solicitudes";
        public const string Dashboard_Cobranza = "Dashboard.Cobranza";
        public const string Dashboard_Gestores = "Dashboard.Gestores";
    }
}