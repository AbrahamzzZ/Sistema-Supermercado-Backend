using Domain.Models;
using Domain.Models.Dto.Response.Producto;
using FluentValidation;
using FluentValidation.Results;
using Infrastructure.Repository.InterfacesRepository;
using Infrastructure.Repository.InterfacesBusiness;
using Infrastructure.Repository.InterfacesServices;
using Infrastructure.Services;
using Moq;
using Utilities.Shared;

namespace UnitTests.Services;

[TestClass]
public class TestProductoService
{
    private Mock<IProductoRepository> _mockRepository;
    private Mock<IValidator<Producto>> _mockValidator;
    private Mock<ICurrentUser> _mockCurrentUser;
    private Mock<IAuditoriaService> _mockAuditoria;
    private ProductoService _service;

    [TestInitialize]
    public void Setup()
    {
        _mockRepository = new Mock<IProductoRepository>();
        _mockValidator = new Mock<IValidator<Producto>>();
        _mockCurrentUser = new Mock<ICurrentUser>();
        _mockCurrentUser.Setup(user => user.GetUserId()).Returns(1);
        _mockAuditoria = new Mock<IAuditoriaService>();
        _service = new ProductoService(
            _mockRepository.Object,
            _mockValidator.Object,
            _mockCurrentUser.Object,
            _mockAuditoria.Object);
    }

