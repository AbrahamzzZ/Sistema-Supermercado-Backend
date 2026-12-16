using Domain.Models.Dto.Response.Compra;
using Utilities.Shared;

namespace Infrastructure.Repository.InterfacesRepository
{
    public interface ICompraRepository
    {
        Task<string> ObtenerNumeroDocumentoAsync();
        Task<Paginacion<CompraHistorialResponse>> ListarComprasPaginacionAsync(int pageNumber, int pageSize, string filtro, DateOnly? desde, DateOnly? hasta);
        Task<CompraResponse?> ObtenerCompraAsync(string numeroDocumento);
        Task<List<DetalleCompraReponse>> ObtenerDetallesCompraAsync(int idCompra);
        Task<bool> RegistrarCompraAsync(Compras compraDto);
    }
}
