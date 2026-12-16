using Domain.Models.Dto.Response.Compra;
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
    public class CompraController : ControllerBase
    {
        private readonly ICompraService _compraService;

        public CompraController(ICompraService compraService)
        {
            _compraService = compraService;
        }

        // GET: api/compra/numero-documento
        [HttpGet("numero-documento")]
        [SwaggerOperation(
            Summary = "Obtener número de documento de compra",
            Description = "Genera y retorna el siguiente número de documento disponible para registrar una compra."
        )]
        [SwaggerResponse(200, "Número de documento obtenido correctamente")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<ActionResult> ObtenerNumeroDocumento()
        {
            var response = await _compraService.ObtenerNumeroDocumentoAsync();
            return Ok(response);
        }

        // GET: api/compra/paginacion
        [HttpGet("paginacion")]
        [SwaggerOperation(
            Summary = "Historial de compras con paginación",
            Description = "Lista las compras de la más reciente a la más antigua. Filtra por número de documento o proveedor " +
                          "(nombres, apellidos o cédula) y, opcionalmente, por rango de fechas (desde/hasta, formato yyyy-MM-dd; 'hasta' incluye el día completo)."
        )]
        [SwaggerResponse(200, "Página del historial obtenida correctamente (puede venir vacía)")]
        [SwaggerResponse(400, "Rango de fechas inválido")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<ActionResult<ApiResponse<Paginacion<CompraHistorialResponse>>>> ListarComprasPaginacion(int pageNumber = 1, int pageSize = 10, string filtro = "", DateOnly? desde = null, DateOnly? hasta = null)
        {
            var response = await _compraService.ListarComprasPaginacionAsync(pageNumber, pageSize, filtro, desde, hasta);
            return response.IsSuccess ? Ok(response) : BadRequest(response);
        }

        // GET: api/compra/{numeroDocumento}
        [HttpGet("{numeroDocumento}")]
        [SwaggerOperation(
            Summary = "Obtener compra por número de documento",
            Description = "Obtiene la información de una compra registrada utilizando su número de documento."
        )]
        [SwaggerResponse(200, "Compra encontrada")]
        [SwaggerResponse(404, "Compra no encontrada")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<ActionResult<CompraResponse>> ObtenerCompra(string numeroDocumento)
        {
            var compra = await _compraService.ObtenerCompraAsync(numeroDocumento);
            return compra.IsSuccess ? Ok(compra) : NotFound(compra);
        }

        // GET: api/compra/detalles/{idCompra}
        [HttpGet("detalles/{idCompra}")]
        [SwaggerOperation(
            Summary = "Obtener detalles de compra",
            Description = "Obtiene la lista de productos incluidos en una compra específica."
        )]
        [SwaggerResponse(200, "Detalles de compra obtenidos correctamente")]
        [SwaggerResponse(404, "Compra no encontrada")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<ActionResult<List<DetalleCompras>>> ObtenerDetallesCompra(int idCompra)
        {
            var detalles = await _compraService.ObtenerDetallesCompraAsync(idCompra);
            return detalles.IsSuccess ? Ok(detalles) : NotFound(detalles);
        }

        // POST: api/compra
        [HttpPost]
        [SwaggerOperation(
            Summary = "Registrar compra",
            Description = "Registra una nueva compra en el sistema junto con sus detalles."
        )]
        [SwaggerResponse(200, "Compra registrada correctamente")]
        [SwaggerResponse(400, "Error en los datos enviados")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<IActionResult> RegistrarCompra([FromBody] Compras compraDto)
        {
            var response = await _compraService.RegistrarCompraAsync(compraDto);
            if (!response.IsSuccess)
                return BadRequest(response);

            return Ok(response);
        }
    }
}
