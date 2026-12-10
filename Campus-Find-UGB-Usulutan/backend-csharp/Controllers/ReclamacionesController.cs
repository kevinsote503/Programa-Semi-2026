using System.Text.Json;
using CampusFind.Api.Data;
using CampusFind.Api.Models;
using CampusFind.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusFind.Api.Controllers;

[ApiController]
[Route("api/reclamaciones")]
[Authorize]
public class ReclamacionesController : ControllerBase
{
    private readonly CampusFindDbContext _db;
    public ReclamacionesController(CampusFindDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] string? texto, [FromQuery] string? estado_reclamacion_id)
    {
        var userId = JwtService.GetUserId(User);
        if (userId is null) return Unauthorized(new { success = false, mensaje = "No autenticado." });

        var query = _db.Reclamaciones
            .Include(r => r.Objeto!).ThenInclude(o => o.Categoria)
            .Include(r => r.Objeto!).ThenInclude(o => o.Ubicacion)
            .Include(r => r.Objeto!).ThenInclude(o => o.Estado)
            .Include(r => r.Usuario)
            .Include(r => r.EstadoReclamacion)
            .Include(r => r.Entrega)
            .AsQueryable();

        if (!JwtService.IsAdmin(User))
            query = query.Where(r => r.UsuarioId == userId.Value);

        if (!string.IsNullOrWhiteSpace(estado_reclamacion_id) && int.TryParse(estado_reclamacion_id, out var estId))
            query = query.Where(r => r.EstadoReclamacionId == estId);

        var lista = await query.OrderByDescending(r => r.Fecha).ToListAsync();

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim().ToLowerInvariant();
            lista = lista.Where(r =>
                r.Descripcion.ToLowerInvariant().Contains(t) ||
                (r.Objeto?.Titulo.ToLowerInvariant().Contains(t) ?? false) ||
                (r.Usuario?.Nombre.ToLowerInvariant().Contains(t) ?? false) ||
                (r.Usuario?.Correo.ToLowerInvariant().Contains(t) ?? false) ||
                r.Id.ToString() == t
            ).ToList();
        }

        return Ok(new { success = true, total = lista.Count, reclamaciones = lista.Select(MapReclamacion) });
    }

    [HttpGet("mis-reclamaciones")]
    public async Task<IActionResult> MisReclamaciones()
    {
        var userId = JwtService.GetUserId(User);
        if (userId is null) return Unauthorized(new { success = false, mensaje = "No autenticado." });

        var lista = await _db.Reclamaciones
            .Where(r => r.UsuarioId == userId.Value)
            .Include(r => r.Objeto!).ThenInclude(o => o.Categoria)
            .Include(r => r.Objeto!).ThenInclude(o => o.Ubicacion)
            .Include(r => r.Objeto!).ThenInclude(o => o.Estado)
            .Include(r => r.EstadoReclamacion)
            .Include(r => r.Entrega)
            .OrderByDescending(r => r.Fecha)
            .ToListAsync();

        return Ok(new { success = true, total = lista.Count, reclamaciones = lista.Select(MapReclamacion) });
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] JsonElement body)
    {
        var userId = JwtService.GetUserId(User);
        if (userId is null) return Unauthorized(new { success = false, mensaje = "Debe iniciar sesión para reclamar un objeto." });

        var objetoId = GetInt(body, "objeto_id");
        var descripcion = GetStr(body, "descripcion")?.Trim();

        if (objetoId is null || string.IsNullOrWhiteSpace(descripcion) || descripcion.Length < 10)
        {
            return BadRequest(new
            {
                success = false,
                mensaje = "Debe proporcionar el objeto y una descripción detallada que demuestre que el objeto le pertenece (mínimo 10 caracteres)."
            });
        }

        var objeto = await _db.Objetos.FindAsync(objetoId.Value);
        if (objeto is null)
            return NotFound(new { success = false, mensaje = "El objeto especificado no existe." });

        if (objeto.UsuarioId == userId.Value && !JwtService.IsAdmin(User))
            return BadRequest(new { success = false, mensaje = "No puedes enviar una reclamación sobre un objeto que tú mismo reportaste." });

        if (await _db.Reclamaciones.AnyAsync(r => r.ObjetoId == objetoId.Value && r.UsuarioId == userId.Value && r.EstadoReclamacionId == 1))
            return BadRequest(new { success = false, mensaje = "Ya tienes una solicitud de reclamación pendiente de revisión para este objeto." });

        var nueva = new Reclamacion
        {
            ObjetoId = objetoId.Value,
            UsuarioId = userId.Value,
            Descripcion = descripcion,
            EstadoReclamacionId = 1,
            Fecha = DateTime.UtcNow
        };

        _db.Reclamaciones.Add(nueva);
        await _db.SaveChangesAsync();

        var completa = await _db.Reclamaciones
            .Include(r => r.Objeto)
            .Include(r => r.EstadoReclamacion)
            .FirstAsync(r => r.Id == nueva.Id);

        return StatusCode(201, new
        {
            success = true,
            mensaje = "Tu solicitud de reclamación ha sido enviada. El administrador revisará las evidencias.",
            reclamacion = MapReclamacion(completa)
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] JsonElement body)
    {
        var userId = JwtService.GetUserId(User);
        if (userId is null) return Unauthorized(new { success = false, mensaje = "No autenticado." });

        var reclamacion = await _db.Reclamaciones.Include(r => r.Objeto).FirstOrDefaultAsync(r => r.Id == id);
        if (reclamacion is null) return NotFound(new { success = false, mensaje = "Reclamación no encontrada." });

        var esAdmin = JwtService.IsAdmin(User);
        if (!esAdmin && reclamacion.UsuarioId != userId.Value)
            return StatusCode(403, new { success = false, mensaje = "No tienes permisos para modificar esta reclamación." });

        if (body.TryGetProperty("descripcion", out _))
        {
            var desc = GetStr(body, "descripcion")?.Trim();
            if (string.IsNullOrWhiteSpace(desc) || desc.Length < 10)
                return BadRequest(new { success = false, mensaje = "La descripción de evidencias debe tener al menos 10 caracteres." });
            reclamacion.Descripcion = desc;
        }

        var estadoRecId = GetInt(body, "estado_reclamacion_id");
        if (estadoRecId.HasValue)
        {
            if (!esAdmin)
                return StatusCode(403, new { success = false, mensaje = "Solo el administrador puede cambiar el dictamen de una reclamación." });
            if (!await _db.EstadosReclamacion.AnyAsync(e => e.Id == estadoRecId.Value))
                return BadRequest(new { success = false, mensaje = "Estado de reclamación inválido." });
            reclamacion.EstadoReclamacionId = estadoRecId.Value;
        }

        await _db.SaveChangesAsync();

        var actualizada = await _db.Reclamaciones
            .Include(r => r.Objeto!).ThenInclude(o => o.Categoria)
            .Include(r => r.Objeto!).ThenInclude(o => o.Ubicacion)
            .Include(r => r.Objeto!).ThenInclude(o => o.Estado)
            .Include(r => r.Usuario)
            .Include(r => r.EstadoReclamacion)
            .Include(r => r.Entrega)
            .FirstAsync(r => r.Id == id);

        return Ok(new { success = true, mensaje = "Reclamación actualizada correctamente.", reclamacion = MapReclamacion(actualizada) });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var userId = JwtService.GetUserId(User);
        if (userId is null) return Unauthorized(new { success = false, mensaje = "No autenticado." });

        var reclamacion = await _db.Reclamaciones.FindAsync(id);
        if (reclamacion is null) return NotFound(new { success = false, mensaje = "Reclamación no encontrada." });

        if (!JwtService.IsAdmin(User) && reclamacion.UsuarioId != userId.Value)
            return StatusCode(403, new { success = false, mensaje = "No tienes permisos para eliminar esta reclamación." });

        _db.Reclamaciones.Remove(reclamacion);
        await _db.SaveChangesAsync();
        return Ok(new { success = true, mensaje = "Reclamación eliminada correctamente." });
    }

    private static object MapReclamacion(Reclamacion r) => new
    {
        id = r.Id,
        objeto_id = r.ObjetoId,
        usuario_id = r.UsuarioId,
        descripcion = r.Descripcion,
        fecha = r.Fecha,
        estado_reclamacion_id = r.EstadoReclamacionId,
        objeto = r.Objeto is null ? null : new
        {
            id = r.Objeto.Id,
            titulo = r.Objeto.Titulo,
            descripcion = r.Objeto.Descripcion,
            estado_id = r.Objeto.EstadoId,
            categoria = r.Objeto.Categoria is null ? null : new { id = r.Objeto.Categoria.Id, nombre = r.Objeto.Categoria.Nombre },
            ubicacion = r.Objeto.Ubicacion is null ? null : new { id = r.Objeto.Ubicacion.Id, nombre = r.Objeto.Ubicacion.Nombre, edificio = r.Objeto.Ubicacion.Edificio },
            estado = r.Objeto.Estado is null ? null : new { id = r.Objeto.Estado.Id, nombre = r.Objeto.Estado.Nombre }
        },
        usuario = r.Usuario is null ? null : new { id = r.Usuario.Id, nombre = r.Usuario.Nombre, correo = r.Usuario.Correo, telefono = r.Usuario.Telefono },
        estado_reclamacion = r.EstadoReclamacion is null ? null : new { id = r.EstadoReclamacion.Id, nombre = r.EstadoReclamacion.Nombre },
        entrega = r.Entrega is null ? null : new { id = r.Entrega.Id, reclamacion_id = r.Entrega.ReclamacionId, fecha = r.Entrega.Fecha, observaciones = r.Entrega.Observaciones }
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
}
