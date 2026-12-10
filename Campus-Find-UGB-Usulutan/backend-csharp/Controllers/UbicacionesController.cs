using System.Text.Json;
using CampusFind.Api.Data;
using CampusFind.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusFind.Api.Controllers;

[ApiController]
[Route("api/ubicaciones")]
public class UbicacionesController : ControllerBase
{
    private readonly CampusFindDbContext _db;
    public UbicacionesController(CampusFindDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] string? texto, [FromQuery] string? edificio)
    {
        var query = _db.Ubicaciones.AsQueryable();

        if (!string.IsNullOrWhiteSpace(edificio) && !edificio.Equals("todos", StringComparison.OrdinalIgnoreCase))
        {
            var ed = edificio.Trim();
            query = query.Where(u => u.Edificio == ed);
        }

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim();
            query = query.Where(u =>
                u.Nombre.Contains(t) ||
                u.Edificio.Contains(t) ||
                (u.Descripcion != null && u.Descripcion.Contains(t)));
        }

        var ubicaciones = await query.OrderBy(u => u.Edificio).ThenBy(u => u.Nombre).ToListAsync();
        return Ok(new { success = true, total = ubicaciones.Count, ubicaciones });
    }

    [Authorize(Roles = "administrador")]
    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] JsonElement body)
    {
        var nombre = GetStr(body, "nombre")?.Trim();
        var edificio = GetStr(body, "edificio")?.Trim();
        var descripcion = GetStr(body, "descripcion")?.Trim() ?? string.Empty;
        var latitud = GetDouble(body, "latitud") ?? 13.34212;
        var longitud = GetDouble(body, "longitud") ?? -88.41797;

        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length < 3 || nombre.Length > 100)
            return BadRequest(new { success = false, mensaje = "El nombre de la ubicación es obligatorio y debe tener entre 3 y 100 caracteres." });

        if (string.IsNullOrWhiteSpace(edificio) || edificio.Length < 2 || edificio.Length > 50)
            return BadRequest(new { success = false, mensaje = "El edificio o facultad es obligatorio y debe tener entre 2 y 50 caracteres." });

        if (await _db.Ubicaciones.AnyAsync(u => u.Nombre == nombre && u.Edificio == edificio))
            return BadRequest(new { success = false, mensaje = "Ya existe una ubicación con ese mismo nombre en el edificio indicado." });

        var nueva = new Ubicacion
        {
            Nombre = nombre,
            Edificio = edificio,
            Descripcion = descripcion,
            Latitud = latitud,
            Longitud = longitud
        };

        _db.Ubicaciones.Add(nueva);
        await _db.SaveChangesAsync();

        return StatusCode(201, new { success = true, mensaje = "Ubicación registrada exitosamente.", ubicacion = nueva });
    }

    [Authorize(Roles = "administrador")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] JsonElement body)
    {
        var ubicacion = await _db.Ubicaciones.FindAsync(id);
        if (ubicacion is null)
            return NotFound(new { success = false, mensaje = "Ubicación no encontrada." });

        if (body.TryGetProperty("nombre", out _))
        {
            var nombre = GetStr(body, "nombre")?.Trim();
            if (string.IsNullOrWhiteSpace(nombre) || nombre.Length < 3 || nombre.Length > 100)
                return BadRequest(new { success = false, mensaje = "El nombre del lugar debe tener entre 3 y 100 caracteres." });
            ubicacion.Nombre = nombre;
        }

        if (body.TryGetProperty("edificio", out _))
        {
            var edificio = GetStr(body, "edificio")?.Trim();
            if (string.IsNullOrWhiteSpace(edificio) || edificio.Length < 2 || edificio.Length > 50)
                return BadRequest(new { success = false, mensaje = "El nombre del edificio debe tener entre 2 y 50 caracteres." });
            ubicacion.Edificio = edificio;
        }

        if (body.TryGetProperty("descripcion", out _))
            ubicacion.Descripcion = GetStr(body, "descripcion")?.Trim() ?? string.Empty;

        var lat = GetDouble(body, "latitud");
        if (lat.HasValue) ubicacion.Latitud = lat.Value;

        var lng = GetDouble(body, "longitud");
        if (lng.HasValue) ubicacion.Longitud = lng.Value;

        await _db.SaveChangesAsync();
        return Ok(new { success = true, mensaje = "Ubicación actualizada correctamente.", ubicacion });
    }

    [Authorize(Roles = "administrador")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var ubicacion = await _db.Ubicaciones.FindAsync(id);
        if (ubicacion is null)
            return NotFound(new { success = false, mensaje = "Ubicación no encontrada." });

        var asociados = await _db.Objetos.CountAsync(o => o.UbicacionId == id);
        if (asociados > 0)
        {
            return BadRequest(new
            {
                success = false,
                mensaje = $"Integridad Referencial (3FN): No se puede eliminar la ubicación \"{ubicacion.Nombre}\" porque tiene {asociados} objeto(s) asociados."
            });
        }

        _db.Ubicaciones.Remove(ubicacion);
        await _db.SaveChangesAsync();
        return Ok(new { success = true, mensaje = "Ubicación eliminada correctamente." });
    }

    private static string? GetStr(JsonElement el, string prop) =>
        el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static double? GetDouble(JsonElement el, string prop)
    {
        if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(prop, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d)) return d;
        if (v.ValueKind == JsonValueKind.String && double.TryParse(v.GetString(), System.Globalization.CultureInfo.InvariantCulture, out var p)) return p;
        return null;
    }
}
