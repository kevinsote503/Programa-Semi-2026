using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusFind.Api.Data;
using CampusFind.Api.Models;
using CampusFind.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusFind.Api.Controllers;

[ApiController]
[Route("api/objetos")]
public class ObjetosController : ControllerBase
{
    private readonly CampusFindDbContext _db;
    public ObjetosController(CampusFindDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] int limite = 50, [FromQuery] string? estado = null)
    {
        var query = _db.Objetos
            .Include(o => o.Categoria)
            .Include(o => o.Ubicacion)
            .Include(o => o.Estado)
            .Include(o => o.Usuario)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(estado) && int.TryParse(estado, out var estadoId))
            query = query.Where(o => o.EstadoId == estadoId);

        var objetos = await query
            .OrderByDescending(o => o.FechaReporte)
            .Take(Math.Clamp(limite, 1, 500))
            .ToListAsync();

        return Ok(new { success = true, total = objetos.Count, objetos = objetos.Select(MapObjeto) });
    }

    [HttpGet("buscar")]
    public async Task<IActionResult> Buscar(
        [FromQuery] string? categoria,
        [FromQuery] string? ubicacion,
        [FromQuery] string? estado,
        [FromQuery] string? texto)
    {
        var query = _db.Objetos
            .Include(o => o.Categoria)
            .Include(o => o.Ubicacion)
            .Include(o => o.Estado)
            .Include(o => o.Usuario)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(categoria) && int.TryParse(categoria, out var catId))
            query = query.Where(o => o.CategoriaId == catId);

        if (!string.IsNullOrWhiteSpace(ubicacion) && int.TryParse(ubicacion, out var ubiId))
            query = query.Where(o => o.UbicacionId == ubiId);

        if (!string.IsNullOrWhiteSpace(estado) && int.TryParse(estado, out var estId))
            query = query.Where(o => o.EstadoId == estId);

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim();
            query = query.Where(o => o.Titulo.Contains(t) || o.Descripcion.Contains(t));
        }

        var objetos = await query.OrderByDescending(o => o.FechaReporte).ToListAsync();
        return Ok(new { success = true, total = objetos.Count, objetos = objetos.Select(MapObjeto) });
    }

    [Authorize]
    [HttpGet("mis-reportes")]
    public async Task<IActionResult> MisReportes()
    {
        var userId = JwtService.GetUserId(User);
        if (userId is null) return Unauthorized(new { success = false, mensaje = "No autenticado." });

        var objetos = await _db.Objetos
            .Where(o => o.UsuarioId == userId.Value)
            .Include(o => o.Categoria)
            .Include(o => o.Ubicacion)
            .Include(o => o.Estado)
            .Include(o => o.Reclamaciones!)
                .ThenInclude(r => r.EstadoReclamacion)
            .Include(o => o.Reclamaciones!)
                .ThenInclude(r => r.Usuario)
            .OrderByDescending(o => o.FechaReporte)
            .ToListAsync();

        return Ok(new { success = true, total = objetos.Count, objetos = objetos.Select(MapObjetoConReclamaciones) });
    }

    [HttpGet("coincidencias")]
    public async Task<IActionResult> Coincidencias(
        [FromQuery] int? categoria_id,
        [FromQuery] int? ubicacion_id,
        [FromQuery] int? estado_id,
        [FromQuery] string? titulo)
    {
        if (categoria_id is null || estado_id is null)
            return BadRequest(new { success = false, mensaje = "Se requieren al menos categoria_id y estado_id para calcular coincidencias." });

        var estadoBuscado = estado_id.Value switch
        {
            1 => 2,
            2 => 1,
            _ => 0
        };

        if (estadoBuscado == 0)
            return Ok(new { success = true, coincidencias = Array.Empty<object>() });

        var candidatos = await _db.Objetos
            .Where(o => o.EstadoId == estadoBuscado && o.CategoriaId == categoria_id.Value)
            .Include(o => o.Categoria)
            .Include(o => o.Ubicacion)
            .Include(o => o.Estado)
            .OrderByDescending(o => o.FechaReporte)
            .ToListAsync();

        var palabras = string.IsNullOrWhiteSpace(titulo)
            ? Array.Empty<string>()
            : Regex.Replace(titulo.ToLowerInvariant(), @"[^\w\s]", "")
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(p => p.Length >= 4)
                .ToArray();

        if (ubicacion_id.HasValue || palabras.Length > 0)
        {
            candidatos = candidatos.Where(o =>
                (ubicacion_id.HasValue && o.UbicacionId == ubicacion_id.Value) ||
                palabras.Any(p =>
                    o.Titulo.Contains(p, StringComparison.OrdinalIgnoreCase) ||
                    o.Descripcion.Contains(p, StringComparison.OrdinalIgnoreCase))
            ).ToList();
        }

        var top = candidatos.Take(6).Select(MapObjeto).ToList();
        return Ok(new { success = true, total = top.Count, coincidencias = top });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> ObtenerPorId(int id)
    {
        var objeto = await _db.Objetos
            .Include(o => o.Categoria)
            .Include(o => o.Ubicacion)
            .Include(o => o.Estado)
            .Include(o => o.Usuario)
            .Include(o => o.Reclamaciones!)
                .ThenInclude(r => r.EstadoReclamacion)
            .Include(o => o.Reclamaciones!)
                .ThenInclude(r => r.Usuario)
            .Include(o => o.Reclamaciones!)
                .ThenInclude(r => r.Entrega)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (objeto is null)
            return NotFound(new { success = false, mensaje = "Objeto no encontrado." });

        return Ok(new { success = true, objeto = MapObjetoConReclamaciones(objeto) });
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] JsonElement body)
    {
        var userId = JwtService.GetUserId(User);
        if (userId is null) return Unauthorized(new { success = false, mensaje = "Debe iniciar sesión para reportar un objeto." });

        var categoriaId = GetInt(body, "categoria_id");
        var ubicacionId = GetInt(body, "ubicacion_id");
        var estadoId = GetInt(body, "estado_id");
        var titulo = GetStr(body, "titulo")?.Trim();
        var descripcion = GetStr(body, "descripcion")?.Trim();
        var fechaStr = GetStr(body, "fecha_reporte");
        var latitud = GetDouble(body, "latitud");
        var longitud = GetDouble(body, "longitud");

        if (categoriaId is null || ubicacionId is null || estadoId is null ||
            string.IsNullOrWhiteSpace(titulo) || string.IsNullOrWhiteSpace(descripcion))
        {
            return BadRequest(new { success = false, mensaje = "Todos los campos requeridos deben ser completados (categoria, ubicacion, estado, titulo, descripcion)." });
        }

        if (titulo.Length < 4 || titulo.Length > 150)
            return BadRequest(new { success = false, mensaje = "El título del objeto debe contener entre 4 y 150 caracteres." });

        if (descripcion.Length < 10)
            return BadRequest(new { success = false, mensaje = "La descripción detallada debe contener al menos 10 caracteres." });

        var fechaValidada = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(fechaStr))
        {
            if (!DateTime.TryParse(fechaStr, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
                return BadRequest(new { success = false, mensaje = "El formato de la fecha de reporte no es válido." });
            if (parsed > DateTime.UtcNow.AddDays(1).Date.AddDays(1))
                return BadRequest(new { success = false, mensaje = "La fecha del reporte no puede ser una fecha futura." });
            fechaValidada = parsed;
        }

        var cat = await _db.Categorias.FindAsync(categoriaId.Value);
        var ubi = await _db.Ubicaciones.FindAsync(ubicacionId.Value);
        var est = await _db.Estados.FindAsync(estadoId.Value);

        if (cat is null || ubi is null || est is null)
            return BadRequest(new { success = false, mensaje = "Categoría, ubicación o estado seleccionado no válido." });

        var nuevo = new Objeto
        {
            UsuarioId = userId.Value,
            CategoriaId = categoriaId.Value,
            UbicacionId = ubicacionId.Value,
            EstadoId = estadoId.Value,
            Titulo = titulo,
            Descripcion = descripcion,
            FechaReporte = fechaValidada,
            Latitud = latitud ?? ubi.Latitud ?? 13.34212,
            Longitud = longitud ?? ubi.Longitud ?? -88.41797
        };

        _db.Objetos.Add(nuevo);
        await _db.SaveChangesAsync();

        var completo = await _db.Objetos
            .Include(o => o.Categoria)
            .Include(o => o.Ubicacion)
            .Include(o => o.Estado)
            .Include(o => o.Usuario)
            .FirstAsync(o => o.Id == nuevo.Id);

        return StatusCode(201, new { success = true, mensaje = "Objeto reportado exitosamente.", objeto = MapObjeto(completo) });
    }

    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] JsonElement body)
    {
        var userId = JwtService.GetUserId(User);
        if (userId is null) return Unauthorized(new { success = false, mensaje = "No autenticado." });

        var objeto = await _db.Objetos.FindAsync(id);
        if (objeto is null) return NotFound(new { success = false, mensaje = "Objeto no encontrado." });

        if (!JwtService.IsAdmin(User) && objeto.UsuarioId != userId.Value)
            return StatusCode(403, new { success = false, mensaje = "No tienes permisos para editar este reporte." });

        var titulo = GetStr(body, "titulo")?.Trim();
        if (body.TryGetProperty("titulo", out _))
        {
            if (string.IsNullOrWhiteSpace(titulo) || titulo.Length < 4 || titulo.Length > 150)
                return BadRequest(new { success = false, mensaje = "El título del objeto debe contener entre 4 y 150 caracteres." });
            objeto.Titulo = titulo;
        }

        var descripcion = GetStr(body, "descripcion")?.Trim();
        if (body.TryGetProperty("descripcion", out _))
        {
            if (string.IsNullOrWhiteSpace(descripcion) || descripcion.Length < 10)
                return BadRequest(new { success = false, mensaje = "La descripción detallada debe contener al menos 10 caracteres." });
            objeto.Descripcion = descripcion;
        }

        var catId = GetInt(body, "categoria_id");
        if (catId.HasValue)
        {
            if (!await _db.Categorias.AnyAsync(c => c.Id == catId.Value))
                return BadRequest(new { success = false, mensaje = "Categoría no válida." });
            objeto.CategoriaId = catId.Value;
        }

        var ubiId = GetInt(body, "ubicacion_id");
        if (ubiId.HasValue)
        {
            if (!await _db.Ubicaciones.AnyAsync(u => u.Id == ubiId.Value))
                return BadRequest(new { success = false, mensaje = "Ubicación no válida." });
            objeto.UbicacionId = ubiId.Value;
        }

        var estId = GetInt(body, "estado_id");
        if (estId.HasValue)
        {
            if (!await _db.Estados.AnyAsync(e => e.Id == estId.Value))
                return BadRequest(new { success = false, mensaje = "Estado no válido." });
            objeto.EstadoId = estId.Value;
        }

        var fechaStr = GetStr(body, "fecha_reporte");
        if (!string.IsNullOrWhiteSpace(fechaStr) && DateTime.TryParse(fechaStr, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsedFecha))
            objeto.FechaReporte = parsedFecha;

        var lat = GetDouble(body, "latitud");
        if (lat.HasValue) objeto.Latitud = lat.Value;

        var lng = GetDouble(body, "longitud");
        if (lng.HasValue) objeto.Longitud = lng.Value;

        await _db.SaveChangesAsync();

        var actualizado = await _db.Objetos
            .Include(o => o.Categoria)
            .Include(o => o.Ubicacion)
            .Include(o => o.Estado)
            .Include(o => o.Usuario)
            .FirstAsync(o => o.Id == id);

        return Ok(new { success = true, mensaje = "Objeto actualizado correctamente.", objeto = MapObjeto(actualizado) });
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var userId = JwtService.GetUserId(User);
        if (userId is null) return Unauthorized(new { success = false, mensaje = "No autenticado." });

        var objeto = await _db.Objetos.FindAsync(id);
        if (objeto is null) return NotFound(new { success = false, mensaje = "Objeto no encontrado." });

        if (!JwtService.IsAdmin(User) && objeto.UsuarioId != userId.Value)
            return StatusCode(403, new { success = false, mensaje = "No tienes permisos para eliminar este reporte." });

        _db.Objetos.Remove(objeto);
        await _db.SaveChangesAsync();
        return Ok(new { success = true, mensaje = "Objeto eliminado correctamente." });
    }

    private static object MapObjeto(Objeto o) => new
    {
        id = o.Id,
        usuario_id = o.UsuarioId,
        categoria_id = o.CategoriaId,
        ubicacion_id = o.UbicacionId,
        estado_id = o.EstadoId,
        titulo = o.Titulo,
        descripcion = o.Descripcion,
        fecha_reporte = o.FechaReporte,
        latitud = o.Latitud,
        longitud = o.Longitud,
        categoria = o.Categoria is null ? null : new { id = o.Categoria.Id, nombre = o.Categoria.Nombre },
        ubicacion = o.Ubicacion is null ? null : new { id = o.Ubicacion.Id, nombre = o.Ubicacion.Nombre, edificio = o.Ubicacion.Edificio, descripcion = o.Ubicacion.Descripcion, latitud = o.Ubicacion.Latitud, longitud = o.Ubicacion.Longitud },
        estado = o.Estado is null ? null : new { id = o.Estado.Id, nombre = o.Estado.Nombre },
        usuario = o.Usuario is null ? null : new { id = o.Usuario.Id, nombre = o.Usuario.Nombre, correo = o.Usuario.Correo, telefono = o.Usuario.Telefono }
    };

    private static object MapObjetoConReclamaciones(Objeto o) => new
    {
        id = o.Id,
        usuario_id = o.UsuarioId,
        categoria_id = o.CategoriaId,
        ubicacion_id = o.UbicacionId,
        estado_id = o.EstadoId,
        titulo = o.Titulo,
        descripcion = o.Descripcion,
        fecha_reporte = o.FechaReporte,
        latitud = o.Latitud,
        longitud = o.Longitud,
        categoria = o.Categoria is null ? null : new { id = o.Categoria.Id, nombre = o.Categoria.Nombre },
        ubicacion = o.Ubicacion is null ? null : new { id = o.Ubicacion.Id, nombre = o.Ubicacion.Nombre, edificio = o.Ubicacion.Edificio, descripcion = o.Ubicacion.Descripcion, latitud = o.Ubicacion.Latitud, longitud = o.Ubicacion.Longitud },
        estado = o.Estado is null ? null : new { id = o.Estado.Id, nombre = o.Estado.Nombre },
        usuario = o.Usuario is null ? null : new { id = o.Usuario.Id, nombre = o.Usuario.Nombre, correo = o.Usuario.Correo, telefono = o.Usuario.Telefono },
        reclamaciones = (o.Reclamaciones ?? Enumerable.Empty<Reclamacion>()).Select(r => new
        {
            id = r.Id,
            objeto_id = r.ObjetoId,
            usuario_id = r.UsuarioId,
            descripcion = r.Descripcion,
            fecha = r.Fecha,
            estado_reclamacion_id = r.EstadoReclamacionId,
            estado_reclamacion = r.EstadoReclamacion is null ? null : new { id = r.EstadoReclamacion.Id, nombre = r.EstadoReclamacion.Nombre },
            usuario = r.Usuario is null ? null : new { id = r.Usuario.Id, nombre = r.Usuario.Nombre, correo = r.Usuario.Correo, telefono = r.Usuario.Telefono },
            entrega = r.Entrega is null ? null : new { id = r.Entrega.Id, reclamacion_id = r.Entrega.ReclamacionId, fecha = r.Entrega.Fecha, observaciones = r.Entrega.Observaciones }
        })
    };

    private static string? GetStr(JsonElement el, string prop) =>
        el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int? GetInt(JsonElement el, string prop)
    {
        if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(prop, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i)) return i;
        if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), out var p)) return p;
        return null;
    }

    private static double? GetDouble(JsonElement el, string prop)
    {
        if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(prop, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d)) return d;
        if (v.ValueKind == JsonValueKind.String && double.TryParse(v.GetString(), CultureInfo.InvariantCulture, out var p)) return p;
        return null;
    }
}
