using Domain.Models.Dto.Response.Producto;
using Infrastructure.Repository.InterfacesServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Utilities.Shared;

namespace APIRestSistemaVentas.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ProductoStockController : ControllerBase
    {
        private readonly IProductoService _productoService;

        public ProductoStockController(IProductoService productoService)
        {
            _productoService = productoService;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<List<ProductoStockResponse>>>> ListarPorSucursal(
            [FromQuery] int idSucursal)
        {
            var response = await _productoService.ListarStockSucursalAsync(idSucursal);
            return response.IsSuccess ? Ok(response) : BadRequest(response);
        }
    }
}
