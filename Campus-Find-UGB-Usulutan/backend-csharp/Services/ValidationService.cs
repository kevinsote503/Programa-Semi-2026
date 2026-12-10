using System.Text.RegularExpressions;

namespace CampusFind.Api.Services;

public static partial class ValidationService
{
    [GeneratedRegex(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s.()'-]{3,100}$")]
    public static partial Regex RegexNombre();

    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[a-zA-Z]{2,}$")]
    public static partial Regex RegexCorreo();

    [GeneratedRegex(@"^[0-9+\-\s()]{7,20}$")]
    public static partial Regex RegexTelefono();

    [GeneratedRegex(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ0-9\s_-]{3,40}$")]
    public static partial Regex RegexCatalogo();

    public static bool EsNombreValido(string? valor) =>
        !string.IsNullOrWhiteSpace(valor) && RegexNombre().IsMatch(valor.Trim());

    public static bool EsCorreoValido(string? valor) =>
        !string.IsNullOrWhiteSpace(valor) && RegexCorreo().IsMatch(valor.Trim());

    public static bool EsTelefonoValido(string? valor) =>
        string.IsNullOrWhiteSpace(valor) || RegexTelefono().IsMatch(valor.Trim());

    public static bool EsCatalogoValido(string? valor) =>
        !string.IsNullOrWhiteSpace(valor) && RegexCatalogo().IsMatch(valor.Trim());
}
