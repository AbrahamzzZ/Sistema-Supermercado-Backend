using APIRestSistemaVentas.Controllers;
using Domain.Models.Dto.Response.Venta;
using Infrastructure.Repository.InterfacesServices;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Utilities.Shared;

namespace UnitTests.Controller;

[TestClass]
public class TestVentaController
{
    private Mock<IVentaService> _mockService;
    private VentaController _controller;

    [TestInitialize]
    public void Setup()
    {
        _mockService = new Mock<IVentaService>();
        _controller = new VentaController(_mockService.Object);
    }


    [TestMethod]
    public async Task ObtenerVenta_DebeRetornarOk_ConVenta()
    {
        var response = new ApiResponse<VentaResponse> { IsSuccess = true, Message = "OK", Data = new VentaResponse { Numero_Documento = "VEN-0001", Monto_Total = 100, Id_Cliente = 1 } };

        _mockService.Setup(s => s.ObtenerVentaAsync("VEN-0001"))
                    .ReturnsAsync(response);

        var actionResult = await _controller.ObtenerVenta("VEN-0001");
        var okResult = actionResult.Result as OkObjectResult;

        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);
        Assert.AreEqual(response, okResult.Value);
    }

    [TestMethod]
    public async Task ObtenerVenta_DebeRetornarNoEncontrado_SiNoExiste()
    {
        var response = new ApiResponse<VentaResponse> { IsSuccess = false, Message = Mensajes.MESSAGE_QUERY_EMPTY };
        _mockService.Setup(s => s.ObtenerVentaAsync("99999")).ReturnsAsync(response);

        var actionResult = await _controller.ObtenerVenta("99999");
        var notFound = actionResult.Result as NotFoundObjectResult;

        Assert.IsNotNull(notFound);
        Assert.AreEqual(404, notFound.StatusCode);
        Assert.AreEqual(response, notFound.Value);
    }

    [TestMethod]
    public async Task ObtenerDetallesVenta_DebeRetornarNoEncontrado_SiNoHayDetalles()
    {
        _mockService.Setup(s => s.ObtenerDetallesVentaAsync(99))
                    .ReturnsAsync(new ApiResponse<List<DetalleVentaReponse>> { IsSuccess = false, Message = Mensajes.MESSAGE_QUERY_EMPTY });

        var actionResult = await _controller.ObtenerDetallesVenta(99);

        Assert.IsInstanceOfType(actionResult.Result, typeof(NotFoundObjectResult));
    }

    [TestMethod]
    public async Task ObtenerDetallesVenta_DebeRetornarOk_ConDetalles()
    {
        var response = new ApiResponse<List<DetalleVentaReponse>>
        {
            IsSuccess = true,
            Message = "OK",
            Data = new List<DetalleVentaReponse> { new DetalleVentaReponse { Id_Producto = 1, Cantidad = 2, Precio_Venta = 10 } }
        };

        _mockService.Setup(s => s.ObtenerDetallesVentaAsync(1))
                    .ReturnsAsync(response);

        var actionResult = await _controller.ObtenerDetallesVenta(1);
        var okResult = actionResult.Result as OkObjectResult;

        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);
        Assert.AreEqual(response, okResult.Value);
    }

    [TestMethod]
    public async Task RegistrarVenta_DebeRetornarOk_CuandoTieneExito()
    {
        var ventaDto = new Ventas { Id_Sucursal = 1, Id_Cliente = 1, Tipo_Documento = "Boleta", Monto_Pago = 200 };
        var response = new ApiResponse<VentaRegistradaResponse>
        {
            IsSuccess = true,
            Message = "Venta registrada correctamente",
            Data = new VentaRegistradaResponse { Numero_Documento = "00002", Monto_Total = 180, Descuento = 20, Monto_Pago = 200, Monto_Cambio = 20 }
        };

        _mockService.Setup(s => s.RegistrarVentaAsync(ventaDto))
                    .ReturnsAsync(response);

        var actionResult = await _controller.RegistrarVenta(ventaDto);
        var okResult = actionResult as OkObjectResult;

        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);
        Assert.AreEqual(response, okResult.Value);
    }

    [TestMethod]
    public async Task RegistrarVenta_DebeRetornarSolicitudIncorrecta_CuandoFalla()
    {
        var ventaDto = new Ventas { Id_Sucursal = 1, Id_Cliente = 1, Tipo_Documento = "Boleta", Monto_Pago = 300 };
        var response = new ApiResponse<VentaRegistradaResponse> { IsSuccess = false, Message = "Stock insuficiente: Leche (disponible 1, solicitado 3)" };

        _mockService.Setup(s => s.RegistrarVentaAsync(ventaDto))
                    .ReturnsAsync(response);

        var actionResult = await _controller.RegistrarVenta(ventaDto);
        var badResult = actionResult as BadRequestObjectResult;

        Assert.IsNotNull(badResult);
        Assert.AreEqual(400, badResult.StatusCode);
        Assert.AreEqual(response, badResult.Value);
    }

    [TestMethod]
    public async Task ListarVentasPaginacion_DebeRetornarOk()
    {
        var response = new ApiResponse<Paginacion<VentaHistorialResponse>> { IsSuccess = true, Message = "OK", Data = new Paginacion<VentaHistorialResponse>() };
        _mockService.Setup(s => s.ListarVentasPaginacionAsync(2, 20, "abc", null, null)).ReturnsAsync(response);

        var actionResult = await _controller.ListarVentasPaginacion(2, 20, "abc");
        var okResult = actionResult.Result as OkObjectResult;

        Assert.IsNotNull(okResult);
        Assert.AreEqual(response, okResult.Value);
    }

    [TestMethod]
    public async Task ListarVentasPaginacion_RangoInvalidoDebeRetornarBadRequest()
    {
        var response = new ApiResponse<Paginacion<VentaHistorialResponse>> { IsSuccess = false, Message = Mensajes.MESSAGE_RANGO_FECHAS_INVALIDO };
        var desde = new DateOnly(2026, 12, 15);
        var hasta = new DateOnly(2026, 12, 1);
        _mockService.Setup(s => s.ListarVentasPaginacionAsync(1, 10, "", desde, hasta)).ReturnsAsync(response);

        var actionResult = await _controller.ListarVentasPaginacion(1, 10, "", desde, hasta);

        Assert.IsInstanceOfType(actionResult.Result, typeof(BadRequestObjectResult));
    }
}
