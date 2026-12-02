using Infrastructure.Repository.InterfacesServices;
using Infrastructure.Services.business;
using System.Text.Json;
using Utilities.Shared;

namespace APIRestSistemaVentas.Middleware
{
    public class ErrorHandlerMiddleware
    {
        private readonly RequestDelegate _next;

        public ErrorHandlerMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                await HandleException(context, ex);
            }
        }

        private async Task HandleException(HttpContext context, Exception ex)
        {
            // Si un servicio ya la registró (RegistrarErrorAsync + throw), no se guarda dos veces
            if (!AuditoriaService.YaAuditada(ex))
            {
                await RegistrarError(context, ex);
            }

            var response = new ApiResponse<object>
            {
                IsSuccess = false,
                Message = "Ha ocurrido un error inesperado.",
                Data = new { errorCode = $"ERR-{DateTime.Now:yyyyMMddHHmmss}" }
            };

            context.Response.StatusCode = 500;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }

        private static async Task RegistrarError(HttpContext context, Exception ex)
        {
            try
            {
                var auditoriaService = context.RequestServices.GetRequiredService<IAuditoriaService>();
                await auditoriaService.RegistrarErrorAsync(
                    context.Request.Path.ToString(),
                    ex
                );
            }
            catch (Exception logEx)
            {
                Console.WriteLine($"Error registrando auditoría: {logEx.Message}");
                Console.WriteLine($"Error original: {ex.Message}");
            }
        }
    }
}