    [TestMethod]
    public async Task ListarProductosAsync_DebeRetornarExito_CuandoExistenDatos()
    {
        var productos = new List<ProductoCategoriaResponse> { new ProductoCategoriaResponse { Id_Producto = 1, Nombre_Producto = "Producto A" } };
        _mockRepository.Setup(r => r.ListarProductosAsync()).ReturnsAsync(productos);
        var result = await _service.ListarProductosAsync();

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_QUERY, result.Message);
        Assert.AreEqual(1, result.Data.Count);
    }

    [TestMethod]
    public async Task ListarProductosAsync_DebeRetornarVacio_CuandoNoExistenDatos()
    {
        _mockRepository.Setup(r => r.ListarProductosAsync()).ReturnsAsync(new List<ProductoCategoriaResponse>());
        var result = await _service.ListarProductosAsync();

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_QUERY_EMPTY, result.Message);
    }

    [TestMethod]
    public async Task ListarStockSucursalAsync_DebeRetornarStockDeLaSucursal()
    {
        var stock = new List<ProductoStockResponse>
        {
            new ProductoStockResponse
            {
                Id_Producto = 1,
                Stock = 12,
                Precio_Compra = 1,
                Precio_Venta = 2
            }
        };
        _mockRepository.Setup(r => r.ListarStockSucursalAsync(5)).ReturnsAsync(stock);

        var result = await _service.ListarStockSucursalAsync(5);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(12, result.Data[0].Stock);
        _mockRepository.Verify(r => r.ListarStockSucursalAsync(5), Times.Once);
    }

    [TestMethod]
    public async Task ListarStockSucursalAsync_DebeRechazarSucursalInvalida()
    {
        var result = await _service.ListarStockSucursalAsync(0);

        Assert.IsFalse(result.IsSuccess);
        _mockRepository.Verify(
            r => r.ListarStockSucursalAsync(It.IsAny<int>()),
            Times.Never);
    }

    [TestMethod]
    public async Task ObtenerProductoAsync_DebeRetornarExito_CuandoExiste()
    {
        var producto = new ProductoResponse { Id_Producto = 1, Nombre_Producto = "Producto A" };
        _mockRepository.Setup(r => r.ObtenerProductoAsync(1)).ReturnsAsync(producto);
        var result = await _service.ObtenerProductoAsync(1);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(producto.Nombre_Producto, result.Data.Nombre_Producto);
    }

    [TestMethod]
    public async Task ObtenerProductoAsync_DebeRetornarNoEncontrado_CuandoNoExiste()
    {
        _mockRepository.Setup(r => r.ObtenerProductoAsync(99)).ReturnsAsync((ProductoResponse)null);
        var result = await _service.ObtenerProductoAsync(99);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_QUERY_NOT_FOUND, result.Message);
    }

    [TestMethod]
    public async Task RegistrarProducto_DeberiaFallar_SiProductoEsNulo()
    {
        var result = await _service.RegistrarProductoAsync(null);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_NULL, result.Message);
    }

    [TestMethod]
    public async Task RegistrarProducto_DeberiaFallar_SiCamposObligatoriosVacios()
    {
        var producto = new Producto { Codigo = "", Nombre_Producto = "", Descripcion = "", Pais_Origen = "", Id_Categoria = 0, Precio_Compra = 0, Precio_Venta = 0 };
        _mockValidator.Setup(v => v.ValidateAsync(It.IsAny<Producto>(), default)).ReturnsAsync(new ValidationResult(new List<ValidationFailure> { new ValidationFailure("Codigo", Mensajes.MESSAGE_EMPTY) }));
        var result = await _service.RegistrarProductoAsync(producto);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_EMPTY, result.Message);
    }

    [TestMethod]
    public async Task RegistrarProducto_DeberiaSerExitoso()
    {
        var producto = new Producto { Codigo = "P001", Id_Categoria = 1, Nombre_Producto = "Producto Test", Descripcion = "Desc", Pais_Origen = "Ecuador" };
        _mockValidator.Setup(v => v.ValidateAsync(It.IsAny<Producto>(), default)).ReturnsAsync(new ValidationResult());
        _mockRepository.Setup(r => r.ListarProductosAsync()).ReturnsAsync(new List<ProductoCategoriaResponse>());
        _mockRepository.Setup(r => r.RegistrarProductoAsync(producto, 1)).ReturnsAsync(1);
        var result = await _service.RegistrarProductoAsync(producto);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_REGISTER, result.Message);
    }

    [TestMethod]
    public async Task EditarProducto_DeberiaFallar_SiProductoNoExiste()
    {
        var producto = new Producto { Id_Producto = 1,  Id_Categoria = 1, Nombre_Producto = "Producto Editar",  Descripcion = "Desc", Pais_Origen = "Ecuador" };
        _mockValidator.Setup(v => v.ValidateAsync(It.IsAny<Producto>(), default)).ReturnsAsync(new ValidationResult());
        _mockRepository.Setup(r => r.ObtenerProductoAsync(1)).ReturnsAsync((ProductoResponse)null);
        var result = await _service.EditarProductoAsync(producto);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_QUERY_NOT_FOUND, result.Message);
    }

    [TestMethod]
    public async Task EditarProducto_DeberiaSerExitoso()
    {
        var producto = new Producto { Id_Producto = 1, Id_Categoria = 1, Nombre_Producto = "Producto Editado", Descripcion = "Desc",  Pais_Origen = "Ecuador" };
        _mockValidator.Setup(v => v.ValidateAsync(It.IsAny<Producto>(), default)).ReturnsAsync(new ValidationResult());
        _mockRepository.Setup(r => r.ObtenerProductoAsync(1)).ReturnsAsync(new ProductoResponse());
        _mockRepository.Setup(r => r.ListarProductosAsync()).ReturnsAsync(new List<ProductoCategoriaResponse>());
        _mockRepository.Setup(r => r.EditarProductoAsync(producto, 1)).ReturnsAsync(1);
        var result = await _service.EditarProductoAsync(producto);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_UPDATE, result.Message);
    }

    [TestMethod]
    public async Task EliminarProducto_DeberiaFallar_SiProductoNoExiste()
    {
        _mockRepository.Setup(r => r.ObtenerProductoAsync(99)).ReturnsAsync((ProductoResponse)null);
        var result = await _service.EliminarProductoAsync(99);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_QUERY_NOT_FOUND, result.Message);
    }

    [TestMethod]
    public async Task EliminarProducto_DebeSerExitoso()
    {

        _mockRepository.Setup(r => r.ObtenerProductoAsync(1)).ReturnsAsync(new ProductoResponse());
        _mockRepository.Setup(r => r.EliminarProductoAsync(1)).ReturnsAsync(1);
        var result = await _service.EliminarProductoAsync(1);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_DELETE, result.Message);
    }

    [TestMethod]
    public async Task ListarProductos_DebePropagarExcepcion_YRegistrarError()
    {
        var excepcion = new InvalidOperationException("Error de repositorio");
        _mockRepository.Setup(r => r.ListarProductosAsync()).ThrowsAsync(excepcion);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => _service.ListarProductosAsync());

        _mockAuditoria.Verify(a => a.RegistrarErrorAsync("Listar Productos", excepcion), Times.Once);
    }
}
