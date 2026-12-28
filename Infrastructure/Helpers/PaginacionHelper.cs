using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Data.Common;
using Utilities.Shared;

namespace Infrastructure.Helpers
{
    /// <summary>
    /// Ejecuta procedimientos de historial paginado que reciben @PageNumber, @PageSize, @Filtro, @Desde y @Hasta,
    /// devuelven las filas de la página y, en un segundo resultado, SELECT @TotalCount AS TotalCount.
    /// </summary>
    public static class PaginacionHelper
    {
        public static async Task<Paginacion<T>> EjecutarHistorialAsync<T>(
            DbContext context,
            string procedimiento,
            int pageNumber,
            int pageSize,
            string? filtro,
            DateOnly? desde,
            DateOnly? hasta,
            Func<DbDataReader, T> mapear)
        {
            await using var connectionScope = await DbConnectionHelper.OpenConnectionScopeAsync(context);
            using var command = context.Database.GetDbConnection().CreateCommand();
            command.CommandText = procedimiento;
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.Add(new SqlParameter("@PageNumber", pageNumber));
            command.Parameters.Add(new SqlParameter("@PageSize", pageSize));
            command.Parameters.Add(new SqlParameter("@Filtro", filtro ?? ""));
            command.Parameters.Add(new SqlParameter("@Desde", SqlDbType.Date) { Value = desde.HasValue ? desde.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value });
            command.Parameters.Add(new SqlParameter("@Hasta", SqlDbType.Date) { Value = hasta.HasValue ? hasta.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value });

            var items = new List<T>();
            int totalCount = 0;

            using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    items.Add(mapear(reader));
                }

                if (await reader.NextResultAsync() && await reader.ReadAsync())
                {
                    totalCount = reader.GetInt32(0);
                }
            }

            return new Paginacion<T> { Items = items, TotalCount = totalCount, PageNumber = pageNumber, PageSize = pageSize };
        }

        public static string? TextoONulo(DbDataReader reader, string columna)
        {
            int ordinal = reader.GetOrdinal(columna);
            return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        }

        public static DateTime FechaOMinimo(DbDataReader reader, string columna)
        {
            int ordinal = reader.GetOrdinal(columna);
            return reader.IsDBNull(ordinal) ? DateTime.MinValue : reader.GetDateTime(ordinal);
        }

        public static DateTime? FechaONula(DbDataReader reader, string columna)
        {
            int ordinal = reader.GetOrdinal(columna);
            return reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);
        }

        public static decimal DecimalOCero(DbDataReader reader, string columna)
        {
            int ordinal = reader.GetOrdinal(columna);
            return reader.IsDBNull(ordinal) ? 0m : reader.GetDecimal(ordinal);
        }
    }
}
