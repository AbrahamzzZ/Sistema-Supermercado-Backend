namespace Domain.Models.Dto.Response.Venta
{
    public class VentaHistorialResponse
    {
        public int Id_Venta { get; set; }
        public string? Numero_Documento { get; set; }
        public string? Tipo_Documento { get; set; }
        public DateTime Fecha_Venta { get; set; }
        public string? Nombre_Cliente { get; set; }
        public string? Cedula_Cliente { get; set; }
        public string? Nombre_Sucursal { get; set; }
        public string? Nombre_Usuario { get; set; }
        public decimal Monto_Total { get; set; }
    }
}
