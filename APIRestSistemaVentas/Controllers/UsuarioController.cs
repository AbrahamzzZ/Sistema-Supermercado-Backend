using Domain.Models;
using Domain.Models.Dto.Request;
using Domain.Models.Dto.Response.Usuario;
using Infrastructure.Repository.InterfacesBusiness;
using Infrastructure.Repository.InterfacesServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Utilities.Shared;
using APIRestSistemaVentas.Security;
using Utilities.Security;

namespace APIRestSistemaVentas.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsuarioController : ControllerBase
    {
        private readonly IUsuarioService _usuarioService;
        private readonly IMenuService _menuService;
        private readonly IToken _token;

        public UsuarioController(IUsuarioService usuarioService, IToken token, IMenuService menuService)
        {
            _usuarioService = usuarioService;
            _token = token;
            _menuService = menuService;
        }

        // GET: api/usuario
        [Authorize(Roles = Roles.Administrador)]
        [HttpGet]
        [SwaggerOperation(
            Summary = "Listar usuarios",
            Description = "Obtiene la lista completa de usuarios registrados en el sistema."
        )]
        [SwaggerResponse(200, "Lista de usuarios obtenida correctamente")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<ActionResult<IEnumerable<Usuario>>> ListarUsuarios()
        {
            var usuarios = await _usuarioService.ListarUsuariosAsync();
            return Ok(usuarios);
        }

        // GET: api/usuario/paginacion
        [Authorize(Roles = Roles.Administrador)]
        [HttpGet("paginacion")]
        [SwaggerOperation(
            Summary = "Listar usuarios con paginación",
            Description = "Obtiene la lista de usuarios utilizando paginación."
        )]
        [SwaggerResponse(200, "Lista paginada obtenida correctamente")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<ActionResult<ApiResponse<Paginacion<UsuarioRolResponse>>>> ListarUsuariosPaginacion(int pageNumber = 1, int pageSize = 10, string filtro = "")
        {
            var result = await _usuarioService.ListarUsuariosPaginacionAsync(pageNumber, pageSize, filtro);
            return Ok(result);
        }

        // GET: api/usuario/5
        [Authorize(Roles = Roles.Administrador)]
        [HttpGet("{id}")]
        [SwaggerOperation(
            Summary = "Obtener usuario por ID",
            Description = "Obtiene la información de un usuario específico mediante su identificador."
        )]
        [SwaggerResponse(200, "Usuario encontrado")]
        [SwaggerResponse(404, "Usuario no encontrado")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<ActionResult<ApiResponse<UsuarioRolResponse>>> ObtenerUsuario(int id)
        {
            var response = await _usuarioService.ObtenerUsuarioAsync(id);
            return response.IsSuccess ? Ok(response) : NotFound(response);
        }

        // POST: api/usuario/login
        [HttpPost("login")]
        [SwaggerOperation(
            Summary = "Iniciar sesión",
            Description = "Valida las credenciales, deja el token JWT en una cookie HttpOnly y retorna los datos de la sesión."
        )]
        [SwaggerResponse(200, "Login exitoso: cookie de sesión creada")]
        [SwaggerResponse(401, "Credenciales incorrectas")]

        public async Task<ActionResult<ApiResponse<SesionResponse>>> IniciarSesion([FromBody] LoginRequest login)
        {
            var response = await _usuarioService.IniciarSesionAsync(login);

            if (!response.IsSuccess)
                return Unauthorized(response);

            var menusResponse = await _menuService.ObtenerMenusAsync(response.Data!.Id_Usuario);

            if (!menusResponse.IsSuccess)
                return Unauthorized(menusResponse);

            string tokenGenerado = _token.GenerarToken(response.Data, menusResponse.Data!);

            // El token ya no va en el cuerpo
            CookieSesion.Escribir(HttpContext, tokenGenerado);

            return Ok(new ApiResponse<SesionResponse>{ IsSuccess = true, Message = Mensajes.MESSAGE_TOKEN, Data = CookieSesion.Datos(tokenGenerado) });
        }

        // GET: api/usuario/sesion
        [Authorize]
        [HttpGet("sesion")]
        [SwaggerOperation(
            Summary = "Sesión actual",
            Description = "Retorna los datos del usuario de la cookie de sesión (el frontend la consulta al recargar la página)."
        )]
        [SwaggerResponse(200, "Sesión vigente")]
        [SwaggerResponse(401, "No hay sesión o expiró")]
        public ActionResult<ApiResponse<SesionResponse>> ObtenerSesion()
        {
            return Ok(new ApiResponse<SesionResponse> { IsSuccess = true, Message = Mensajes.MESSAGE_QUERY, Data = CookieSesion.Datos(User.Claims) });
        }

        // POST: api/usuario/logout
        [AllowAnonymous]
        [HttpPost("logout")]
        [SwaggerOperation(Summary = "Cerrar sesión", Description = "Elimina la cookie de sesión.")]
        [SwaggerResponse(200, "Sesión cerrada")]
        public ActionResult<ApiResponse<object>> CerrarSesion()
        {
            CookieSesion.Borrar(HttpContext);
            return Ok(new ApiResponse<object> { IsSuccess = true, Message = "Sesión cerrada." });
        }

        // POST: api/usuario
        [Authorize(Roles = Roles.Administrador)]
        [HttpPost]
        [SwaggerOperation(
            Summary = "Registrar usuario",
            Description = "Registra un nuevo usuario en el sistema."
        )]
        [SwaggerResponse(200, "Usuario registrado correctamente")]
        [SwaggerResponse(400, "Error en los datos enviados")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<ActionResult<ApiResponse<object>>>  RegistrarUsuario([FromBody] Usuario usuario)
        {
            var response = await _usuarioService.RegistrarUsuarioAsync(usuario);
            return response.IsSuccess ? Ok(response) : BadRequest(response);
        }

        // PUT: api/usuario/5
        [Authorize(Roles = Roles.Administrador)]
        [HttpPut("{id}")]
        [SwaggerOperation(
            Summary = "Actualizar usuario",
            Description = "Actualiza la información de un usuario existente."
        )]
        [SwaggerResponse(200, "Usuario actualizado correctamente")]
        [SwaggerResponse(400, "Error en los datos enviados")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<ActionResult<ApiResponse<object>>> EditarUsuario(int id, [FromBody] Usuario usuario)
        {
            var response = await _usuarioService.EditarUsuarioAsync(usuario);
            return response.IsSuccess ? Ok(response) : BadRequest(response);
        }

        // DELETE: api/usuario/5
        [Authorize(Roles = Roles.Administrador)]
        [HttpDelete("{id}")]
        [SwaggerOperation(
            Summary = "Eliminar usuario",
            Description = "Elimina un usuario del sistema mediante su identificador."
        )]
        [SwaggerResponse(200, "Usuario eliminado correctamente")]
        [SwaggerResponse(404, "Usuario no encontrado")]
        [SwaggerResponse(401, "No autorizado")]
        public async Task<ActionResult<ApiResponse<int>>> EliminarUsuario(int id)
        {
            var response = await _usuarioService.EliminarUsuarioAsync(id);
            return response.IsSuccess ? Ok(response) : NotFound(response);
        }
    }
}
