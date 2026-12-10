using System.Text.Json;
using CampusFind.Api.Data;
using CampusFind.Api.Models;
using CampusFind.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusFind.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly CampusFindDbContext _db;
    private readonly JwtService _jwt;

    public AuthController(CampusFindDbContext db, JwtService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    [HttpGet("tipos")]
    public async Task<IActionResult> ObtenerTipos()
    {
        var tipos = await _db.TiposUsuario.OrderBy(t => t.Id).ToListAsync();
        return Ok(new { success = true, tipos });
    }

    [HttpPost("registro")]
    public async Task<IActionResult> Registro([FromBody] JsonElement body)
    {
        var nombre = GetString(body, "nombre");
        var correo = GetString(body, "correo");
        var telefono = GetString(body, "telefono");
        var password = GetString(body, "contraseña") ?? GetString(body, "contrasena") ?? GetString(body, "password");
        var tipoUsuarioId = GetInt(body, "tipo_usuario_id");

        if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(correo) ||
            string.IsNullOrWhiteSpace(password) || tipoUsuarioId is null)
        {
            return BadRequest(new
            {
                success = false,
                mensaje = "Todos los campos requeridos deben completarse (nombre, correo, contraseña, tipo_usuario_id)."
            });
        }

        if (!ValidationService.EsNombreValido(nombre))
            return BadRequest(new { success = false, mensaje = "El nombre debe tener entre 3 y 100 caracteres alfabéticos válidos." });

        if (!ValidationService.EsCorreoValido(correo))
            return BadRequest(new { success = false, mensaje = "El formato del correo electrónico no es válido." });

        if (password.Length < 6)
            return BadRequest(new { success = false, mensaje = "La contraseña debe contener al menos 6 caracteres." });

        if (!ValidationService.EsTelefonoValido(telefono))
            return BadRequest(new { success = false, mensaje = "El formato del teléfono no es válido." });

        var correoLimpio = correo.Trim().ToLowerInvariant();
        if (await _db.Usuarios.AnyAsync(u => u.Correo == correoLimpio))
            return BadRequest(new { success = false, mensaje = "El correo electrónico ya está registrado en el sistema." });

        var tipoValido = await _db.TiposUsuario.FindAsync(tipoUsuarioId.Value);
        if (tipoValido is null)
            return BadRequest(new { success = false, mensaje = "El tipo de usuario seleccionado no es válido." });

        var nuevoUsuario = new Usuario
        {
            Nombre = nombre.Trim(),
            Correo = correoLimpio,
            Contrasena = BCrypt.Net.BCrypt.HashPassword(password, 10),
            Telefono = telefono?.Trim() ?? string.Empty,
            TipoUsuarioId = tipoUsuarioId.Value,
            CreadoEn = DateTime.UtcNow
        };

        _db.Usuarios.Add(nuevoUsuario);
        await _db.SaveChangesAsync();

        var token = _jwt.GenerateToken(nuevoUsuario, tipoValido.Nombre);

        return StatusCode(201, new
        {
            success = true,
            mensaje = "Usuario registrado exitosamente en Campus Find (C# + SQL Server).",
            token,
            usuario = new
            {
                id = nuevoUsuario.Id,
                nombre = nuevoUsuario.Nombre,
                correo = nuevoUsuario.Correo,
                telefono = nuevoUsuario.Telefono,
                tipo_usuario_id = nuevoUsuario.TipoUsuarioId,
                rol = tipoValido.Nombre
            }
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] JsonElement body)
    {
        var correo = GetString(body, "correo");
        var password = GetString(body, "contraseña") ?? GetString(body, "contrasena") ?? GetString(body, "password");

        if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(password))
            return BadRequest(new { success = false, mensaje = "Debe ingresar correo y contraseña." });

        var correoLimpio = correo.Trim().ToLowerInvariant();
        var usuario = await _db.Usuarios
            .Include(u => u.TipoUsuario)
            .FirstOrDefaultAsync(u => u.Correo == correoLimpio);

        if (usuario is null || !BCrypt.Net.BCrypt.Verify(password, usuario.Contrasena))
        {
            return Unauthorized(new
            {
                success = false,
                mensaje = "Credenciales inválidas: correo no registrado o contraseña incorrecta."
            });
        }

        var rol = usuario.TipoUsuario?.Nombre ?? "estudiante";
        var token = _jwt.GenerateToken(usuario, rol);

        return Ok(new
        {
            success = true,
            mensaje = "Inicio de sesión exitoso.",
            token,
            usuario = new
            {
                id = usuario.Id,
                nombre = usuario.Nombre,
                correo = usuario.Correo,
                telefono = usuario.Telefono,
                tipo_usuario_id = usuario.TipoUsuarioId,
                rol
            }
        });
    }

    [Authorize]
    [HttpGet("perfil")]
    public async Task<IActionResult> Perfil()
    {
        var userId = JwtService.GetUserId(User);
        if (userId is null)
            return Unauthorized(new { success = false, mensaje = "No autenticado." });

        var usuario = await _db.Usuarios
            .Include(u => u.TipoUsuario)
            .FirstOrDefaultAsync(u => u.Id == userId.Value);

        if (usuario is null)
            return NotFound(new { success = false, mensaje = "Usuario no encontrado." });

        return Ok(new
        {
            success = true,
            usuario = new
            {
                id = usuario.Id,
                nombre = usuario.Nombre,
                correo = usuario.Correo,
                telefono = usuario.Telefono,
                tipo_usuario_id = usuario.TipoUsuarioId,
                rol = usuario.TipoUsuario?.Nombre ?? "estudiante"
            }
        });
    }

    private static string? GetString(JsonElement el, string prop) =>
        el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;

    private static int? GetInt(JsonElement el, string prop)
    {
        if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(prop, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i)) return i;
        if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), out var p)) return p;
        return null;
    }
}
