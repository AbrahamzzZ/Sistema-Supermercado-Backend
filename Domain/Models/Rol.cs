using System.Text.Json.Serialization;

namespace Domain.Models;

public partial class Rol
{
    public int IdRol { get; set; }

    public string? Nombre { get; set; }

    [JsonPropertyName("fecha_Creacion")]
    public DateTime? FechaCreacion { get; set; }

    public virtual ICollection<Permiso> Permisos { get; set; } = new List<Permiso>();

    public virtual ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
}
