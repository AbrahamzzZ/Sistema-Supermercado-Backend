using System.Data;
using Domain.Contexts;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace APIRestSistemaVentas.Tareas
{
    // Sección "LimpiezaLog" de appsettings.json
    public class LimpiezaLogOptions
    {
        public bool Habilitada { get; set; } = true;
        public int DiasRetencionInformacion { get; set; } = 30; // INFO y WARNING
        public int DiasRetencionErrores { get; set; } = 90;     // ERROR
        public string HoraEjecucion { get; set; } = "03:00";    // Hora local del servidor
        public int TamanoLote { get; set; } = 5000;
    }

    // Tarea en segundo plano que borra una vez al día los LOG antiguos (PA_LIMPIAR_LOG).
    public class LimpiezaLogService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly LimpiezaLogOptions _opciones;
        private readonly ILogger<LimpiezaLogService> _logger;

        public LimpiezaLogService(
            IServiceScopeFactory scopeFactory,
            IOptions<LimpiezaLogOptions> opciones,
            ILogger<LimpiezaLogService> logger)
        {
            _scopeFactory = scopeFactory;
            _opciones = opciones.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_opciones.Habilitada)
            {
                _logger.LogInformation("Limpieza de LOG deshabilitada (LimpiezaLog:Habilitada = false).");
                return;
            }

            if (!TimeOnly.TryParse(_opciones.HoraEjecucion, out var hora))
            {
                _logger.LogError("LimpiezaLog:HoraEjecucion '{Hora}' no es válida (formato HH:mm). La limpieza de LOG no se ejecutará.", _opciones.HoraEjecucion);
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                var espera = TiempoHastaProximaEjecucion(DateTime.Now, hora);
                _logger.LogInformation("Próxima limpieza de LOG en {Espera:hh\\:mm} h.", espera);

                try
                {
                    await Task.Delay(espera, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                await LimpiarAsync(stoppingToken);
            }
        }

        private static TimeSpan TiempoHastaProximaEjecucion(DateTime ahora, TimeOnly hora)
        {
            var proxima = ahora.Date.Add(hora.ToTimeSpan());
            if (proxima <= ahora)
                proxima = proxima.AddDays(1);

            return proxima - ahora;
        }

        private async Task LimpiarAsync(CancellationToken stoppingToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<SistemaSupermercadoContext>();

                var eliminados = new SqlParameter("@ELIMINADOS", SqlDbType.Int) { Direction = ParameterDirection.Output };

                await context.Database.ExecuteSqlRawAsync(
                    "EXEC PA_LIMPIAR_LOG @DIAS_INFORMACION, @DIAS_ERROR, @TAMANO_LOTE, @ELIMINADOS OUT",
                    new object[]
                    {
                        new SqlParameter("@DIAS_INFORMACION", _opciones.DiasRetencionInformacion),
                        new SqlParameter("@DIAS_ERROR", _opciones.DiasRetencionErrores),
                        new SqlParameter("@TAMANO_LOTE", _opciones.TamanoLote),
                        eliminados
                    },
                    stoppingToken);

                _logger.LogInformation(
                    "Limpieza de LOG completada: {Eliminados} registros eliminados (INFO/WARNING > {DiasInfo} días, ERROR > {DiasError} días).",
                    eliminados.Value, _opciones.DiasRetencionInformacion, _opciones.DiasRetencionErrores);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // La API se está deteniendo
            }
            catch (Exception ex)
            {
                // Un fallo no debe detener la tarea: se reintenta al día siguiente
                _logger.LogError(ex, "Error al limpiar la tabla LOG. Se reintentará en la próxima ejecución.");
            }
        }
    }

    public static class LimpiezaLogExtensions
    {
        public static IServiceCollection AddLimpiezaLog(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<LimpiezaLogOptions>(configuration.GetSection("LimpiezaLog"));
            services.AddHostedService<LimpiezaLogService>();
            return services;
        }
    }
}
