using APIRestSistemaVentas.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace UnitTests.Security;

[TestClass]
public class TestCookieSesion
{
    private static MessageReceivedContext Mensaje(HttpContext contexto) =>
        new(contexto, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), new JwtBearerOptions());

    private static HttpContext ContextoConConfiguracion(Dictionary<string, string?> valores)
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(valores).Build();
        var servicios = new ServiceCollection().AddSingleton<IConfiguration>(configuracion).BuildServiceProvider();
        return new DefaultHttpContext { RequestServices = servicios };
    }

    [TestMethod]
    public async Task LeerToken_UsaLaCookieCuandoNoHayHeader()
    {
        var contexto = new DefaultHttpContext();
        contexto.Request.Headers.Cookie = $"{CookieSesion.Nombre}=abc.def.ghi";
        var mensaje = Mensaje(contexto);

        await CookieSesion.LeerToken(mensaje);

        Assert.AreEqual("abc.def.ghi", mensaje.Token);
    }

    [TestMethod]
    public async Task LeerToken_RespetaElHeaderAuthorization()
    {
        // Swagger y Postman siguen pudiendo mandar el token en el header
        var contexto = new DefaultHttpContext();
        contexto.Request.Headers.Authorization = "Bearer del.header.token";
        contexto.Request.Headers.Cookie = $"{CookieSesion.Nombre}=de.la.cookie";
        var mensaje = Mensaje(contexto);

        await CookieSesion.LeerToken(mensaje);

        Assert.IsNull(mensaje.Token);
    }

    [TestMethod]
    public void Opciones_PorDefecto_HttpOnlyStrictYSecureSoloConHttps()
    {
        var http = new DefaultHttpContext();
        var https = new DefaultHttpContext();
        https.Request.Scheme = "https";

        var opcionesHttp = CookieSesion.Opciones(http, null);
        var opcionesHttps = CookieSesion.Opciones(https, null);

        Assert.IsTrue(opcionesHttp.HttpOnly);
        Assert.AreEqual(SameSiteMode.Strict, opcionesHttp.SameSite);
        Assert.AreEqual("/", opcionesHttp.Path);
        Assert.IsFalse(opcionesHttp.Secure);
        Assert.IsTrue(opcionesHttps.Secure);
    }

    [TestMethod]
    public void Opciones_SameSiteNone_SiempreEsSecure()
    {
        var contexto = ContextoConConfiguracion(new() { ["SesionCookie:SameSite"] = "None" });

        var opciones = CookieSesion.Opciones(contexto, null);

        Assert.AreEqual(SameSiteMode.None, opciones.SameSite);
        Assert.IsTrue(opciones.Secure);
    }
}
