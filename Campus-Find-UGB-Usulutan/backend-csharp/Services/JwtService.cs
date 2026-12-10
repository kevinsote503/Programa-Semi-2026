using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CampusFind.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace CampusFind.Api.Services;

public class JwtService
{
    private readonly string _secret;
    private readonly int _expiresDays;

    public JwtService(IConfiguration config)
    {
        _secret = config["Jwt:Secret"] ?? "campus_find_super_secret_jwt_key_2026_ugb_usulutan";
        _expiresDays = int.TryParse(config["Jwt:ExpiresDays"], out var d) ? d : 7;
    }

    public string GenerateToken(Usuario usuario, string rol)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim("id", usuario.Id.ToString()),
            new Claim("nombre", usuario.Nombre),
            new Claim("correo", usuario.Correo),
            new Claim("tipo_usuario_id", usuario.TipoUsuarioId.ToString()),
            new Claim("rol", rol),
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Role, rol)
        };

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddDays(_expiresDays),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static int? GetUserId(ClaimsPrincipal user)
    {
        var raw = user.FindFirst("id")?.Value ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(raw, out var id) ? id : null;
    }

    public static string GetUserRole(ClaimsPrincipal user) =>
        user.FindFirst("rol")?.Value ?? user.FindFirst(ClaimTypes.Role)?.Value ?? "estudiante";

    public static bool IsAdmin(ClaimsPrincipal user) =>
        string.Equals(GetUserRole(user), "administrador", StringComparison.OrdinalIgnoreCase);
}
