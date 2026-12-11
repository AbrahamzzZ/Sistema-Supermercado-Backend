using Domain.Models.Dto;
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

        [HttpGet]
        [SwaggerOperation(
            Summary = "Listar paises",
            Description = "Obtiene la lista completa de paises registrados en el sistema."
        )]
        [SwaggerResponse(200, "Lista de paises obtenida correctamente")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<ActionResult<ApiResponse<PaisesDto>>> ListarPaises()
        {
            var paises = await _paisesService.ObtenerListadoPaisesAsync();
            return Ok(paises);
        }
    }
}
