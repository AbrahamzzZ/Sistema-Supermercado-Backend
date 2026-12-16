using Domain.Models;
using Domain.Models.Dto.Response.Compra;
using FluentValidation;
using FluentValidation.Results;
using Infrastructure.Repository.InterfacesBusiness;
using Infrastructure.Repository.InterfacesRepository;
using Infrastructure.Repository.InterfacesServices;
using Infrastructure.Services;
using Moq;
using Utilities.Shared;

namespace UnitTests.Services;

[TestClass]
public class TestCompraService
{
    private Mock<ICompraRepository> _mockRepository;
    private Mock<IValidator<Compras>> _mockValidator;
    private Mock<IAuditoriaService> _mockAuditoria;
    private Mock<ICurrentUser> _mockCurrentUser;
    private CompraService _service;

    [TestInitialize]
    public void Setup()
    {
        _mockRepository = new Mock<ICompraRepository>();
        _mockValidator = new Mock<IValidator<Compras>>();
        _mockAuditoria = new Mock<IAuditoriaService>();
        _mockCurrentUser = new Mock<ICurrentUser>();
        _mockCurrentUser.Setup(u => u.GetUserId()).Returns(7);
        _service = new CompraService(
            _mockRepository.Object,
            _mockValidator.Object,
            _mockAuditoria.Object,
            _mockCurrentUser.Object);
    }

    [TestMethod]
    public async Task RegistrarCompraAsync_DebeUsarElUsuarioDelTokenYNoElDelCuerpo()
    {
        var compra = new Compras { Id_Usuario = 99, Id_Sucursal = 1, Id_Proveedor = 1, Id_Transportista = 1, Tipo_Documento = "Factura", Numero_Documento = "00001", Monto_Total = 10 };
        _mockValidator.Setup(v => v.ValidateAsync(It.IsAny<Compras>(), default)).ReturnsAsync(new ValidationResult());
        _mockRepository.Setup(r => r.RegistrarCompraAsync(It.IsAny<Compras>())).ReturnsAsync(true);

        await _service.RegistrarCompraAsync(compra);

        _mockRepository.Verify(r => r.RegistrarCompraAsync(It.Is<Compras>(c => c.Id_Usuario == 7)), Times.Once);
    }

    [TestMethod]
    public async Task ObtenerNumeroDocumentoAsync_DebeRetornarNumero()
    {
        var numeroEsperado = "COMP-001";
        _mockRepository.Setup(r => r.ObtenerNumeroDocumentoAsync()).ReturnsAsync(numeroEsperado);
        var result = await _service.ObtenerNumeroDocumentoAsync();

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(numeroEsperado, result.Data);
        Assert.AreEqual("Número de documento generado correctamente.", result.Message);
    }

