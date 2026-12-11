using Domain.Models.Dto;
using Utilities.Shared;

namespace Infrastructure.Repository.InterfacesServices
{
    public interface IPaisesService
    {
        Task<ApiResponse<List<PaisesDto>>> ObtenerListadoPaisesAsync();
    }
}
