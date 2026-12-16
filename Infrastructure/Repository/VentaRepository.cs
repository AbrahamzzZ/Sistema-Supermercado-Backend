using Domain.Contexts;
using Domain.Models.Dto.Response.Venta;
using Infrastructure.Helpers;
using Infrastructure.Repository.InterfacesRepository;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using Utilities.Shared;

namespace Infrastructure.Repository
{
    public class VentaRepository : IVentaRepository
    {
        private readonly SistemaSupermercadoContext _context;

        public VentaRepository(SistemaSupermercadoContext context)
        {
            _context = context;
        }

        public Task<Paginacion<VentaHistorialResponse>> ListarVentasPaginacionAsync(int pageNumber, int pageSize, string filtro, DateOnly? desde, DateOnly? hasta)
        {
            return PaginacionHelper.EjecutarHistorialAsync(_context, "PA_LISTA_VENTA_PAGINACION", pageNumber, pageSize, filtro, desde, hasta,
                reader => new VentaHistorialResponse
                {
                    Id_Venta = reader.GetInt32(reader.GetOrdinal("ID_VENTA")),
                    Numero_Documento = PaginacionHelper.TextoONulo(reader, "NUMERO_DOCUMENTO"),
                    Tipo_Documento = PaginacionHelper.TextoONulo(reader, "TIPO_DOCUMENTO"),
                    Fecha_Venta = PaginacionHelper.FechaOMinimo(reader, "FECHA_VENTA"),
                    Nombre_Cliente = PaginacionHelper.TextoONulo(reader, "NOMBRE_CLIENTE"),
                    Cedula_Cliente = PaginacionHelper.TextoONulo(reader, "CEDULA_CLIENTE"),
                    Nombre_Sucursal = PaginacionHelper.TextoONulo(reader, "NOMBRE_SUCURSAL"),
                    Nombre_Usuario = PaginacionHelper.TextoONulo(reader, "NOMBRE_USUARIO"),
                    Monto_Total = PaginacionHelper.DecimalOCero(reader, "MONTO_TOTAL")
                });
        }

        public async Task<VentaResponse?> ObtenerVentaAsync(string numeroDocumento)
        {
            var resultado = await _context.VentaDto
                .FromSqlRaw("EXEC PA_OBTENER_VENTA @Numero_Documento", new SqlParameter("@Numero_Documento", numeroDocumento))
                .AsNoTracking()
                .ToListAsync();

            return resultado.FirstOrDefault();
        }

        public async Task<List<DetalleVentaReponse>> ObtenerDetallesVentaAsync(int idVenta)
        {
            return await _context.DetalleVentasRepuestaDto
                .FromSqlRaw("EXEC PA_OBTENER_DETALLES_VENTA @Id_Venta", new SqlParameter("@Id_Venta", idVenta))
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<VentaRegistradaResponse> RegistrarVentaAsync(Ventas ventaDto, int idUsuario, decimal limiteConsumidorFinal)
        {
            var tablaDetalle = new DataTable();
            tablaDetalle.Columns.Add("Id_Producto", typeof(int));
            tablaDetalle.Columns.Add("Cantidad", typeof(int));

            foreach (var item in ventaDto.Detalles ?? Enumerable.Empty<DetalleVentas>())
            {
                tablaDetalle.Rows.Add(item.Id_Producto, item.Cantidad);
            }

            var numeroParam = new SqlParameter("@NUMERO_DOCUMENTO", SqlDbType.VarChar, 50) { Direction = ParameterDirection.Output };
            var totalParam = new SqlParameter("@MONTO_TOTAL", SqlDbType.Decimal) { Precision = 10, Scale = 2, Direction = ParameterDirection.Output };
            var descuentoParam = new SqlParameter("@DESCUENTO", SqlDbType.Decimal) { Precision = 10, Scale = 2, Direction = ParameterDirection.Output };
            var cambioParam = new SqlParameter("@MONTO_CAMBIO", SqlDbType.Decimal) { Precision = 10, Scale = 2, Direction = ParameterDirection.Output };

            var parametros = new[]
            {
                new SqlParameter("@ID_USUARIO", idUsuario),
                new SqlParameter("@ID_SUCURSAL", ventaDto.Id_Sucursal),
                new SqlParameter("@ID_CLIENTE", ventaDto.Id_Cliente),
                new SqlParameter("@TIPO_DOCUMENTO", ventaDto.Tipo_Documento),
                new SqlParameter("@MONTO_PAGO", SqlDbType.Decimal) { Precision = 10, Scale = 2, Value = ventaDto.Monto_Pago },
                new SqlParameter("@DETALLE_VENTA", SqlDbType.Structured)
                {
                    TypeName = "TI_Detalle_Venta",
                    Value = tablaDetalle
                },
                numeroParam,
                totalParam,
                descuentoParam,
                cambioParam,
                // El procedimiento rechaza la venta a Consumidor final si el total supera este monto
                new SqlParameter("@LIMITE_CONSUMIDOR_FINAL", SqlDbType.Decimal) { Precision = 10, Scale = 2, Value = limiteConsumidorFinal }
            };

            try
            {
                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC PA_REGISTRAR_VENTA @ID_USUARIO, @ID_SUCURSAL, @ID_CLIENTE, @TIPO_DOCUMENTO, @MONTO_PAGO, @DETALLE_VENTA, " +
                    "@NUMERO_DOCUMENTO OUT, @MONTO_TOTAL OUT, @DESCUENTO OUT, @MONTO_CAMBIO OUT, @LIMITE_CONSUMIDOR_FINAL", parametros);
            }
            catch (SqlException ex) when (ex.Number >= 50001 && ex.Number <= 50099)
            {
                throw new ReglaNegocioException(ex.Message, ex);
            }

            return new VentaRegistradaResponse
            {
                Numero_Documento = (string)numeroParam.Value,
                Monto_Total = (decimal)totalParam.Value,
                Descuento = (decimal)descuentoParam.Value,
                Monto_Pago = ventaDto.Monto_Pago,
                Monto_Cambio = (decimal)cambioParam.Value
            };
        }
    }
}
