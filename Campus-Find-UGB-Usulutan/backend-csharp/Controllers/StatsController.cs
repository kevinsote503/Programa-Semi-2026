using CampusFind.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusFind.Api.Controllers;

[ApiController]
[Route("api")]
public class StatsController : ControllerBase
{
    private readonly CampusFindDbContext _db;
    public StatsController(CampusFindDbContext db) => _db = db;

    [HttpGet("health")]
    public IActionResult Health() => Ok(new
    {
        status = "ok",
        app = "Campus Find API RESTful (C# ASP.NET Core + SQL Server 3FN)",
        motor = "Microsoft SQL Server",
        timestamp = DateTime.UtcNow
    });

    [HttpGet("stats")]
    public async Task<IActionResult> ObtenerEstadisticas()
    {
        var totalObjetos = await _db.Objetos.CountAsync();
        var totalPerdidos = await _db.Objetos.CountAsync(o => o.EstadoId == 1);
        var totalEncontrados = await _db.Objetos.CountAsync(o => o.EstadoId == 2);
        var totalRecuperados = await _db.Objetos.CountAsync(o => o.EstadoId == 3);
        var reclamacionesPendientes = await _db.Reclamaciones.CountAsync(r => r.EstadoReclamacionId == 1);
        var reclamacionesAprobadas = await _db.Reclamaciones.CountAsync(r => r.EstadoReclamacionId == 2);
        var totalEntregas = await _db.Entregas.CountAsync();
        var totalUsuarios = await _db.Usuarios.CountAsync();

        var tasaRecuperacion = totalObjetos > 0 ? (int)Math.Round((double)totalRecuperados / totalObjetos * 100) : 0;

        return Ok(new
        {
            success = true,
            estadisticas = new
            {
                totalObjetos,
                totalPerdidos,
                totalEncontrados,
                totalRecuperados,
                reclamacionesPendientes,
                reclamacionesAprobadas,
                totalEntregas,
                totalUsuarios,
                tasaRecuperacion
            }
        });
    }

    [HttpGet("stats/esquema")]
    public async Task<IActionResult> ObtenerEsquemaNormalizado()
    {
        var tablas = new object[]
        {
            new { nombre = "tipos_usuario", clasePOO = "TipoUsuario (C# EF Core)", formaNormal = "3FN (Catálogo Atómico)", pk = "id (INT IDENTITY PK)", fks = Array.Empty<string>(), columnas = new[] { "id", "nombre (UNIQUE)" }, registros = await _db.TiposUsuario.CountAsync(), descripcion = "Separa los roles (estudiante, docente, personal, administrador) evitando repetir texto en usuarios." },
            new { nombre = "usuarios", clasePOO = "Usuario (C# EF Core)", formaNormal = "3FN (Sin dependencias transitivas)", pk = "id (INT IDENTITY PK)", fks = new[] { "tipo_usuario_id -> tipos_usuario(id) ON DELETE NO ACTION" }, columnas = new[] { "id", "nombre", "correo (UNIQUE)", "contraseña (BCrypt)", "telefono", "tipo_usuario_id", "creado_en" }, registros = await _db.Usuarios.CountAsync(), descripcion = "Miembros de la comunidad universitaria con contraseñas cifradas en BCrypt." },
            new { nombre = "categorias", clasePOO = "Categoria (C# EF Core)", formaNormal = "3FN (Catálogo de Clasificación)", pk = "id (INT IDENTITY PK)", fks = Array.Empty<string>(), columnas = new[] { "id", "nombre (UNIQUE)" }, registros = await _db.Categorias.CountAsync(), descripcion = "Clasificación normalizada de pertenencias." },
            new { nombre = "ubicaciones", clasePOO = "Ubicacion (C# EF Core)", formaNormal = "3FN (Entidad Espacial UGB Usulután)", pk = "id (INT IDENTITY PK)", fks = Array.Empty<string>(), columnas = new[] { "id", "nombre", "edificio", "descripcion", "latitud", "longitud" }, registros = await _db.Ubicaciones.CountAsync(), descripcion = "Aísla atributos de edificio, aula y coordenadas GPS de UGB Usulután." },
            new { nombre = "estados", clasePOO = "Estado (C# EF Core)", formaNormal = "3FN (Catálogo de Ciclo de Vida)", pk = "id (INT IDENTITY PK)", fks = Array.Empty<string>(), columnas = new[] { "id", "nombre (UNIQUE)" }, registros = await _db.Estados.CountAsync(), descripcion = "Estados del objeto: 1 = perdido, 2 = encontrado, 3 = recuperado." },
            new { nombre = "estados_reclamacion", clasePOO = "EstadoReclamacion (C# EF Core)", formaNormal = "3FN (Catálogo de Dictamen)", pk = "id (INT IDENTITY PK)", fks = Array.Empty<string>(), columnas = new[] { "id", "nombre (UNIQUE)" }, registros = await _db.EstadosReclamacion.CountAsync(), descripcion = "Estados de validación: 1 = pendiente, 2 = aprobada, 3 = rechazada." },
            new { nombre = "objetos", clasePOO = "Objeto (C# EF Core)", formaNormal = "3FN (Entidad Central Relacional)", pk = "id (INT IDENTITY PK)", fks = new[] { "usuario_id -> usuarios(id)", "categoria_id -> categorias(id)", "ubicacion_id -> ubicaciones(id)", "estado_id -> estados(id)" }, columnas = new[] { "id", "usuario_id", "categoria_id", "ubicacion_id", "estado_id", "titulo", "descripcion", "fecha_reporte", "latitud", "longitud" }, registros = await _db.Objetos.CountAsync(), descripcion = "Tabla maestra vinculada mediante 4 claves foráneas indexadas." },
            new { nombre = "reclamaciones", clasePOO = "Reclamacion (C# EF Core)", formaNormal = "3FN (Transaccional de Solicitudes)", pk = "id (INT IDENTITY PK)", fks = new[] { "objeto_id -> objetos(id) ON DELETE CASCADE", "usuario_id -> usuarios(id)", "estado_reclamacion_id -> estados_reclamacion(id)" }, columnas = new[] { "id", "objeto_id", "usuario_id", "descripcion", "fecha", "estado_reclamacion_id" }, registros = await _db.Reclamaciones.CountAsync(), descripcion = "Solicitudes de propiedad con evidencias." },
            new { nombre = "entregas", clasePOO = "Entrega (C# EF Core)", formaNormal = "3FN (Acta Oficial 1:1)", pk = "id (INT IDENTITY PK)", fks = new[] { "reclamacion_id (UNIQUE) -> reclamaciones(id) ON DELETE CASCADE" }, columnas = new[] { "id", "reclamacion_id (UNIQUE)", "fecha", "observaciones" }, registros = await _db.Entregas.CountAsync(), descripcion = "Cierre formal de devolución vinculado 1 a 1 con reclamación aprobada." }
        };

        return Ok(new
        {
            success = true,
            motor = "Microsoft SQL Server (3FN + Claves Foráneas)",
            orm = "C# ASP.NET Core + Entity Framework Core",
            totalTablas = tablas.Length,
            tablas
        });
    }
}
