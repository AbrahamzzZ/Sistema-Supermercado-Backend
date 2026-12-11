using Infrastructure.Repository.InterfacesServices;
using Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Utilities.IA;

namespace Infrastructure.Extensions
{
    public static class ServiceCollectionExtensions
    {
        // Clientes HTTP de las APIs externas. Las URLs están en appsettings.json y se pueden reemplazar con variables de entorno (en Docker: OpenAI__BaseUrl y PaisesApi__BaseUrl).
        public static IServiceCollection AddExternalApiClients(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var openAiBaseUrl = ObtenerUrl(configuration, "OpenAI:BaseUrl");
            var paisesBaseUrl = ObtenerUrl(configuration, "PaisesApi:BaseUrl");

            services.AddHttpClient<IAssistantClient, OpenAIAssistantClient>(client =>
            {
                client.BaseAddress = openAiBaseUrl;
                client.Timeout = TimeSpan.FromSeconds(configuration.GetValue<int?>("OpenAI:TimeoutSeconds") ?? 60);
            });

            services.AddMemoryCache();
            services.AddHttpClient<IPaisesService, PaisesService>(client =>
            {
                client.BaseAddress = paisesBaseUrl;
                client.Timeout = TimeSpan.FromSeconds(configuration.GetValue<int?>("PaisesApi:TimeoutSeconds") ?? 30);
            });

            return services;
        }

        // Falla al iniciar si la URL falta o no es válida, en lugar de fallar en la primera petición
        private static Uri ObtenerUrl(IConfiguration configuration, string clave)
        {
            var valor = configuration[clave];

            if (string.IsNullOrWhiteSpace(valor) || !Uri.TryCreate(valor, UriKind.Absolute, out var url))
            {
                throw new InvalidOperationException($"Falta o no es válida la configuración '{clave}'.");
            }

            // Sin la barra final, HttpClient descarta el último segmento de la ruta base (p. ej. "/v1")
            return valor.EndsWith('/') ? url : new Uri(valor + "/");
        }
    }
}
