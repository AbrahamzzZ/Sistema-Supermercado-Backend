using APIRestSistemaVentas.Controllers;
using Domain.Models.Dto.Response.Compra;
using Infrastructure.Repository.InterfacesServices;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Utilities.Shared;

namespace UnitTests.Controller;

[TestClass]
public class TestCompraController
{
    private Mock<ICompraService> _mockService;
    private CompraController _controller;

    [TestInitialize]
    public void Setup()
    {
        _mockService = new Mock<ICompraService>();
        _controller = new CompraController(_mockService.Object);
    }

    [TestMethod]
    public async Task ObtenerNumeroDocumento_DebeRetornarOk()
    {
        var response = new ApiResponse<string> { IsSuccess = true, Message = "OK", Data = "VEN-0001" };

        _mockService.Setup(s => s.ObtenerNumeroDocumentoAsync())
                    .ReturnsAsync(response);

        var actionResult = await _controller.ObtenerNumeroDocumento();
        var okResult = actionResult as OkObjectResult;

        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);
        Assert.AreEqual(response, okResult.Value);
    }

    [TestMethod]
    public async Task ObtenerCompra_DebeRetornarOk_ConCompra()
    {
        var response = new ApiResponse<CompraResponse> { IsSuccess = true, Message = "OK", Data = new CompraResponse { Numero_Documento = "VEN-0001", Monto_Total = 100, Id_Proveedor = 1 } };

        _mockService.Setup(s => s.ObtenerCompraAsync("VEN-0001"))
                    .ReturnsAsync(response);

        var actionResult = await _controller.ObtenerCompra("VEN-0001");
        var okResult = actionResult.Result as OkObjectResult;

        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);
        Assert.AreEqual(response, okResult.Value);
    }

    [TestMethod]
    public async Task ObtenerCompra_DebeRetornarNoEncontrado_SiNoExiste()
    {
        var response = new ApiResponse<CompraResponse> { IsSuccess = false, Message = Mensajes.MESSAGE_QUERY_EMPTY };
        _mockService.Setup(s => s.ObtenerCompraAsync("99999")).ReturnsAsync(response);

        var actionResult = await _controller.ObtenerCompra("99999");
        var notFound = actionResult.Result as NotFoundObjectResult;

        Assert.IsNotNull(notFound);
        Assert.AreEqual(404, notFound.StatusCode);
        Assert.AreEqual(response, notFound.Value);
    }

    [TestMethod]
    public async Task ObtenerDetallesCompra_DebeRetornarNoEncontrado_SiNoHayDetalles()
    {
        _mockService.Setup(s => s.ObtenerDetallesCompraAsync(99))
                    .ReturnsAsync(new ApiResponse<List<DetalleCompraReponse>> { IsSuccess = false, Message = Mensajes.MESSAGE_QUERY_EMPTY });

        var actionResult = await _controller.ObtenerDetallesCompra(99);

        Assert.IsInstanceOfType(actionResult.Result, typeof(NotFoundObjectResult));
    }

    [TestMethod]
    public async Task ObtenerDetallesCompra_DebeRetornarOk_ConDetalles()
    {
        var response = new ApiResponse<List<DetalleCompraReponse>>
        {
            IsSuccess = true,
            Message = "OK",
            Data = new List<DetalleCompraReponse> { new DetalleCompraReponse { Id_Producto = 1, Cantidad = 2, Precio_Venta = 10 } }
        };

        _mockService.Setup(s => s.ObtenerDetallesCompraAsync(1))
                    .ReturnsAsync(response);

        var actionResult = await _controller.ObtenerDetallesCompra(1);
        var okResult = actionResult.Result as OkObjectResult;

        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);
        Assert.AreEqual(response, okResult.Value);
    }

    [TestMethod]
    public async Task RegistrarCompra_DebeRetornarOk_CuandoTieneExito()
    {
        var compraDto = new Compras { Numero_Documento = "VEN-0002", Monto_Total = 200 };
        var response = new ApiResponse<object> { IsSuccess = true, Message = "Compra registrada correctamente" };

        _mockService.Setup(s => s.RegistrarCompraAsync(compraDto))
                    .ReturnsAsync(response);

        var actionResult = await _controller.RegistrarCompra(compraDto);
        var okResult = actionResult as OkObjectResult;

        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);
        Assert.AreEqual(response, okResult.Value);
    }

    [TestMethod]
    public async Task RegistrarCompra_DebeRetornarSolicitudIncorrecta_CuandoFalla()
    {
        var compraDto = new Compras { Numero_Documento = "VEN-0003", Monto_Total = 300 };
        var response = new ApiResponse<object> { IsSuccess = false, Message = "Error al registrar compra" };

        _mockService.Setup(s => s.RegistrarCompraAsync(compraDto))
                    .ReturnsAsync(response);

        var actionResult = await _controller.RegistrarCompra(compraDto);
        var badResult = actionResult as BadRequestObjectResult;

        Assert.IsNotNull(badResult);
        Assert.AreEqual(400, badResult.StatusCode);
        Assert.AreEqual(response, badResult.Value);
    }

    [TestMethod]
    public async Task ListarComprasPaginacion_DebeRetornarOk()
    {
        var response = new ApiResponse<Paginacion<CompraHistorialResponse>> { IsSuccess = true, Message = "OK", Data = new Paginacion<CompraHistorialResponse>() };
        _mockService.Setup(s => s.ListarComprasPaginacionAsync(2, 20, "abc", null, null)).ReturnsAsync(response);

        var actionResult = await _controller.ListarComprasPaginacion(2, 20, "abc");
        var okResult = actionResult.Result as OkObjectResult;

        Assert.IsNotNull(okResult);
        Assert.AreEqual(response, okResult.Value);
    }

    [TestMethod]
    public async Task ListarComprasPaginacion_RangoInvalidoDebeRetornarBadRequest()
    {
        var response = new ApiResponse<Paginacion<CompraHistorialResponse>> { IsSuccess = false, Message = Mensajes.MESSAGE_RANGO_FECHAS_INVALIDO };
        var desde = new DateOnly(2026, 12, 15);
        var hasta = new DateOnly(2026, 12, 1);
        _mockService.Setup(s => s.ListarComprasPaginacionAsync(1, 10, "", desde, hasta)).ReturnsAsync(response);

        var actionResult = await _controller.ListarComprasPaginacion(1, 10, "", desde, hasta);

        Assert.IsInstanceOfType(actionResult.Result, typeof(BadRequestObjectResult));
    }
}
