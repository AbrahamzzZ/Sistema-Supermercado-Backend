using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace APIRestSistemaVentas.Security
{
    /// <summary>
    /// Guarda el JWT de la sesión en una cookie HttpOnly: el JavaScript del navegador no puede leerla,
    /// así un ataque XSS no puede robar el token. El navegador la envía sola en cada petición.
    /// </summary>
    public static class CookieSesion
    {
        public const string Nombre = "ss_sesion";

        public static void Escribir(HttpContext contexto, string token)
        {
            var expira = new JwtSecurityTokenHandler().ReadJwtToken(token).ValidTo;
            contexto.Response.Cookies.Append(Nombre, token, Opciones(contexto, expira));
        }

        public static void Borrar(HttpContext contexto) => contexto.Response.Cookies.Delete(Nombre, Opciones(contexto, null));

        public static Task LeerToken(MessageReceivedContext contexto)
        {
            if (string.IsNullOrEmpty(contexto.Request.Headers.Authorization)
                && contexto.Request.Cookies.TryGetValue(Nombre, out var token)
                && !string.IsNullOrWhiteSpace(token))
            {
                contexto.Token = token;
            }
            return Task.CompletedTask;
        }

        public static CookieOptions Opciones(HttpContext contexto, DateTime? expiraUtc)
        {
            var seccion = contexto.RequestServices?.GetService<IConfiguration>()?.GetSection("SesionCookie");
            var sameSite = seccion?.GetValue<SameSiteMode?>("SameSite") ?? SameSiteMode.Strict;
            var secure = seccion?.GetValue<bool?>("Secure") ?? contexto.Request.IsHttps;

            return new CookieOptions
            {
                HttpOnly = true,
                Secure = secure || sameSite == SameSiteMode.None,
                SameSite = sameSite,
                Path = "/",
                IsEssential = true,
                Expires = expiraUtc.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(expiraUtc.Value, DateTimeKind.Utc)) : null
            };
        }

        public static SesionResponse Datos(IEnumerable<Claim> claims)
        {
            var lista = claims.ToList();
            string? Valor(params string[] tipos) => lista.FirstOrDefault(c => tipos.Contains(c.Type))?.Value;

            _ = int.TryParse(Valor(ClaimTypes.NameIdentifier, JwtRegisteredClaimNames.NameId), out var idUsuario);
            _ = long.TryParse(Valor(JwtRegisteredClaimNames.Exp), out var expira);

            return new SesionResponse
            {
                Id_Usuario = idUsuario,
                Codigo = Valor("codigo") ?? "",
                Nombre_Completo = Valor(ClaimTypes.Name, JwtRegisteredClaimNames.UniqueName) ?? "",
                Correo_Electronico = Valor(ClaimTypes.Email, JwtRegisteredClaimNames.Email) ?? "",
                Rol = Valor(ClaimTypes.Role, "role") ?? "",
                Permisos = lista.Where(c => c.Type == "permiso" && !string.IsNullOrEmpty(c.Value)).Select(c => c.Value).Distinct().ToList(),
                Expira = expira
            };
        }

        public static SesionResponse Datos(string token) => Datos(new JwtSecurityTokenHandler().ReadJwtToken(token).Claims);
    }

    public class SesionResponse
    {
        public int Id_Usuario { get; set; }
        public string Codigo { get; set; } = "";
        public string Nombre_Completo { get; set; } = "";
        public string Correo_Electronico { get; set; } = "";
        public string Rol { get; set; } = "";
        public List<string> Permisos { get; set; } = new();
        public long Expira { get; set; }
    }
}
