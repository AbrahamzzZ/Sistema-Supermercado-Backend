using Domain.Contexts;
using Domain.Models.Dto.Response.Compra;
using Infrastructure.Helpers;
using Infrastructure.Repository.InterfacesRepository;
using Utilities.Shared;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace Infrastructure.Repository
{
    public class CompraRepository : ICompraRepository
    {
        private readonly SistemaSupermercadoContext _context;

        public CompraRepository(SistemaSupermercadoContext context)
        {
            _context = context;
        }

        public async Task<string> ObtenerNumeroDocumentoAsync()
        {
            string nuevoNumero = "00001";

            var ultimaCompra = await _context.Compras
                .OrderByDescending(c => c.IdCompra)
                .FirstOrDefaultAsync();

            if (ultimaCompra != null && !string.IsNullOrEmpty(ultimaCompra.NumeroDocumento))
            {
                if (int.TryParse(ultimaCompra.NumeroDocumento, out int numero))
                {
                    numero++;
                    nuevoNumero = numero.ToString("D5");
                }
            }

            return nuevoNumero;
        }

        public Task<Paginacion<CompraHistorialResponse>> ListarComprasPaginacionAsync(int pageNumber, int pageSize, string filtro, DateOnly? desde, DateOnly? hasta)
        {
            return PaginacionHelper.EjecutarHistorialAsync(_context, "PA_LISTA_COMPRA_PAGINACION", pageNumber, pageSize, filtro, desde, hasta,
                reader => new CompraHistorialResponse
                {
                    Id_Compra = reader.GetInt32(reader.GetOrdinal("ID_COMPRA")),
                    Numero_Documento = PaginacionHelper.TextoONulo(reader, "NUMERO_DOCUMENTO"),
                    Tipo_Documento = PaginacionHelper.TextoONulo(reader, "TIPO_DOCUMENTO"),
                    Fecha_Compra = PaginacionHelper.FechaOMinimo(reader, "FECHA_COMPRA"),
                    Nombre_Proveedor = PaginacionHelper.TextoONulo(reader, "NOMBRE_PROVEEDOR"),
                    Nombre_Transportista = PaginacionHelper.TextoONulo(reader, "NOMBRE_TRANSPORTISTA"),
                    Nombre_Sucursal = PaginacionHelper.TextoONulo(reader, "NOMBRE_SUCURSAL"),
                    Nombre_Usuario = PaginacionHelper.TextoONulo(reader, "NOMBRE_USUARIO"),
                    Monto_Total = PaginacionHelper.DecimalOCero(reader, "MONTO_TOTAL")
                });
        }

        public async Task<CompraResponse?> ObtenerCompraAsync(string numeroDocumento)
        {
            var resultado = await _context.CompraDto
                .FromSqlRaw("EXEC PA_OBTENER_COMPRA @Numero_Documento", new SqlParameter("@Numero_Documento", numeroDocumento))
                .AsNoTracking()
                .ToListAsync();

            return resultado.FirstOrDefault();
        }

        public async Task<List<DetalleCompraReponse>> ObtenerDetallesCompraAsync(int idCompra)
        {
            return await _context.DetalleComprasRepuestaDto
                .FromSqlRaw("EXEC PA_OBTENER_DETALLES_COMPRA @Id_Compra", new SqlParameter("@Id_Compra", idCompra))
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<bool> RegistrarCompraAsync(Compras compraDto)
        {
            string nuevoNumeroDocumento = await ObtenerNumeroDocumentoAsync();

            var tablaDetalle = new DataTable();
            tablaDetalle.Columns.Add("Id_Producto", typeof(int));
            tablaDetalle.Columns.Add("Precio_Compra", typeof(decimal));
            tablaDetalle.Columns.Add("Precio_Venta", typeof(decimal));
            tablaDetalle.Columns.Add("Cantidad", typeof(int));
            tablaDetalle.Columns.Add("SubTotal", typeof(decimal));

            foreach (var item in compraDto.Detalles ?? Enumerable.Empty<DetalleCompras>())
            {
                tablaDetalle.Rows.Add(item.Id_Producto, item.Precio_Compra, item.Precio_Venta, item.Cantidad, item.SubTotal);
            }

            var resultadoParam = new SqlParameter("@RESULTADO", SqlDbType.Bit)
            {
                Direction = ParameterDirection.Output
            };

            var parametros = new[]
            {
                new SqlParameter("@ID_USUARIO", compraDto.Id_Usuario),
                new SqlParameter("@ID_SUCURSAL", compraDto.Id_Sucursal),
                new SqlParameter("@ID_PROVEEDOR", compraDto.Id_Proveedor),
                new SqlParameter("@ID_TRANSPORTISTA", compraDto.Id_Transportista),
                new SqlParameter("@TIPO_DOCUMENTO", compraDto.Tipo_Documento),
                new SqlParameter("@NUMERO_DOCUMENTO", compraDto.Numero_Documento),
                //new SqlParameter("@NUMERO_DOCUMENTO",nuevoNumeroDocumento),
                new SqlParameter("@MONTO_TOTAL", compraDto.Monto_Total),
                new SqlParameter("@DETALLE_COMPRA", SqlDbType.Structured)
                {
                    TypeName = "TI_Detalle_Compra",
                    Value = tablaDetalle
                },
                resultadoParam
            };

            await _context.Database.ExecuteSqlRawAsync("EXEC PA_REGISTRAR_COMPRA @ID_USUARIO, @ID_SUCURSAL, @ID_PROVEEDOR, @ID_TRANSPORTISTA, @TIPO_DOCUMENTO, @NUMERO_DOCUMENTO, @MONTO_TOTAL, @DETALLE_COMPRA, @RESULTADO OUT", parametros);

            return (bool)resultadoParam.Value;
        }
    }
}
