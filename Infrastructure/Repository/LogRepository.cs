using Domain.Contexts;
using Domain.Models;
using Infrastructure.Helpers;
using Infrastructure.Repository.InterfacesRepository;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using Utilities.Shared;

namespace Infrastructure.Repository
{
    public class LogRepository : ILogRepository
    {
        private readonly SistemaSupermercadoContext _context;

        public LogRepository(SistemaSupermercadoContext context)
        {
            _context = context;
        }

        public async Task<Paginacion<Log>> ListarLogsPaginacionAsync(int pageNumber, int pageSize, string filtro, DateOnly? desde = null, DateOnly? hasta = null)
        {
            await using var connectionScope = await DbConnectionHelper.OpenConnectionScopeAsync(_context);
            using var command = _context.Database.GetDbConnection().CreateCommand();
            command.CommandText = "PA_LISTA_LOG_PAGINACION";
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.Add(new SqlParameter("@PageNumber", pageNumber));
            command.Parameters.Add(new SqlParameter("@PageSize", pageSize));
            command.Parameters.Add(new SqlParameter("@Filtro", filtro ?? ""));
            command.Parameters.Add(new SqlParameter("@Desde", SqlDbType.Date) { Value = desde.HasValue ? desde.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value });
            command.Parameters.Add(new SqlParameter("@Hasta", SqlDbType.Date) { Value = hasta.HasValue ? hasta.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value });

            var logs = new List<Log>();
            int totalCount = 0;

            using (var reader = await command.ExecuteReaderAsync())
            {
                int ordinalTotal = Enumerable.Range(0, reader.FieldCount)
                    .FirstOrDefault(i => reader.GetName(i).Equals("TotalCount", StringComparison.OrdinalIgnoreCase), -1);

                while (await reader.ReadAsync())
                {
                    if (ordinalTotal >= 0)
                    {
                        totalCount = reader.GetInt32(ordinalTotal);
                    }

                    logs.Add(new Log
                    {
                        Id_Log = reader.GetInt32(0),
                        Codigo = reader.GetString(1),
                        Mensaje = reader.GetString(2),
                        Detalle = reader.GetString(3),
                        Id_Usuario = reader.IsDBNull(4) ? null : reader.GetInt32(4),
                        Fecha = reader.GetDateTime(5),
                        Endpoint = reader.GetString(6),
                        Metodo = reader.GetString(7),
                        Nivel = reader.GetString(8)
                    });
                }

                if (await reader.NextResultAsync() && await reader.ReadAsync())
                {
                    totalCount = reader.GetInt32(0);
                }
            }

            return new Paginacion<Log> { Items = logs, TotalCount = totalCount, PageNumber = pageNumber, PageSize = pageSize };
        }

        public async Task<Log?> ObtenerLogAsync(int idLog)
        {
            var idParam = new SqlParameter("@Id_Log", idLog);
            return await Task.Run(() => _context.Logs
                .FromSqlRaw("EXEC PA_OBTENER_LOG @Id_Log", idParam)
                .AsNoTracking()
                .AsEnumerable()
                .FirstOrDefault()
            );
        }

        public async Task<int> RegistrarLogAsync(Log log)
        {
            return await _context.Database.ExecuteSqlRawAsync(
                "EXEC PA_REGISTRAR_LOG @Codigo, @Mensaje, @Detalle, @Id_Usuario, @EndPoint, @Metodo, @Nivel",
                new SqlParameter("@Codigo", log.Codigo ?? (object)DBNull.Value),
                new SqlParameter("@Mensaje", log.Mensaje ?? (object)DBNull.Value),
                new SqlParameter("@Detalle", log.Detalle ?? (object)DBNull.Value),
                new SqlParameter("@Id_Usuario", log.Id_Usuario ?? (object)DBNull.Value),
                new SqlParameter("@EndPoint", log.Endpoint ?? (object)DBNull.Value),
                new SqlParameter("@Metodo", log.Metodo ?? (object) DBNull.Value),
                new SqlParameter("@Nivel", log.Nivel ?? (object)DBNull.Value)
            );
        }
    }
}
