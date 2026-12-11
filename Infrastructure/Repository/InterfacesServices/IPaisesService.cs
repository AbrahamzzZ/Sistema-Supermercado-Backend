using Domain.Models.Dto.Response.Pais;
using Utilities.Shared;

namespace Infrastructure.Repository.InterfacesServices
{
    public interface IPaisesService
    {
        Task<ApiResponse<List<PaisResponse>>> ListarPaisesAsync(CancellationToken cancellationToken = default);
    }
}
