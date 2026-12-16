using Domain.Models.Dto.Response.Venta;
using Utilities.Shared;

namespace Infrastructure.Repository.InterfacesServices
{
    public interface IVentaService
    {
        Task<ApiResponse<Paginacion<VentaHistorialResponse>>> ListarVentasPaginacionAsync(int pageNumber, int pageSize, string filtro = "", DateOnly? desde = null, DateOnly? hasta = null);
        Task<ApiResponse<VentaResponse>> ObtenerVentaAsync(string numeroDocumento);
        Task<ApiResponse<List<DetalleVentaReponse>>> ObtenerDetallesVentaAsync(int idCompra);
        Task<ApiResponse<VentaRegistradaResponse>> RegistrarVentaAsync(Ventas ventaDto);
    }
}
