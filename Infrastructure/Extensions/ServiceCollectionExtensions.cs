using Infrastructure.Repository.InterfacesServices;
using Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Utilities.IA;

namespace Infrastructure.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddExternalApiClients(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var countriesBaseUrl = configuration["ExternalApis:CountriesApi:BaseUrl"];

            if (string.IsNullOrWhiteSpace(countriesBaseUrl))
            {
                throw new InvalidOperationException("Falta la configuración 'ExternalApis:CountriesApi:BaseUrl'.");
            }

            var openAiBaseUrl = configuration["ExternalApis:OpenAI:BaseUrl"] ?? "https://api.openai.com/v1/";

            services.AddHttpClient<IAssistantClient, OpenAIAssistantClient>(client =>
            {
                client.BaseAddress = new Uri(openAiBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(configuration.GetValue<int?>("OpenAI:TimeoutSeconds") ?? 60);
            });

            services.AddHttpClient<IPaisesService, PaisesService>(client =>
            {
                client.BaseAddress = new Uri(countriesBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(30);
            });

            return services;
        }
    }
}
