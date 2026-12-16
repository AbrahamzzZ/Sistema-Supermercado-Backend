using Domain.Models.Dto.Response.Venta;
using Utilities.Shared;

namespace Infrastructure.Repository.InterfacesRepository
{
    public interface IVentaRepository
    {
        Task<Paginacion<VentaHistorialResponse>> ListarVentasPaginacionAsync(int pageNumber, int pageSize, string filtro, DateOnly? desde, DateOnly? hasta);
        Task<VentaResponse?> ObtenerVentaAsync(string numeroDocumento);
        Task<List<DetalleVentaReponse>> ObtenerDetallesVentaAsync(int idCompra);
        Task<VentaRegistradaResponse> RegistrarVentaAsync(Ventas ventaDto, int idUsuario, decimal limiteConsumidorFinal);
    }
}
