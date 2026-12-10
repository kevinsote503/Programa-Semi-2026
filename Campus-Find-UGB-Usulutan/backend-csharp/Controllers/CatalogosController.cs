using System.Text.Json;
using CampusFind.Api.Data;
using CampusFind.Api.Models;
using CampusFind.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusFind.Api.Controllers;

[ApiController]
[Route("api/catalogos/{tipo}")]
public class CatalogosController : ControllerBase
{
    private readonly CampusFindDbContext _db;
    public CatalogosController(CampusFindDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Listar(string tipo, [FromQuery] string? texto)
    {
        var t = texto?.Trim();
        switch (tipo.ToLowerInvariant())
        {
            case "tipos-usuario":
            {
                var q = _db.TiposUsuario.AsQueryable();
                if (!string.IsNullOrWhiteSpace(t)) q = q.Where(x => x.Nombre.Contains(t));
                var registros = await q.OrderBy(x => x.Id).ToListAsync();
                return Ok(new { success = true, catalogo = tipo, total = registros.Count, registros });
            }
            case "estados":
            {
                var q = _db.Estados.AsQueryable();
                if (!string.IsNullOrWhiteSpace(t)) q = q.Where(x => x.Nombre.Contains(t));
                var registros = await q.OrderBy(x => x.Id).ToListAsync();
                return Ok(new { success = true, catalogo = tipo, total = registros.Count, registros });
            }
            case "estados-reclamacion":
            {
                var q = _db.EstadosReclamacion.AsQueryable();
                if (!string.IsNullOrWhiteSpace(t)) q = q.Where(x => x.Nombre.Contains(t));
                var registros = await q.OrderBy(x => x.Id).ToListAsync();
                return Ok(new { success = true, catalogo = tipo, total = registros.Count, registros });
            }
            default:
                return NotFound(new { success = false, mensaje = "Catálogo no reconocido." });
        }
    }

    [Authorize(Roles = "administrador")]
    [HttpPost]
    public async Task<IActionResult> Crear(string tipo, [FromBody] JsonElement body)
    {
        var nombre = body.TryGetProperty("nombre", out var p) && p.ValueKind == JsonValueKind.String
            ? p.GetString()?.Trim().ToLowerInvariant()
            : null;

        if (!ValidationService.EsCatalogoValido(nombre))
            return BadRequest(new { success = false, mensaje = "El nombre del catálogo debe tener entre 3 y 40 caracteres válidos." });

        switch (tipo.ToLowerInvariant())
        {
            case "tipos-usuario":
                if (await _db.TiposUsuario.AnyAsync(x => x.Nombre == nombre))
                    return BadRequest(new { success = false, mensaje = $"Ya existe un Tipo de Usuario con el nombre \"{nombre}\"." });
                var tu = new TipoUsuario { Nombre = nombre! };
                _db.TiposUsuario.Add(tu);
                await _db.SaveChangesAsync();
                return StatusCode(201, new { success = true, mensaje = "Tipo de Usuario creado correctamente.", registro = tu });

            case "estados":
                if (await _db.Estados.AnyAsync(x => x.Nombre == nombre))
                    return BadRequest(new { success = false, mensaje = $"Ya existe un Estado de Objeto con el nombre \"{nombre}\"." });
                var est = new Estado { Nombre = nombre! };
                _db.Estados.Add(est);
                await _db.SaveChangesAsync();
                return StatusCode(201, new { success = true, mensaje = "Estado de Objeto creado correctamente.", registro = est });

            case "estados-reclamacion":
                if (await _db.EstadosReclamacion.AnyAsync(x => x.Nombre == nombre))
                    return BadRequest(new { success = false, mensaje = $"Ya existe un Estado de Reclamación con el nombre \"{nombre}\"." });
                var er = new EstadoReclamacion { Nombre = nombre! };
                _db.EstadosReclamacion.Add(er);
                await _db.SaveChangesAsync();
                return StatusCode(201, new { success = true, mensaje = "Estado de Reclamación creado correctamente.", registro = er });

            default:
                return NotFound(new { success = false, mensaje = "Catálogo no reconocido." });
        }
    }

    [Authorize(Roles = "administrador")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(string tipo, int id, [FromBody] JsonElement body)
    {
        var nombre = body.TryGetProperty("nombre", out var p) && p.ValueKind == JsonValueKind.String
            ? p.GetString()?.Trim().ToLowerInvariant()
            : null;

        if (!ValidationService.EsCatalogoValido(nombre))
            return BadRequest(new { success = false, mensaje = "El nombre del catálogo debe tener entre 3 y 40 caracteres válidos." });

        switch (tipo.ToLowerInvariant())
        {
            case "tipos-usuario":
                var tu = await _db.TiposUsuario.FindAsync(id);
                if (tu is null) return NotFound(new { success = false, mensaje = "Tipo de Usuario no encontrado." });
                if (await _db.TiposUsuario.AnyAsync(x => x.Nombre == nombre && x.Id != id))
                    return BadRequest(new { success = false, mensaje = "Ya existe otro registro con ese nombre." });
                tu.Nombre = nombre!;
                await _db.SaveChangesAsync();
                return Ok(new { success = true, mensaje = "Tipo de Usuario actualizado correctamente.", registro = tu });

            case "estados":
                var est = await _db.Estados.FindAsync(id);
                if (est is null) return NotFound(new { success = false, mensaje = "Estado de Objeto no encontrado." });
                if (await _db.Estados.AnyAsync(x => x.Nombre == nombre && x.Id != id))
                    return BadRequest(new { success = false, mensaje = "Ya existe otro registro con ese nombre." });
                est.Nombre = nombre!;
                await _db.SaveChangesAsync();
                return Ok(new { success = true, mensaje = "Estado de Objeto actualizado correctamente.", registro = est });

            case "estados-reclamacion":
                var er = await _db.EstadosReclamacion.FindAsync(id);
                if (er is null) return NotFound(new { success = false, mensaje = "Estado de Reclamación no encontrado." });
                if (await _db.EstadosReclamacion.AnyAsync(x => x.Nombre == nombre && x.Id != id))
                    return BadRequest(new { success = false, mensaje = "Ya existe otro registro con ese nombre." });
                er.Nombre = nombre!;
                await _db.SaveChangesAsync();
                return Ok(new { success = true, mensaje = "Estado de Reclamación actualizado correctamente.", registro = er });

            default:
                return NotFound(new { success = false, mensaje = "Catálogo no reconocido." });
        }
    }

    [Authorize(Roles = "administrador")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(string tipo, int id)
    {
        switch (tipo.ToLowerInvariant())
        {
            case "tipos-usuario":
                var tu = await _db.TiposUsuario.FindAsync(id);
                if (tu is null) return NotFound(new { success = false, mensaje = "Tipo de Usuario no encontrado." });
                var refU = await _db.Usuarios.CountAsync(u => u.TipoUsuarioId == id);
                if (refU > 0) return BadRequest(new { success = false, mensaje = $"Integridad Referencial (3FN): Tiene {refU} usuario(s) asociados." });
                _db.TiposUsuario.Remove(tu);
                await _db.SaveChangesAsync();
                return Ok(new { success = true, mensaje = "Tipo de Usuario eliminado correctamente." });

            case "estados":
                var est = await _db.Estados.FindAsync(id);
                if (est is null) return NotFound(new { success = false, mensaje = "Estado de Objeto no encontrado." });
                var refO = await _db.Objetos.CountAsync(o => o.EstadoId == id);
                if (refO > 0) return BadRequest(new { success = false, mensaje = $"Integridad Referencial (3FN): Tiene {refO} objeto(s) asociados." });
                _db.Estados.Remove(est);
                await _db.SaveChangesAsync();
                return Ok(new { success = true, mensaje = "Estado de Objeto eliminado correctamente." });

            case "estados-reclamacion":
                var er = await _db.EstadosReclamacion.FindAsync(id);
                if (er is null) return NotFound(new { success = false, mensaje = "Estado de Reclamación no encontrado." });
                var refR = await _db.Reclamaciones.CountAsync(r => r.EstadoReclamacionId == id);
                if (refR > 0) return BadRequest(new { success = false, mensaje = $"Integridad Referencial (3FN): Tiene {refR} reclamación(es) asociadas." });
                _db.EstadosReclamacion.Remove(er);
                await _db.SaveChangesAsync();
                return Ok(new { success = true, mensaje = "Estado de Reclamación eliminado correctamente." });

            default:
                return NotFound(new { success = false, mensaje = "Catálogo no reconocido." });
        }
    }
}