    [TestMethod]
    public async Task ObtenerCompraAsync_SiNoExisteDebeRetornarNoEncontrado()
    {
        _mockRepository.Setup(r => r.ObtenerCompraAsync("COMP-002")).ReturnsAsync((CompraResponse)null);
        var result = await _service.ObtenerCompraAsync("COMP-002");

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_QUERY_EMPTY, result.Message);
    }

    [TestMethod]
    public async Task ObtenerCompraAsync_SiExisteDebeRetornarCompra()
    {
        var compra = new CompraResponse { Id_Compra = 1, Numero_Documento = "COMP-003" };
        _mockRepository.Setup(r => r.ObtenerCompraAsync("COMP-003")).ReturnsAsync(compra);
        var result = await _service.ObtenerCompraAsync("COMP-003");

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(compra, result.Data);
    }

    [TestMethod]
    public async Task RegistrarCompraAsync_SiSolicitudEsNulaDebeRetornarError()
    {
        var result = await _service.RegistrarCompraAsync(null);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_NULL, result.Message);
    }

    [TestMethod]
    public async Task RegistrarCompraAsync_SiCamposSonInvalidosDebeRetornarError()
    {
        var compra = new Compras { Id_Usuario = 0, Id_Proveedor = 0, Id_Transportista = 0, Tipo_Documento = "", Numero_Documento = "", Monto_Total = 0, Detalles = null };
        _mockValidator.Setup(v => v.ValidateAsync(It.IsAny<Compras>(), default)).ReturnsAsync(new ValidationResult(new List<ValidationFailure>{ new ValidationFailure("Tipo Documento", Mensajes.MESSAGE_EMPTY) }));
        var result = await _service.RegistrarCompraAsync(compra);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_EMPTY, result.Message);
    }

    [TestMethod]
    public async Task RegistrarCompraAsync_SiTipoDocumentoEsInvalidoDebeRetornarError()
    {
        var compra = new Compras { Id_Usuario = 1, Id_Proveedor = 1, Id_Transportista = 1, Tipo_Documento = "COMP123", Numero_Documento = "001", Monto_Total = 100, Detalles = new List<DetalleCompras> { new DetalleCompras() } };
        _mockValidator.Setup(v => v.ValidateAsync(It.IsAny<Compras>(), default)).ReturnsAsync(new ValidationResult(new List<ValidationFailure> { new ValidationFailure("Tipo Documento", "El tipo de documento solo pueden contener letras.") }));
        var result = await _service.RegistrarCompraAsync(compra);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("El tipo de documento solo pueden contener letras.", result.Message);
    }

    [TestMethod]
    public async Task RegistrarCompraAsync_SiCompraEsValidaDebeRegistrar()
    {
        var compra = new Compras { Id_Usuario = 1, Id_Proveedor = 1, Id_Transportista = 1, Tipo_Documento = "Factura", Numero_Documento = "001", Monto_Total = 500, Detalles = new List<DetalleCompras> { new DetalleCompras() } };
        _mockValidator.Setup(v => v.ValidateAsync(It.IsAny<Compras>(), default)).ReturnsAsync(new ValidationResult());
        _mockRepository.Setup(r => r.RegistrarCompraAsync(compra)).ReturnsAsync(true);
        var result = await _service.RegistrarCompraAsync(compra);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_REGISTER, result.Message);
    }

    [TestMethod]
    public async Task ObtenerCompra_DebePropagarExcepcion_YRegistrarError()
    {
        var excepcion = new InvalidOperationException("Error de repositorio");
        _mockRepository.Setup(r => r.ObtenerCompraAsync("COMP-500")).ThrowsAsync(excepcion);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => _service.ObtenerCompraAsync("COMP-500"));

        _mockAuditoria.Verify(a => a.RegistrarErrorAsync("Obtener Compra", excepcion), Times.Once);
    }

    [TestMethod]
    public async Task ListarComprasPaginacionAsync_DebeRetornarLaPagina()
    {
        var pagina = new Paginacion<CompraHistorialResponse> { Items = [new CompraHistorialResponse { Id_Compra = 1, Numero_Documento = "00001", Monto_Total = 25 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };
        var desde = new DateOnly(2026, 12, 1);
        var hasta = new DateOnly(2026, 12, 15);
        _mockRepository.Setup(r => r.ListarComprasPaginacionAsync(1, 10, "ana", desde, hasta)).ReturnsAsync(pagina);

        var result = await _service.ListarComprasPaginacionAsync(1, 10, "ana", desde, hasta);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_QUERY, result.Message);
        Assert.AreSame(pagina, result.Data);
    }

    [TestMethod]
    public async Task ListarComprasPaginacionAsync_SinResultadosDebeRetornarPaginaVaciaSinError()
    {
        _mockRepository.Setup(r => r.ListarComprasPaginacionAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), null, null))
            .ReturnsAsync(new Paginacion<CompraHistorialResponse> { PageNumber = 1, PageSize = 10 });

        var result = await _service.ListarComprasPaginacionAsync(1, 10, "inexistente");

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_QUERY_EMPTY, result.Message);
        Assert.AreEqual(0, result.Data!.Items.Count);
        _mockAuditoria.Verify(a => a.RegistrarFalloAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public async Task ListarComprasPaginacionAsync_SiDesdeEsPosteriorAHastaDebeRetornarError()
    {
        var result = await _service.ListarComprasPaginacionAsync(1, 10, "", new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 1));

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_RANGO_FECHAS_INVALIDO, result.Message);
        _mockRepository.Verify(r => r.ListarComprasPaginacionAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>()), Times.Never);
    }

    [TestMethod]
    public async Task ListarComprasPaginacionAsync_DebeNormalizarPaginaYTamanio()
    {
        _mockRepository.Setup(r => r.ListarComprasPaginacionAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), null, null))
            .ReturnsAsync(new Paginacion<CompraHistorialResponse>());

        await _service.ListarComprasPaginacionAsync(0, 5000, null!);

        _mockRepository.Verify(r => r.ListarComprasPaginacionAsync(1, 100, "", null, null), Times.Once);
    }
}
