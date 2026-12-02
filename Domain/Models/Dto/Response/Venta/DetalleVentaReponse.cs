namespace Domain.Models.Dto.Response.Venta
{
    public class DetalleVentaReponse
    {
        public int Id_Producto { get; set; }
        public string? Productos { get; set; }
        public decimal Precio_Venta { get; set; }
        public int Cantidad { get; set; }
        public decimal SubTotal { get; set; }
        // Porcentaje de la oferta aplicada (el monto descontado de la venta está en VentaResponse.Descuento)
        public decimal Porcentaje_Descuento { get; set; }
    }
}
