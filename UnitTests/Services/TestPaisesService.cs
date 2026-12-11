using System.Net;
using System.Text;
using Infrastructure.Repository.InterfacesServices;
using Infrastructure.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Moq;
using Utilities.Shared;

namespace UnitTests.Services;

[TestClass]
public class TestPaisesService
{
    private const string RespuestaApi =
        "[" +
        "{\"name\":\"Ecuador\",\"alpha2Code\":\"EC\",\"flags\":{\"png\":\"https://flagcdn.com/w320/ec.png\",\"svg\":\"https://flagcdn.com/ec.svg\"},\"translations\":{\"es\":\"Ecuador\"}}," +
        "{\"name\":\"Germany\",\"alpha2Code\":\"DE\",\"flags\":{\"png\":\"https://flagcdn.com/w320/de.png\"},\"translations\":{\"es\":\"Alemania\"}}," +
        "{\"name\":\"Kosovo\",\"alpha2Code\":\"XK\",\"flags\":{\"svg\":\"https://flagcdn.com/xk.svg\"},\"translations\":{}}," +
        "{\"name\":\"Sin codigo\",\"alpha2Code\":\"\",\"translations\":{\"es\":\"Sin código\"}}" +
        "]";

    private Mock<IAuditoriaService> _mockAuditoria = null!;
    private MemoryCache _cache = null!;

    [TestInitialize]
    public void Setup()
    {
        _mockAuditoria = new Mock<IAuditoriaService>();
        _cache = new MemoryCache(new MemoryCacheOptions());
    }

    [TestCleanup]
    public void Cleanup() => _cache.Dispose();

    [TestMethod]
    public async Task ListarPaisesAsync_DebeMapearOrdenarYFiltrarPaises()
    {
        Uri? urlSolicitada = null;
        var service = CrearServicio(new StubHttpMessageHandler((request, _) =>
        {
            urlSolicitada = request.RequestUri;
            return Task.FromResult(JsonResponse(RespuestaApi));
        }));

        var result = await service.ListarPaisesAsync();

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_QUERY, result.Message);
        Assert.AreEqual(new Uri("https://countries.dev/countries?fields=name,alpha2Code,flags,translations"), urlSolicitada);

        // Se descarta el país sin código y se ordena por nombre en español
        CollectionAssert.AreEqual(new[] { "Alemania", "Ecuador", "Kosovo" }, result.Data!.Select(p => p.Nombre).ToArray());

        var alemania = result.Data![0];
        Assert.AreEqual("DE", alemania.Codigo);
        Assert.AreEqual("https://flagcdn.com/w320/de.png", alemania.ImagenUrl, "Sin SVG debe usar el PNG");
        Assert.AreEqual("https://flagcdn.com/ec.svg", result.Data![1].ImagenUrl);
        Assert.AreEqual("Kosovo", result.Data![2].Nombre, "Sin traducción debe usar el nombre en inglés");
    }

    [TestMethod]
    public async Task ListarPaisesAsync_SegundaLlamada_DebeUsarCacheSinConsultarLaApi()
    {
        var llamadas = 0;
        var service = CrearServicio(new StubHttpMessageHandler((_, _) =>
        {
            llamadas++;
            return Task.FromResult(JsonResponse(RespuestaApi));
        }));

        await service.ListarPaisesAsync();
        var result = await service.ListarPaisesAsync();

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(3, result.Data!.Count);
        Assert.AreEqual(1, llamadas);
    }

    [TestMethod]
    public async Task ListarPaisesAsync_ApiConError_DebeRetornarNoDisponibleYRegistrarError()
    {
        var llamadas = 0;
        var service = CrearServicio(new StubHttpMessageHandler((_, _) =>
        {
            llamadas++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        }));

        var result = await service.ListarPaisesAsync();
        await service.ListarPaisesAsync();

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_PAISES_NO_DISPONIBLE, result.Message);
        Assert.AreEqual(2, llamadas, "Una respuesta fallida no debe quedar en caché");
        _mockAuditoria.Verify(a => a.RegistrarErrorAsync(It.IsAny<string>(), It.IsAny<HttpRequestException>()), Times.Exactly(2));
    }

    [TestMethod]
    public async Task ListarPaisesAsync_Timeout_DebeRetornarNoDisponible()
    {
        var service = CrearServicio(new StubHttpMessageHandler((_, _) =>
            throw new TaskCanceledException("timeout", new TimeoutException())));

        var result = await service.ListarPaisesAsync();

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_PAISES_NO_DISPONIBLE, result.Message);
        _mockAuditoria.Verify(a => a.RegistrarErrorAsync(It.IsAny<string>(), It.IsAny<TaskCanceledException>()), Times.Once);
    }

    [TestMethod]
    public async Task ListarPaisesAsync_JsonInvalido_DebeRetornarNoDisponible()
    {
        var service = CrearServicio(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse("<html>error</html>"))));

        var result = await service.ListarPaisesAsync();

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_PAISES_NO_DISPONIBLE, result.Message);
    }

    [TestMethod]
    public async Task ListarPaisesAsync_ListaVacia_DebeRetornarNoDisponibleYRegistrarFallo()
    {
        var service = CrearServicio(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse("[]"))));

        var result = await service.ListarPaisesAsync();

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(Mensajes.MESSAGE_PAISES_NO_DISPONIBLE, result.Message);
        _mockAuditoria.Verify(a => a.RegistrarFalloAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [TestMethod]
    public async Task ListarPaisesAsync_ClienteCancela_DebePropagarLaCancelacionSinRegistrarError()
    {
        using var cts = new CancellationTokenSource();
        var service = CrearServicio(new StubHttpMessageHandler((_, token) =>
        {
            cts.Cancel();
            token.ThrowIfCancellationRequested();
            return Task.FromResult(JsonResponse(RespuestaApi));
        }));

        // HttpClient puede lanzar OperationCanceledException o su derivada TaskCanceledException
        Exception? capturada = null;
        try { await service.ListarPaisesAsync(cts.Token); }
        catch (Exception ex) { capturada = ex; }

        Assert.IsInstanceOfType(capturada, typeof(OperationCanceledException));
        _mockAuditoria.Verify(a => a.RegistrarErrorAsync(It.IsAny<string>(), It.IsAny<Exception>()), Times.Never);
    }

    private PaisesService CrearServicio(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://countries.dev/") };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["PaisesApi:CacheHoras"] = "24" })
            .Build();

        return new PaisesService(httpClient, _cache, _mockAuditoria.Object, configuration);
    }

    private static HttpResponseMessage JsonResponse(string json)
        => new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _send;

        public StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        {
            _send = send;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => _send(request, cancellationToken);
    }
}
