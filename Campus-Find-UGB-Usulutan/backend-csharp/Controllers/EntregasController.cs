using System.Globalization;
using System.Text.Json;
using CampusFind.Api.Data;
using CampusFind.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusFind.Api.Controllers;

[ApiController]
[Route("api/entregas")]
[Authorize(Roles = "administrador")]
public class EntregasController : ControllerBase
{
    private readonly CampusFindDbContext _db;
    public EntregasController(CampusFindDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] string? texto)
    {
        var lista = await _db.Entregas
            .Include(e => e.Reclamacion!).ThenInclude(r => r.Objeto)
            .Include(e => e.Reclamacion!).ThenInclude(r => r.Usuario)
            .Include(e => e.Reclamacion!).ThenInclude(r => r.EstadoReclamacion)
            .OrderByDescending(e => e.Fecha)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim().ToLowerInvariant();
            lista = lista.Where(e =>
                (e.Observaciones?.ToLowerInvariant().Contains(t) ?? false) ||
                (e.Reclamacion?.Objeto?.Titulo.ToLowerInvariant().Contains(t) ?? false) ||
                (e.Reclamacion?.Usuario?.Nombre.ToLowerInvariant().Contains(t) ?? false) ||
                (e.Reclamacion?.Usuario?.Correo.ToLowerInvariant().Contains(t) ?? false) ||
                e.Id.ToString() == t
            ).ToList();
        }

        return Ok(new { success = true, total = lista.Count, entregas = lista.Select(MapEntrega) });
    }

    [HttpPost]
    public async Task<IActionResult> Registrar([FromBody] JsonElement body)
    {
        var recId = GetInt(body, "reclamacion_id");
        var obs = GetStr(body, "observaciones")?.Trim() ?? string.Empty;
        var fechaStr = GetStr(body, "fecha");

        if (recId is null)
            return BadRequest(new { success = false, mensaje = "Debe especificar un ID válido de la reclamación aprobada." });

        if (obs.Length < 10 || obs.Length > 500)
            return BadRequest(new { success = false, mensaje = "Las observaciones del acta de entrega deben tener entre 10 y 500 caracteres." });

        var fechaValidada = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(fechaStr))
        {
            if (!DateTime.TryParse(fechaStr, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
                return BadRequest(new { success = false, mensaje = "Formato de fecha de entrega inválido." });
            fechaValidada = parsed;
        }

        var reclamacion = await _db.Reclamaciones.Include(r => r.Objeto).FirstOrDefaultAsync(r => r.Id == recId.Value);
        if (reclamacion is null)
            return NotFound(new { success = false, mensaje = "Reclamación no encontrada." });

        if (await _db.Entregas.AnyAsync(e => e.ReclamacionId == recId.Value))
            return BadRequest(new { success = false, mensaje = "Ya existe un acta de entrega registrada para esta reclamación (relación 1:1 en 3FN)." });

        if (reclamacion.EstadoReclamacionId != 2)
            reclamacion.EstadoReclamacionId = 2;

        if (reclamacion.Objeto is not null)
            reclamacion.Objeto.EstadoId = 3; // recuperado

        var nueva = new Entrega
        {
            ReclamacionId = recId.Value,
            Fecha = fechaValidada,
            Observaciones = obs
        };

        _db.Entregas.Add(nueva);
        await _db.SaveChangesAsync();

        var completa = await _db.Entregas
            .Include(e => e.Reclamacion!).ThenInclude(r => r.Objeto)
            .Include(e => e.Reclamacion!).ThenInclude(r => r.Usuario)
            .Include(e => e.Reclamacion!).ThenInclude(r => r.EstadoReclamacion)
            .FirstAsync(e => e.Id == nueva.Id);

        return StatusCode(201, new
        {
            success = true,
            mensaje = "Acta de entrega registrada con éxito. El objeto ha sido marcado como recuperado.",
            entrega = MapEntrega(completa)
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] JsonElement body)
    {
        var entrega = await _db.Entregas.FindAsync(id);
        if (entrega is null) return NotFound(new { success = false, mensaje = "Acta de entrega no encontrada." });

        if (body.TryGetProperty("observaciones", out _))
        {
            var obs = GetStr(body, "observaciones")?.Trim() ?? string.Empty;
            if (obs.Length < 10 || obs.Length > 500)
                return BadRequest(new { success = false, mensaje = "Las observaciones deben contener entre 10 y 500 caracteres." });
            entrega.Observaciones = obs;
        }

        var fechaStr = GetStr(body, "fecha");
        if (!string.IsNullOrWhiteSpace(fechaStr))
        {
            if (!DateTime.TryParse(fechaStr, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
                return BadRequest(new { success = false, mensaje = "La fecha de entrega proporcionada no es válida." });
            entrega.Fecha = parsed;
        }

        await _db.SaveChangesAsync();

        var actualizada = await _db.Entregas
            .Include(e => e.Reclamacion!).ThenInclude(r => r.Objeto)
            .Include(e => e.Reclamacion!).ThenInclude(r => r.Usuario)
            .Include(e => e.Reclamacion!).ThenInclude(r => r.EstadoReclamacion)
            .FirstAsync(e => e.Id == id);

        return Ok(new { success = true, mensaje = "Acta de entrega actualizada correctamente.", entrega = MapEntrega(actualizada) });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var entrega = await _db.Entregas.FindAsync(id);
        if (entrega is null) return NotFound(new { success = false, mensaje = "Acta de entrega no encontrada." });

        _db.Entregas.Remove(entrega);
        await _db.SaveChangesAsync();
        return Ok(new { success = true, mensaje = "Acta de entrega eliminada correctamente." });
    }

    private static object MapEntrega(Entrega e) => new
    {
        id = e.Id,
        reclamacion_id = e.ReclamacionId,
        fecha = e.Fecha,
        observaciones = e.Observaciones,
        reclamacion = e.Reclamacion is null ? null : new
        {
            id = e.Reclamacion.Id,
            objeto_id = e.Reclamacion.ObjetoId,
            usuario_id = e.Reclamacion.UsuarioId,
            descripcion = e.Reclamacion.Descripcion,
            objeto = e.Reclamacion.Objeto is null ? null : new { id = e.Reclamacion.Objeto.Id, titulo = e.Reclamacion.Objeto.Titulo },
            usuario = e.Reclamacion.Usuario is null ? null : new { id = e.Reclamacion.Usuario.Id, nombre = e.Reclamacion.Usuario.Nombre, correo = e.Reclamacion.Usuario.Correo, telefono = e.Reclamacion.Usuario.Telefono },
            estado_reclamacion = e.Reclamacion.EstadoReclamacion is null ? null : new { id = e.Reclamacion.EstadoReclamacion.Id, nombre = e.Reclamacion.EstadoReclamacion.Nombre }
        }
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
