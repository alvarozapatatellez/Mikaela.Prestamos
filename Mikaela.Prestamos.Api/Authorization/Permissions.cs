namespace Mikaela.Prestamos.Api.Authorization
{
    public static class Permissions
    {
        public const string Clientes_Read = "Clientes.Read";
        public const string Clientes_Create = "Clientes.Create";
        public const string Clientes_Update = "Clientes.Update";
        public const string Clientes_Delete = "Clientes.Delete";

        public const string Solicitudes_Read = "Solicitudes.Read";
        public const string Solicitudes_Create = "Solicitudes.Create";
        public const string Solicitudes_Update = "Solicitudes.Update";
        public const string Solicitudes_Approve = "Solicitudes.Approve";
        public const string Solicitudes_Reject = "Solicitudes.Reject";

        public const string Prestamos_Read = "Prestamos.Read";
        public const string Pagos_Register = "Pagos.Register";
        public const string Pagos_Read = "Pagos.Read";

        public const string Cobranza_Read = "Cobranza.Read";
        public const string Cobranza_Manage = "Cobranza.Manage";
        public const string Rutas_Manage = "Rutas.Manage";
        public const string Gestores_Manage = "Gestores.Manage";
    }
}