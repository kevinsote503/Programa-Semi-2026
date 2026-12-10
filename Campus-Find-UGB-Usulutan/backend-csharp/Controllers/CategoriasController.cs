using System.Text.Json;
using CampusFind.Api.Data;
using CampusFind.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusFind.Api.Controllers;

[ApiController]
[Route("api/categorias")]
public class CategoriasController : ControllerBase
{
    private readonly CampusFindDbContext _db;
    public CategoriasController(CampusFindDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] string? texto)
    {
        var query = _db.Categorias.AsQueryable();
        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim();
            query = query.Where(c => c.Nombre.Contains(t));
        }

        var categorias = await query.OrderBy(c => c.Nombre).ToListAsync();
        return Ok(new { success = true, total = categorias.Count, categorias });
    }

    [Authorize(Roles = "administrador")]
    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] JsonElement body)
    {
        var nombre = body.TryGetProperty("nombre", out var p) && p.ValueKind == JsonValueKind.String ? p.GetString()?.Trim() : null;
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length < 3 || nombre.Length > 50)
            return BadRequest(new { success = false, mensaje = "El nombre de la categoría debe tener entre 3 y 50 caracteres." });

        if (await _db.Categorias.AnyAsync(c => c.Nombre == nombre))
            return BadRequest(new { success = false, mensaje = "Ya existe una categoría con ese nombre." });

        var nueva = new Categoria { Nombre = nombre };
        _db.Categorias.Add(nueva);
        await _db.SaveChangesAsync();

        return StatusCode(201, new { success = true, mensaje = "Categoría creada exitosamente.", categoria = nueva });
    }

    [Authorize(Roles = "administrador")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] JsonElement body)
    {
        var categoria = await _db.Categorias.FindAsync(id);
        if (categoria is null)
            return NotFound(new { success = false, mensaje = "Categoría no encontrada." });

        var nombre = body.TryGetProperty("nombre", out var p) && p.ValueKind == JsonValueKind.String ? p.GetString()?.Trim() : null;
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length < 3 || nombre.Length > 50)
            return BadRequest(new { success = false, mensaje = "El nombre de la categoría debe tener entre 3 y 50 caracteres." });

        if (await _db.Categorias.AnyAsync(c => c.Nombre == nombre && c.Id != id))
            return BadRequest(new { success = false, mensaje = "Ya existe otra categoría con ese nombre." });

        categoria.Nombre = nombre;
        await _db.SaveChangesAsync();

        return Ok(new { success = true, mensaje = "Categoría actualizada correctamente.", categoria });
    }

    [Authorize(Roles = "administrador")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var categoria = await _db.Categorias.FindAsync(id);
        if (categoria is null)
            return NotFound(new { success = false, mensaje = "Categoría no encontrada." });

        var asociados = await _db.Objetos.CountAsync(o => o.CategoriaId == id);
        if (asociados > 0)
        {
            return BadRequest(new
            {
                success = false,
                mensaje = $"Integridad Referencial (3FN): No se puede eliminar la categoría \"{categoria.Nombre}\" porque tiene {asociados} objeto(s) asociados."
            });
        }

        _db.Categorias.Remove(categoria);
        await _db.SaveChangesAsync();
        return Ok(new { success = true, mensaje = "Categoría eliminada correctamente." });
    }
}
