using System.Net.Http.Json;
using System.Text.Json;
using Domain.Models.Dto.Response.Pais;
using Infrastructure.Repository.InterfacesServices;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Utilities.Shared;

namespace Infrastructure.Services
{
    public class PaisesService : IPaisesService
    {
        private const string ClaveCache = "paises:listado";
        private const string Operacion = "Listar Países";
        private const int HorasCachePorDefecto = 24;
        private const string Endpoint = "countries?fields=name,alpha2Code,flags,translations";

        private readonly HttpClient _httpClient;
        private readonly IMemoryCache _cache;
        private readonly IAuditoriaService _auditoriaService;
        private readonly TimeSpan _duracionCache;

        public PaisesService(HttpClient httpClient, IMemoryCache cache, IAuditoriaService auditoriaService, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _cache = cache;
            _auditoriaService = auditoriaService;
            var horas = configuration.GetValue<int?>("PaisesApi:CacheHoras") ?? HorasCachePorDefecto;
            _duracionCache = TimeSpan.FromHours(Math.Max(0, horas));
        }

        public async Task<ApiResponse<List<PaisResponse>>> ListarPaisesAsync(CancellationToken cancellationToken = default)
        {
            if (_cache.TryGetValue(ClaveCache, out List<PaisResponse>? enCache) && enCache != null)
            {
                return new ApiResponse<List<PaisResponse>> { IsSuccess = true, Message = Mensajes.MESSAGE_QUERY, Data = enCache };
            }

            try
            {
                var paisesApi = await _httpClient.GetFromJsonAsync<List<PaisApi>>(Endpoint, cancellationToken);

                var paises = (paisesApi ?? new List<PaisApi>())
                    .Where(p => !string.IsNullOrWhiteSpace(p.Alpha2Code))
                    .Select(p => new PaisResponse
                    {
                        Nombre = string.IsNullOrWhiteSpace(p.Translations?.Es) ? p.Name : p.Translations.Es,
                        Codigo = p.Alpha2Code,
                        ImagenUrl = p.Flags?.Svg ?? p.Flags?.Png
                    })
                    .Where(p => !string.IsNullOrWhiteSpace(p.Nombre))
                    .OrderBy(p => p.Nombre)
                    .ToList();

                if (paises.Count == 0)
                {
                    await _auditoriaService.RegistrarFalloAsync(Operacion, "La API de países no devolvió registros");

                    return new ApiResponse<List<PaisResponse>> { IsSuccess = false, Message = Mensajes.MESSAGE_PAISES_NO_DISPONIBLE };
                }

                // Solo se guarda en caché una respuesta válida; si la API falla, el siguiente intento vuelve a consultarla
                _cache.Set(ClaveCache, paises, _duracionCache);

                await _auditoriaService.RegistrarExitoAsync(Operacion, $"Se obtuvieron {paises.Count} países desde la API externa");

                return new ApiResponse<List<PaisResponse>> { IsSuccess = true, Message = Mensajes.MESSAGE_QUERY, Data = paises };
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                await _auditoriaService.RegistrarErrorAsync(Operacion, ex);

                return new ApiResponse<List<PaisResponse>> { IsSuccess = false, Message = Mensajes.MESSAGE_PAISES_NO_DISPONIBLE };
            }
            catch (Exception ex)
            {
                await _auditoriaService.RegistrarErrorAsync(Operacion, ex);
                throw;
            }
        }

        private sealed class PaisApi
        {
            public string? Name { get; set; }
            public string? Alpha2Code { get; set; }
            public BanderaApi? Flags { get; set; }
            public TraduccionesApi? Translations { get; set; }
        }

        private sealed class BanderaApi
        {
            public string? Png { get; set; }
            public string? Svg { get; set; }
        }

        private sealed class TraduccionesApi
        {
            public string? Es { get; set; }
        }
    }
}
