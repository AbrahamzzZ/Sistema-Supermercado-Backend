namespace Domain.Models.Dto.Response.Compra
{
    public class CompraHistorialResponse
    {
        public int Id_Compra { get; set; }
        public string? Numero_Documento { get; set; }
        public string? Tipo_Documento { get; set; }
        public DateTime Fecha_Compra { get; set; }
        public string? Nombre_Proveedor { get; set; }
        public string? Nombre_Transportista { get; set; }
        public string? Nombre_Sucursal { get; set; }
        public string? Nombre_Usuario { get; set; }
        public decimal Monto_Total { get; set; }
    }
}
