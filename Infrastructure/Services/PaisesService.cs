using Domain.Models.Dto;
using Domain.Models.Dto.Response.Producto;
using Infrastructure.Repository.InterfacesServices;
using System.Net.Http.Json;
using Utilities.Shared;

namespace Infrastructure.Services
{
    public class PaisesService : IPaisesService
    {
        private readonly HttpClient _httpClient;
        public PaisesService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<ApiResponse<List<PaisesDto>>> ObtenerListadoPaisesAsync()
        {
            try
            {
                var paises = await _httpClient.GetFromJsonAsync<List<PaisesResponse>>("countries?fields=name,alpha2Code,flags,translations");
                
                if(paises == null || paises.Count == 0)
                {
                    return new ApiResponse<List<PaisesDto>> { IsSuccess = false, Message = "No se encontraron países." };
                }

                var paisesDto = paises.Where(p => !string.IsNullOrWhiteSpace(p.Alpha2Code)).Select(p => new PaisesDto
                {
                    Nombre = p.Translations?.Es ?? p.Name,
                    Codigo = p.Alpha2Code,
                    ImagenUrl = p.Flags?.Svg
                }).OrderBy(p => p.Nombre).ToList();

                return new ApiResponse<List<PaisesDto>> { IsSuccess = true, Message = "Paíse obtenidos correctamente.", Data = paisesDto };
            
            } catch (HttpRequestException)
            {
                return new ApiResponse<List<PaisesDto>> { IsSuccess = false, Message = "No fue posible conectar con el servicio de países." };
            } catch (Exception)
            {
                return new ApiResponse<List<PaisesDto>> { IsSuccess = false, Message = "Ocurrió un error al obtener los países." };
            }
        }
    }
}
