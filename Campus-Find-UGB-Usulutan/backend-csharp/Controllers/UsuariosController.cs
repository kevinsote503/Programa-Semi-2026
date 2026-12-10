using System.Text.Json;
using CampusFind.Api.Data;
using CampusFind.Api.Models;
using CampusFind.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusFind.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
[Authorize(Roles = "administrador")]
public class UsuariosController : ControllerBase
{
    private readonly CampusFindDbContext _db;
    public UsuariosController(CampusFindDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] string? texto, [FromQuery] string? tipo_usuario_id)
    {
        var query = _db.Usuarios.Include(u => u.TipoUsuario).AsQueryable();

        if (!string.IsNullOrWhiteSpace(tipo_usuario_id) && int.TryParse(tipo_usuario_id, out var tipoId))
            query = query.Where(u => u.TipoUsuarioId == tipoId);

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim();
            query = query.Where(u =>
                u.Nombre.Contains(t) ||
                u.Correo.Contains(t) ||
                (u.Telefono != null && u.Telefono.Contains(t)));
        }

        var usuarios = await query.OrderByDescending(u => u.Id).ToListAsync();
        return Ok(new { success = true, total = usuarios.Count, usuarios });
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] JsonElement body)
    {
        var nombre = GetStr(body, "nombre")?.Trim();
        var correo = GetStr(body, "correo")?.Trim().ToLowerInvariant();
        var telefono = GetStr(body, "telefono")?.Trim();
        var password = GetStr(body, "contraseña") ?? GetStr(body, "contrasena") ?? GetStr(body, "password");
        var tipoUsuarioId = GetInt(body, "tipo_usuario_id");

        if (!ValidationService.EsNombreValido(nombre))
            return BadRequest(new { success = false, mensaje = "Formato de nombre inválido: debe contener solo letras y espacios (entre 3 y 100 caracteres)." });

        if (!ValidationService.EsCorreoValido(correo))
            return BadRequest(new { success = false, mensaje = "Formato de correo electrónico inválido (ejemplo: usuario@campusfind.edu)." });

        var passwordFinal = !string.IsNullOrWhiteSpace(password) ? password : "password123";
        if (passwordFinal.Length < 6)
            return BadRequest(new { success = false, mensaje = "La contraseña debe tener al menos 6 caracteres." });

        if (!ValidationService.EsTelefonoValido(telefono))
            return BadRequest(new { success = false, mensaje = "Formato de teléfono inválido: use entre 7 y 20 dígitos o signos telefónicos (+, -, paréntesis)." });

        if (tipoUsuarioId is null || !await _db.TiposUsuario.AnyAsync(t => t.Id == tipoUsuarioId.Value))
            return BadRequest(new { success = false, mensaje = "El rol / tipo de usuario seleccionado no existe en la base de datos." });

        if (await _db.Usuarios.AnyAsync(u => u.Correo == correo))
            return BadRequest(new { success = false, mensaje = "Ya existe un usuario registrado con ese correo electrónico." });

        var nuevo = new Usuario
        {
            Nombre = nombre!,
            Correo = correo!,
            Contrasena = BCrypt.Net.BCrypt.HashPassword(passwordFinal, 10),
            Telefono = telefono ?? string.Empty,
            TipoUsuarioId = tipoUsuarioId.Value,
            CreadoEn = DateTime.UtcNow
        };

        _db.Usuarios.Add(nuevo);
        await _db.SaveChangesAsync();

        var completo = await _db.Usuarios.Include(u => u.TipoUsuario).FirstAsync(u => u.Id == nuevo.Id);
        return StatusCode(201, new { success = true, mensaje = "Usuario registrado correctamente.", usuario = completo });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] JsonElement body)
    {
        var usuario = await _db.Usuarios.FindAsync(id);
        if (usuario is null)
            return NotFound(new { success = false, mensaje = "Usuario no encontrado." });

        if (body.TryGetProperty("nombre", out _))
        {
            var nombre = GetStr(body, "nombre")?.Trim();
            if (!ValidationService.EsNombreValido(nombre))
                return BadRequest(new { success = false, mensaje = "Formato de nombre inválido: solo se permiten letras y espacios (3 a 100 caracteres)." });
            usuario.Nombre = nombre!;
        }

        if (body.TryGetProperty("correo", out _))
        {
            var correo = GetStr(body, "correo")?.Trim().ToLowerInvariant();
            if (!ValidationService.EsCorreoValido(correo))
                return BadRequest(new { success = false, mensaje = "Formato de correo electrónico inválido." });
            if (await _db.Usuarios.AnyAsync(u => u.Correo == correo && u.Id != id))
                return BadRequest(new { success = false, mensaje = "Ese correo electrónico ya pertenece a otro usuario registrado." });
            usuario.Correo = correo!;
        }

        if (body.TryGetProperty("telefono", out _))
        {
            var telefono = GetStr(body, "telefono")?.Trim();
            if (!ValidationService.EsTelefonoValido(telefono))
                return BadRequest(new { success = false, mensaje = "Formato de teléfono inválido." });
            usuario.Telefono = telefono ?? string.Empty;
        }

        var tipoId = GetInt(body, "tipo_usuario_id");
        if (tipoId.HasValue)
        {
            if (!await _db.TiposUsuario.AnyAsync(t => t.Id == tipoId.Value))
                return BadRequest(new { success = false, mensaje = "El tipo de usuario seleccionado no es válido." });
            usuario.TipoUsuarioId = tipoId.Value;
        }

        var password = GetStr(body, "contraseña") ?? GetStr(body, "contrasena") ?? GetStr(body, "password");
        if (!string.IsNullOrWhiteSpace(password))
        {
            if (password.Length < 6)
                return BadRequest(new { success = false, mensaje = "La nueva contraseña debe tener al menos 6 caracteres." });
            usuario.Contrasena = BCrypt.Net.BCrypt.HashPassword(password, 10);
        }

        await _db.SaveChangesAsync();
        var actualizado = await _db.Usuarios.Include(u => u.TipoUsuario).FirstAsync(u => u.Id == id);
        return Ok(new { success = true, mensaje = "Usuario actualizado correctamente.", usuario = actualizado });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var currentUserId = JwtService.GetUserId(User);
        if (currentUserId == id)
            return BadRequest(new { success = false, mensaje = "No puedes eliminar tu propia cuenta de administrador activa." });

        var usuario = await _db.Usuarios.FindAsync(id);
        if (usuario is null)
            return NotFound(new { success = false, mensaje = "Usuario no encontrado." });

        var objetosCount = await _db.Objetos.CountAsync(o => o.UsuarioId == id);
        var recCount = await _db.Reclamaciones.CountAsync(r => r.UsuarioId == id);
        if (objetosCount > 0 || recCount > 0)
        {
            return BadRequest(new
            {
                success = false,
                mensaje = $"Integridad Referencial (3FN): No se puede eliminar a \"{usuario.Nombre}\" porque tiene {objetosCount} objeto(s) y {recCount} reclamación(es) asociados."
            });
        }

        _db.Usuarios.Remove(usuario);
        await _db.SaveChangesAsync();
        return Ok(new { success = true, mensaje = "Usuario eliminado correctamente." });
    }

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
