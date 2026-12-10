using System.Text;
using CampusFind.Api.Data;
using CampusFind.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Puerto por defecto 3000 para compatibilidad total con el frontend existente
var port = Environment.GetEnvironmentVariable("PORT") ?? "3000";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Conexión a Microsoft SQL Server
var connectionString = Environment.GetEnvironmentVariable("SQLSERVER_CONNECTION_STRING")
    ?? builder.Configuration.GetConnectionString("SqlServer")
    ?? "Server=(localdb)\\MSSQLLocalDB;Database=CampusFindDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

builder.Services.AddDbContext<CampusFindDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddSingleton<JwtService>();

// Autenticación JWT Bearer
var jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET")
    ?? builder.Configuration["Jwt:Secret"]
    ?? "campus_find_super_secret_jwt_key_2026_ugb_usulutan";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async ctx =>
            {
                ctx.HandleResponse();
                ctx.Response.StatusCode = 401;
                ctx.Response.ContentType = "application/json";
                await ctx.Response.WriteAsync("{\"success\":false,\"mensaje\":\"Token de autenticación requerido o inválido.\"}");
            },
            OnForbidden = async ctx =>
            {
                ctx.Response.StatusCode = 403;
                ctx.Response.ContentType = "application/json";
                await ctx.Response.WriteAsync("{\"success\":false,\"mensaje\":\"Acceso denegado. Se requieren privilegios de administrador.\"}");
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

builder.Services.AddControllers();

var app = builder.Build();

// Inicializar y sembrar base de datos SQL Server 3FN
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CampusFindDbContext>();
    try
    {
        await DbSeeder.SeedAsync(db);
        Console.WriteLine("✅ Base de datos Microsoft SQL Server (CampusFindDB - 3FN) inicializada y sembrada.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️ Error conectando a SQL Server: {ex.Message}");
    }
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// Servir el frontend modular existente desde el directorio raíz del proyecto (sin duplicarlo)
var projectRoot = Directory.GetParent(app.Environment.ContentRootPath)?.FullName ?? app.Environment.ContentRootPath;
if (Directory.Exists(Path.Combine(projectRoot, "pages")) && File.Exists(Path.Combine(projectRoot, "index.html")))
{
    var staticProvider = new PhysicalFileProvider(projectRoot);
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = staticProvider });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = staticProvider });
}

app.MapControllers();

app.Map("/api/{**catchall}", () => Results.NotFound(new { success = false, mensaje = "Endpoint de API no encontrado." }));

Console.WriteLine($"🚀 Servidor Campus Find UGB Usulután (C# ASP.NET Core + SQL Server 3FN) activo en http://localhost:{port}");

app.Run();
