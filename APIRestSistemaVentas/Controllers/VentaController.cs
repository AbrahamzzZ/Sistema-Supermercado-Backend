using Domain.Models.Dto.Response.Venta;
using Infrastructure.Repository.InterfacesServices;
using Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Utilities.Shared;

namespace APIRestSistemaVentas.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class VentaController : ControllerBase
    {
        private readonly IVentaService _ventaService;

        public VentaController(IVentaService ventaService)
        {
            _ventaService = ventaService;
        }

        // GET: api/venta/paginacion
        [HttpGet("paginacion")]
        [SwaggerOperation(
            Summary = "Historial de ventas con paginación",
            Description = "Lista las ventas de la más reciente a la más antigua. Filtra por número de documento o cliente " +
                          "(nombres, apellidos o cédula) y, opcionalmente, por rango de fechas (desde/hasta, formato yyyy-MM-dd; 'hasta' incluye el día completo)."
        )]
        [SwaggerResponse(200, "Página del historial obtenida correctamente (puede venir vacía)")]
        [SwaggerResponse(400, "Rango de fechas inválido")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<ActionResult<ApiResponse<Paginacion<VentaHistorialResponse>>>> ListarVentasPaginacion(int pageNumber = 1, int pageSize = 10, string filtro = "", DateOnly? desde = null, DateOnly? hasta = null)
        {
            var response = await _ventaService.ListarVentasPaginacionAsync(pageNumber, pageSize, filtro, desde, hasta);
            return response.IsSuccess ? Ok(response) : BadRequest(response);
        }

        // GET: api/venta/{numeroDocumento}
        [HttpGet("{numeroDocumento}")]
        [SwaggerOperation(
            Summary = "Obtener venta por número de documento",
            Description = "Obtiene la información de una venta registrada utilizando su número de documento."
        )]
        [SwaggerResponse(200, "Venta encontrada")]
        [SwaggerResponse(404, "Venta no encontrada")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<ActionResult<VentaResponse>> ObtenerVenta(string numeroDocumento)
        {
            var venta = await _ventaService.ObtenerVentaAsync(numeroDocumento);
            return venta.IsSuccess ? Ok(venta) : NotFound(venta);
        }

        // GET: api/venta/detalles/{idVenta}
        [HttpGet("detalles/{idVenta}")]
        [SwaggerOperation(
            Summary = "Obtener detalles de venta",
            Description = "Obtiene la lista de productos incluidos en una venta específica."
        )]
        [SwaggerResponse(200, "Detalles de venta obtenidos correctamente")]
        [SwaggerResponse(404, "Venta no encontrada")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<ActionResult<List<DetalleVentas>>> ObtenerDetallesVenta(int idVenta)
        {
            var detalles = await _ventaService.ObtenerDetallesVentaAsync(idVenta);
            return detalles.IsSuccess ? Ok(detalles) : NotFound(detalles);
        }

        // POST: api/venta
        [HttpPost]
        [SwaggerOperation(
            Summary = "Registrar venta",
            Description = "Registra una nueva venta en el sistema junto con sus detalles."
        )]
        [SwaggerResponse(200, "Venta registrada correctamente")]
        [SwaggerResponse(400, "Error en los datos enviados")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<IActionResult> RegistrarVenta([FromBody] Ventas ventaDto)
        {
            var response = await _ventaService.RegistrarVentaAsync(ventaDto);
            if (!response.IsSuccess)
                return BadRequest(response);

            return Ok(response);
        }
    }
}
