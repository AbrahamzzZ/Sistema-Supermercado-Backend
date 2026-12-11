using APIRestSistemaVentas.Controllers;
using Domain.Models.Dto.Response.Pais;
using Infrastructure.Repository.InterfacesServices;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Utilities.Shared;

namespace UnitTests.Controller;

[TestClass]
public class TestPaisesController
{
    private Mock<IPaisesService> _mockService = null!;
    private PaisesController _controller = null!;

    [TestInitialize]
    public void Setup()
    {
        _mockService = new Mock<IPaisesService>();
        _controller = new PaisesController(_mockService.Object);
    }

    [TestMethod]
    public async Task ListarPaises_CuandoHayDatos_DeberiaRetornarOk()
    {
        var data = new List<PaisResponse> { new PaisResponse { Nombre = "Ecuador", Codigo = "EC" } };
        _mockService.Setup(s => s.ListarPaisesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApiResponse<List<PaisResponse>> { IsSuccess = true, Data = data });

        var result = await _controller.ListarPaises(CancellationToken.None);

        var okResult = result.Result as OkObjectResult;
        Assert.IsNotNull(okResult);
        var response = okResult.Value as ApiResponse<List<PaisResponse>>;
        Assert.IsTrue(response!.IsSuccess);
        Assert.AreEqual("EC", response.Data![0].Codigo);
    }

    [TestMethod]
    public async Task ListarPaises_CuandoLaApiExternaFalla_DeberiaRetornar503()
    {
        _mockService.Setup(s => s.ListarPaisesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApiResponse<List<PaisResponse>> { IsSuccess = false, Message = Mensajes.MESSAGE_PAISES_NO_DISPONIBLE });

        var result = await _controller.ListarPaises(CancellationToken.None);

        var objectResult = result.Result as ObjectResult;
        Assert.IsNotNull(objectResult);
        Assert.AreEqual(503, objectResult.StatusCode);
    }
}
