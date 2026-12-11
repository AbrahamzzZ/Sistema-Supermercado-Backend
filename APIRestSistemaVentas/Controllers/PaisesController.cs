using Domain.Models.Dto.Response.Pais;
using Infrastructure.Repository.InterfacesServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Utilities.Shared;

namespace APIRestSistemaVentas.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class PaisesController : ControllerBase
    {
        private readonly IPaisesService _paisesService;

        public PaisesController(IPaisesService paisesService)
        {
            _paisesService = paisesService;
        }

        // GET: api/paises
        [HttpGet]
        [SwaggerOperation(
            Summary = "Listar países",
            Description = "Obtiene la lista de países (nombre en español, código ISO y bandera) desde la API externa de países."
        )]
        [SwaggerResponse(200, "Lista de países obtenida correctamente")]
        [SwaggerResponse(401, "No autorizado")]
        [SwaggerResponse(503, "El servicio externo de países no está disponible")]
        public async Task<ActionResult<ApiResponse<List<PaisResponse>>>> ListarPaises(CancellationToken cancellationToken)
        {
            var response = await _paisesService.ListarPaisesAsync(cancellationToken);
            return response.IsSuccess ? Ok(response) : StatusCode(StatusCodes.Status503ServiceUnavailable, response);
        }
    }
}
