using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using APIRestSistemaVentas.Controllers;
using APIRestSistemaVentas.Security;
using Domain.Models;
using Domain.Models.Dto.Request;
using Domain.Models.Dto.Response.Usuario;
using Infrastructure.Repository.InterfacesBusiness;
using Infrastructure.Repository.InterfacesRepository;
using Infrastructure.Repository.InterfacesServices;
using Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Utilities.Shared;

namespace UnitTests.Controller;

[TestClass]
public class TestUsuarioController
{
    private Mock<IUsuarioService> _mockService;
    private Mock<IMenuService> _mockMenuService;
    private Mock<IToken> _mockToken;
    private UsuarioController _controller;

    [TestInitialize]
    public void Setup()
    {
        _mockService = new Mock<IUsuarioService>();
        _mockMenuService = new Mock<IMenuService>();
        _mockToken = new Mock<IToken>();
        _controller = new UsuarioController(
            _mockService.Object,
            _mockToken.Object,
            _mockMenuService.Object);
        _controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
    }

    private static string TokenDePrueba() =>
        new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            claims: new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Name, "Ana Torres"),
                new Claim(ClaimTypes.Role, "Administrador"),
                new Claim("codigo", "USU-001"),
                new Claim("permiso", "/venta"),
                new Claim("permiso", "/log")
            },
            expires: DateTime.UtcNow.AddMinutes(30)));

    [TestMethod]
    public async Task ListarUsuarios_DeberiaRetornarOk()
    {
        _mockService.Setup(s => s.ListarUsuariosAsync())
            .ReturnsAsync(new ApiResponse<List<UsuarioRolResponse>> { IsSuccess = true,Data = new List<UsuarioRolResponse> { new UsuarioRolResponse { Id_Usuario = 1, Nombre_Completo = "Snacks" } }});

        var result = await _controller.ListarUsuarios();

        var okResult = result.Result as OkObjectResult;
        Assert.IsNotNull(okResult);
    }

    [TestMethod]
    public async Task ObtenerUsuario_DebeRetornarNoEncontrado_SiNoExiste()
    {
        _mockService.Setup(s => s.ObtenerUsuarioAsync(99))
            .ReturnsAsync(new ApiResponse<UsuarioRolResponse>
            {
                IsSuccess = false
            });

        var result = await _controller.ObtenerUsuario(99);

        Assert.IsInstanceOfType(result.Result, typeof(NotFoundObjectResult));
    }

    [TestMethod]
    public async Task IniciarSesion_DeberiaRetornarOk_SiCredencialesValidas()
    {
        var login = new LoginRequest { Correo_Electronico = "test@mail.com", Clave = "123456" };
        var usuario = new UsuarioRolResponse { Id_Usuario = 1 };

        _mockService.Setup(s => s.IniciarSesionAsync(login))
            .ReturnsAsync(new ApiResponse<UsuarioRolResponse>{ IsSuccess = true, Data = usuario});

        _mockMenuService.Setup(m => m.ObtenerMenusAsync(usuario.Id_Usuario))
            .ReturnsAsync(new ApiResponse<List<Menu>>
            { IsSuccess = true, Data = new List<Menu>() });

        _mockToken.Setup(t => t.GenerarToken(usuario, It.IsAny<List<Menu>>()))
            .Returns(TokenDePrueba());

        var result = await _controller.IniciarSesion(login);
        var ok = result.Result as OkObjectResult;
        Assert.IsNotNull(ok);

        // El token va en una cookie HttpOnly y no en el cuerpo de la respuesta
        var cookie = _controller.HttpContext.Response.Headers.SetCookie.ToString();
        StringAssert.StartsWith(cookie, CookieSesion.Nombre + "=");
        StringAssert.Contains(cookie.ToLowerInvariant(), "httponly");
        StringAssert.Contains(cookie.ToLowerInvariant(), "samesite=strict");

        var sesion = ((ApiResponse<SesionResponse>)ok.Value!).Data!;
        Assert.AreEqual(1, sesion.Id_Usuario);
        Assert.AreEqual("Ana Torres", sesion.Nombre_Completo);
        Assert.AreEqual("Administrador", sesion.Rol);
        Assert.AreEqual("USU-001", sesion.Codigo);
        CollectionAssert.AreEqual(new[] { "/venta", "/log" }, sesion.Permisos);
        Assert.IsTrue(sesion.Expira > DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    }

    [TestMethod]
    public void ObtenerSesion_DevuelveLosDatosDelUsuarioAutenticado()
    {
        _controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "7"),
            new Claim(ClaimTypes.Name, "Luis Paz"),
            new Claim(ClaimTypes.Role, "Empleado"),
            new Claim("permiso", "/venta"),
            new Claim("exp", "1893456000")
        }, "Bearer"));

        var ok = _controller.ObtenerSesion().Result as OkObjectResult;

        var sesion = ((ApiResponse<SesionResponse>)ok!.Value!).Data!;
        Assert.AreEqual(7, sesion.Id_Usuario);
        Assert.AreEqual("Luis Paz", sesion.Nombre_Completo);
        Assert.AreEqual("Empleado", sesion.Rol);
        CollectionAssert.AreEqual(new[] { "/venta" }, sesion.Permisos);
        Assert.AreEqual(1893456000, sesion.Expira);
    }

    [TestMethod]
    public void CerrarSesion_BorraLaCookie()
    {
        var result = _controller.CerrarSesion();

        Assert.IsInstanceOfType(result.Result, typeof(OkObjectResult));
        var cookie = _controller.HttpContext.Response.Headers.SetCookie.ToString();
        StringAssert.StartsWith(cookie, CookieSesion.Nombre + "=;");
        StringAssert.Contains(cookie.ToLowerInvariant(), "expires=thu, 01 jan 1970");
    }

    [TestMethod]
    public async Task IniciarSesion_DeberiaRetornarUnauthorized_SiFalla()
    {
        var login = new LoginRequest { Correo_Electronico = "test@mail.com", Clave = "123456" };

        _mockService.Setup(s => s.IniciarSesionAsync(login))
            .ReturnsAsync(new ApiResponse<UsuarioRolResponse>
            {
                IsSuccess = false
            });

        var result = await _controller.IniciarSesion(login);

        Assert.IsInstanceOfType(result.Result, typeof(UnauthorizedObjectResult));
    }


    [TestMethod]
    public async Task RegistrarUsuario_DebeRetornarOk()
    {
        var usuario = new Usuario();

        _mockService.Setup(s => s.RegistrarUsuarioAsync(usuario))
            .ReturnsAsync(new ApiResponse<object> { IsSuccess = true });

        var result = await _controller.RegistrarUsuario(usuario);

        Assert.IsInstanceOfType(result.Result, typeof(OkObjectResult));
    }

    [TestMethod]
    public async Task RegistrarUsuario_DebeRetornarSolicitudIncorrecta()
    {
        var usuario = new Usuario();

        _mockService.Setup(s => s.RegistrarUsuarioAsync(usuario))
            .ReturnsAsync(new ApiResponse<object> { IsSuccess = false });

        var result = await _controller.RegistrarUsuario(usuario);

        Assert.IsInstanceOfType(result.Result, typeof(BadRequestObjectResult));
    }

    [TestMethod]
    public async Task EditarUsuario_DebeRetornarOk()
    {
        var usuario = new Usuario();

        _mockService.Setup(s => s.EditarUsuarioAsync(usuario))
            .ReturnsAsync(new ApiResponse<object> { IsSuccess = true });

        var result = await _controller.EditarUsuario(1, usuario);

        Assert.IsInstanceOfType(result.Result, typeof(OkObjectResult));
    }

    [TestMethod]
    public async Task EliminarUsuario_DebeRetornarNoEncontrado()
    {
        _mockService.Setup(s => s.EliminarUsuarioAsync(99))
            .ReturnsAsync(new ApiResponse<int> { IsSuccess = false });

        var result = await _controller.EliminarUsuario(99);

        Assert.IsInstanceOfType(result.Result, typeof(NotFoundObjectResult));
    }

}
