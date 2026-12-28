namespace Domain.Models.Dto.Response.Producto
{
    public class ProductoStockResponse
    {
        public int Id_Producto { get; set; }
        public int Stock { get; set; }
        public decimal Precio_Compra { get; set; }
        public decimal Precio_Venta { get; set; }
    }
}
