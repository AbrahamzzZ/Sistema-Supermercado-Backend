using Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Utilities.IA;

namespace Infrastructure.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddAssistantClient(
            this IServiceCollection services,
            IConfiguration config)
        {
            // Sección "OpenAI": la clave va en User Secrets en local y en la variable OpenAI__ApiKey en Docker
            services.AddHttpClient<IAssistantClient, OpenAIAssistantClient>(client =>
            {
                client.BaseAddress = new Uri("https://api.openai.com/v1/");
                client.Timeout = TimeSpan.FromSeconds(config.GetValue<int?>("OpenAI:TimeoutSeconds") ?? 60);
            });

            return services;
        }
    }
}
