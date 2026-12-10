using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace CampusFind.Api.Models;

[Table("tipos_usuario")]
public class TipoUsuario
{
    [Key]
    [Column("id")]
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    [Column("nombre")]
    [JsonPropertyName("nombre")]
    public string Nombre { get; set; } = string.Empty;

    [JsonIgnore]
    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
}

[Table("usuarios")]
public class Usuario
{
    [Key]
    [Column("id")]
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    [Column("nombre")]
    [JsonPropertyName("nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    [Column("correo")]
    [JsonPropertyName("correo")]
    public string Correo { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    [Column("contraseña")]
    [JsonIgnore]
    public string Contrasena { get; set; } = string.Empty;

    [MaxLength(30)]
    [Column("telefono")]
    [JsonPropertyName("telefono")]
    public string? Telefono { get; set; }

    [Required]
    [Column("tipo_usuario_id")]
    [JsonPropertyName("tipo_usuario_id")]
    public int TipoUsuarioId { get; set; }

    [Column("creado_en")]
    [JsonPropertyName("creado_en")]
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(TipoUsuarioId))]
    [JsonPropertyName("tipo_usuario")]
    public TipoUsuario? TipoUsuario { get; set; }

    [JsonIgnore]
    public ICollection<Objeto> Objetos { get; set; } = new List<Objeto>();

    [JsonIgnore]
    public ICollection<Reclamacion> Reclamaciones { get; set; } = new List<Reclamacion>();
}

[Table("categorias")]
public class Categoria
{
    [Key]
    [Column("id")]
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    [Column("nombre")]
    [JsonPropertyName("nombre")]
    public string Nombre { get; set; } = string.Empty;

    [JsonIgnore]
    public ICollection<Objeto> Objetos { get; set; } = new List<Objeto>();
}

[Table("ubicaciones")]
public class Ubicacion
{
    [Key]
    [Column("id")]
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    [Column("nombre")]
    [JsonPropertyName("nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    [Column("edificio")]
    [JsonPropertyName("edificio")]
    public string Edificio { get; set; } = string.Empty;

    [Column("descripcion")]
    [JsonPropertyName("descripcion")]
    public string? Descripcion { get; set; }

    [Column("latitud")]
    [JsonPropertyName("latitud")]
    public double? Latitud { get; set; } = 13.34212;

    [Column("longitud")]
    [JsonPropertyName("longitud")]
    public double? Longitud { get; set; } = -88.41797;

    [JsonIgnore]
    public ICollection<Objeto> Objetos { get; set; } = new List<Objeto>();
}

[Table("estados")]
public class Estado
{
    [Key]
    [Column("id")]
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    [Column("nombre")]
    [JsonPropertyName("nombre")]
    public string Nombre { get; set; } = string.Empty;

    [JsonIgnore]
    public ICollection<Objeto> Objetos { get; set; } = new List<Objeto>();
}

[Table("estados_reclamacion")]
public class EstadoReclamacion
{
    [Key]
    [Column("id")]
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    [Column("nombre")]
    [JsonPropertyName("nombre")]
    public string Nombre { get; set; } = string.Empty;

    [JsonIgnore]
    public ICollection<Reclamacion> Reclamaciones { get; set; } = new List<Reclamacion>();
}

[Table("objetos")]
public class Objeto
{
    [Key]
    [Column("id")]
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [Required]
    [Column("usuario_id")]
    [JsonPropertyName("usuario_id")]
    public int UsuarioId { get; set; }

    [Required]
    [Column("categoria_id")]
    [JsonPropertyName("categoria_id")]
    public int CategoriaId { get; set; }

    [Required]
    [Column("ubicacion_id")]
    [JsonPropertyName("ubicacion_id")]
    public int UbicacionId { get; set; }

    [Required]
    [Column("estado_id")]
    [JsonPropertyName("estado_id")]
    public int EstadoId { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("titulo")]
    [JsonPropertyName("titulo")]
    public string Titulo { get; set; } = string.Empty;

    [Required]
    [Column("descripcion")]
    [JsonPropertyName("descripcion")]
    public string Descripcion { get; set; } = string.Empty;

    [Column("fecha_reporte")]
    [JsonPropertyName("fecha_reporte")]
    public DateTime FechaReporte { get; set; } = DateTime.UtcNow;

    [Column("latitud")]
    [JsonPropertyName("latitud")]
    public double? Latitud { get; set; }

    [Column("longitud")]
    [JsonPropertyName("longitud")]
    public double? Longitud { get; set; }

    [ForeignKey(nameof(UsuarioId))]
    [JsonPropertyName("usuario")]
    public Usuario? Usuario { get; set; }

    [ForeignKey(nameof(CategoriaId))]
    [JsonPropertyName("categoria")]
    public Categoria? Categoria { get; set; }

    [ForeignKey(nameof(UbicacionId))]
    [JsonPropertyName("ubicacion")]
    public Ubicacion? Ubicacion { get; set; }

    [ForeignKey(nameof(EstadoId))]
    [JsonPropertyName("estado")]
    public Estado? Estado { get; set; }

    [JsonPropertyName("reclamaciones")]
    public ICollection<Reclamacion>? Reclamaciones { get; set; }
}

[Table("reclamaciones")]
public class Reclamacion
{
    [Key]
    [Column("id")]
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [Required]
    [Column("objeto_id")]
    [JsonPropertyName("objeto_id")]
    public int ObjetoId { get; set; }

    [Required]
    [Column("usuario_id")]
    [JsonPropertyName("usuario_id")]
    public int UsuarioId { get; set; }

    [Required]
    [Column("descripcion")]
    [JsonPropertyName("descripcion")]
    public string Descripcion { get; set; } = string.Empty;

    [Column("fecha")]
    [JsonPropertyName("fecha")]
    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    [Required]
    [Column("estado_reclamacion_id")]
    [JsonPropertyName("estado_reclamacion_id")]
    public int EstadoReclamacionId { get; set; }

    [ForeignKey(nameof(ObjetoId))]
    [JsonPropertyName("objeto")]
    public Objeto? Objeto { get; set; }

    [ForeignKey(nameof(UsuarioId))]
    [JsonPropertyName("usuario")]
    public Usuario? Usuario { get; set; }

    [ForeignKey(nameof(EstadoReclamacionId))]
    [JsonPropertyName("estado_reclamacion")]
    public EstadoReclamacion? EstadoReclamacion { get; set; }

    [JsonPropertyName("entrega")]
    public Entrega? Entrega { get; set; }
}

[Table("entregas")]
public class Entrega
{
    [Key]
    [Column("id")]
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [Required]
    [Column("reclamacion_id")]
    [JsonPropertyName("reclamacion_id")]
    public int ReclamacionId { get; set; }

    [Column("fecha")]
    [JsonPropertyName("fecha")]
    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    [MaxLength(500)]
    [Column("observaciones")]
    [JsonPropertyName("observaciones")]
    public string? Observaciones { get; set; }

    [ForeignKey(nameof(ReclamacionId))]
    [JsonPropertyName("reclamacion")]
    public Reclamacion? Reclamacion { get; set; }
}
