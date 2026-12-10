using CampusFind.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusFind.Api.Controllers;

[ApiController]
[Route("api/reportes")]
public class ReportesController : ControllerBase
{
    private readonly CampusFindDbContext _db;
    public ReportesController(CampusFindDbContext db) => _db = db;

    [HttpGet]
    public IActionResult ListarCatalogoReportes()
    {
        var catalogo = new[]
        {
            new { id = 1, nivel = "Básico", titulo = "Objetos por Categoría", descripcion = "Distribución total de objetos agrupados por categoría.", tablas = "categorias, objetos" },
            new { id = 2, nivel = "Básico", titulo = "Objetos por Ubicación y Edificio", descripcion = "Cantidad de reportes registrados en cada área del campus UGB Usulután.", tablas = "ubicaciones, objetos" },
            new { id = 3, nivel = "Básico", titulo = "Objetos por Estado", descripcion = "Conteo actual de objetos perdidos, encontrados y recuperados.", tablas = "estados, objetos" },
            new { id = 4, nivel = "Básico", titulo = "Usuarios por Rol Universitario", descripcion = "Distribución de cuentas registradas según tipo de usuario.", tablas = "tipos_usuario, usuarios" },
            new { id = 5, nivel = "Básico", titulo = "Reclamaciones por Estado de Dictamen", descripcion = "Resumen de reclamaciones pendientes, aprobadas y rechazadas.", tablas = "estados_reclamacion, reclamaciones" },
            new { id = 6, nivel = "Avanzado", titulo = "Inventario General Detallado (5 Tablas)", descripcion = "Listado relacional completo de objetos con categoría, ubicación, estado y usuario reportante.", tablas = "objetos, categorias, ubicaciones, estados, usuarios" },
            new { id = 7, nivel = "Avanzado", titulo = "Trazabilidad Integral de Reclamaciones (6 Tablas)", descripcion = "Cruce de reclamaciones con objeto, categoría, ubicación, solicitante, dictamen y acta de entrega.", tablas = "reclamaciones, objetos, categorias, ubicaciones, usuarios, estados_reclamacion, entregas" },
            new { id = 8, nivel = "Avanzado", titulo = "Historial de Actas Oficiales y Tiempo de Recuperación (6 Tablas)", descripcion = "Auditoría de devoluciones formales con cálculo de horas transcurridas desde el reporte.", tablas = "entregas, reclamaciones, objetos, categorias, ubicaciones, usuarios" },
            new { id = 9, nivel = "Avanzado", titulo = "Ranking de Actividad por Usuario (4 Tablas)", descripcion = "Participación de cada miembro universitario sumando objetos reportados y reclamaciones.", tablas = "usuarios, tipos_usuario, objetos, reclamaciones" },
            new { id = 10, nivel = "Avanzado", titulo = "Objetos Activos Sin Reclamación (5+ Tablas)", descripcion = "Objetos perdidos o encontrados que aún no tienen ninguna solicitud de reclamación y días pendientes.", tablas = "objetos, categorias, ubicaciones, estados, usuarios, reclamaciones" }
        };

        return Ok(new { success = true, total = catalogo.Length, reportes = catalogo });
    }

    [HttpGet("{numero:int}")]
    public async Task<IActionResult> EjecutarReporte(int numero, [FromQuery] string? texto = null)
    {
        var filtro = texto?.Trim().ToLowerInvariant();

        switch (numero)
        {
            case 1:
            {
                var filas = await _db.Categorias
                    .Select(c => new
                    {
                        id = c.Id,
                        categoria = c.Nombre,
                        total_objetos = c.Objetos.Count(),
                        perdidos = c.Objetos.Count(o => o.EstadoId == 1),
                        encontrados = c.Objetos.Count(o => o.EstadoId == 2),
                        recuperados = c.Objetos.Count(o => o.EstadoId == 3)
                    })
                    .OrderByDescending(x => x.total_objetos)
                    .ToListAsync();

                if (!string.IsNullOrWhiteSpace(filtro))
                    filas = filas.Where(x => x.categoria.ToLowerInvariant().Contains(filtro)).ToList();

                return Ok(new
                {
                    success = true,
                    numero = 1,
                    nivel = "Básico",
                    titulo = "Reporte 1: Objetos por Categoría",
                    columnas = new[] { "ID", "Categoría", "Total Objetos", "Perdidos", "Encontrados", "Recuperados" },
                    total = filas.Count,
                    filas
                });
            }

            case 2:
            {
                var filas = await _db.Ubicaciones
                    .Select(u => new
                    {
                        id = u.Id,
                        ubicacion = u.Nombre,
                        edificio = u.Edificio,
                        total_objetos = u.Objetos.Count(),
                        perdidos = u.Objetos.Count(o => o.EstadoId == 1),
                        encontrados = u.Objetos.Count(o => o.EstadoId == 2)
                    })
                    .OrderByDescending(x => x.total_objetos)
                    .ToListAsync();

                if (!string.IsNullOrWhiteSpace(filtro))
                    filas = filas.Where(x => x.ubicacion.ToLowerInvariant().Contains(filtro) || x.edificio.ToLowerInvariant().Contains(filtro)).ToList();

                return Ok(new
                {
                    success = true,
                    numero = 2,
                    nivel = "Básico",
                    titulo = "Reporte 2: Objetos por Ubicación y Edificio",
                    columnas = new[] { "ID", "Ubicación", "Edificio", "Total Objetos", "Perdidos", "Encontrados" },
                    total = filas.Count,
                    filas
                });
            }

            case 3:
            {
                var totalGlobal = await _db.Objetos.CountAsync();
                var raw = await _db.Estados
                    .Select(e => new { id = e.Id, estado = e.Nombre, total_objetos = e.Objetos.Count() })
                    .OrderBy(x => x.id)
                    .ToListAsync();

                var filas = raw.Select(x => new
                {
                    x.id,
                    x.estado,
                    x.total_objetos,
                    porcentaje = totalGlobal > 0 ? $"{Math.Round((double)x.total_objetos / totalGlobal * 100, 1)}%" : "0%"
                }).ToList();

                return Ok(new
                {
                    success = true,
                    numero = 3,
                    nivel = "Básico",
                    titulo = "Reporte 3: Objetos por Estado del Ciclo de Vida",
                    columnas = new[] { "ID", "Estado", "Total Objetos", "Porcentaje" },
                    total = filas.Count,
                    filas
                });
            }

            case 4:
            {
                var filas = await _db.TiposUsuario
                    .Select(t => new
                    {
                        id = t.Id,
                        rol = t.Nombre,
                        total_usuarios = t.Usuarios.Count()
                    })
                    .OrderBy(x => x.id)
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    numero = 4,
                    nivel = "Básico",
                    titulo = "Reporte 4: Usuarios por Rol Universitario",
                    columnas = new[] { "ID", "Rol", "Total Usuarios" },
                    total = filas.Count,
                    filas
                });
            }

            case 5:
            {
                var filas = await _db.EstadosReclamacion
                    .Select(er => new
                    {
                        id = er.Id,
                        estado_reclamacion = er.Nombre,
                        total_reclamaciones = er.Reclamaciones.Count()
                    })
                    .OrderBy(x => x.id)
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    numero = 5,
                    nivel = "Básico",
                    titulo = "Reporte 5: Reclamaciones por Estado de Dictamen",
                    columnas = new[] { "ID", "Estado de Reclamación", "Total Reclamaciones" },
                    total = filas.Count,
                    filas
                });
            }

            case 6:
            {
                var raw = await _db.Objetos
                    .Include(o => o.Categoria)
                    .Include(o => o.Ubicacion)
                    .Include(o => o.Estado)
                    .Include(o => o.Usuario)
                    .OrderByDescending(o => o.FechaReporte)
                    .ToListAsync();

                var filas = raw.Select(o => new
                {
                    id = o.Id,
                    titulo = o.Titulo,
                    categoria = o.Categoria?.Nombre ?? "—",
                    ubicacion = o.Ubicacion?.Nombre ?? "—",
                    estado = o.Estado?.Nombre ?? "—",
                    reportado_por = o.Usuario?.Nombre ?? "—",
                    fecha = o.FechaReporte.ToString("yyyy-MM-dd HH:mm")
                }).ToList();

                if (!string.IsNullOrWhiteSpace(filtro))
                    filas = filas.Where(x =>
                        x.titulo.ToLowerInvariant().Contains(filtro) ||
                        x.categoria.ToLowerInvariant().Contains(filtro) ||
                        x.ubicacion.ToLowerInvariant().Contains(filtro) ||
                        x.reportado_por.ToLowerInvariant().Contains(filtro)).ToList();

                return Ok(new
                {
                    success = true,
                    numero = 6,
                    nivel = "Avanzado",
                    titulo = "Reporte 6: Inventario General Detallado (5 Tablas)",
                    columnas = new[] { "ID", "Objeto", "Categoría", "Ubicación", "Estado", "Reportado Por", "Fecha" },
                    total = filas.Count,
                    filas
                });
            }

            case 7:
            {
                var raw = await _db.Reclamaciones
                    .Include(r => r.Objeto!).ThenInclude(o => o.Categoria)
                    .Include(r => r.Objeto!).ThenInclude(o => o.Ubicacion)
                    .Include(r => r.Usuario)
                    .Include(r => r.EstadoReclamacion)
                    .Include(r => r.Entrega)
                    .OrderByDescending(r => r.Fecha)
                    .ToListAsync();

                var filas = raw.Select(r => new
                {
                    id = r.Id,
                    objeto = r.Objeto?.Titulo ?? "—",
                    categoria = r.Objeto?.Categoria?.Nombre ?? "—",
                    ubicacion = r.Objeto?.Ubicacion?.Nombre ?? "—",
                    reclamante = r.Usuario?.Nombre ?? "—",
                    dictamen = r.EstadoReclamacion?.Nombre ?? "—",
                    entrega = r.Entrega is not null ? $"Acta #{r.Entrega.Id}" : "Sin entrega",
                    fecha = r.Fecha.ToString("yyyy-MM-dd")
                }).ToList();

                if (!string.IsNullOrWhiteSpace(filtro))
                    filas = filas.Where(x =>
                        x.objeto.ToLowerInvariant().Contains(filtro) ||
                        x.reclamante.ToLowerInvariant().Contains(filtro) ||
                        x.dictamen.ToLowerInvariant().Contains(filtro)).ToList();

                return Ok(new
                {
                    success = true,
                    numero = 7,
                    nivel = "Avanzado",
                    titulo = "Reporte 7: Trazabilidad Integral de Reclamaciones (6+ Tablas)",
                    columnas = new[] { "ID", "Objeto", "Categoría", "Ubicación", "Reclamante", "Dictamen", "Entrega", "Fecha" },
                    total = filas.Count,
                    filas
                });
            }

            case 8:
            {
                var raw = await _db.Entregas
                    .Include(e => e.Reclamacion!).ThenInclude(r => r.Objeto!).ThenInclude(o => o.Categoria)
                    .Include(e => e.Reclamacion!).ThenInclude(r => r.Objeto!).ThenInclude(o => o.Ubicacion)
                    .Include(e => e.Reclamacion!).ThenInclude(r => r.Usuario)
                    .OrderByDescending(e => e.Fecha)
                    .ToListAsync();

                var filas = raw.Select(e =>
                {
                    var fechaObj = e.Reclamacion?.Objeto?.FechaReporte ?? e.Fecha;
                    var horas = Math.Max(0, (int)Math.Round((e.Fecha - fechaObj).TotalHours));
                    return new
                    {
                        acta_id = e.Id,
                        objeto = e.Reclamacion?.Objeto?.Titulo ?? "—",
                        categoria = e.Reclamacion?.Objeto?.Categoria?.Nombre ?? "—",
                        ubicacion = e.Reclamacion?.Objeto?.Ubicacion?.Nombre ?? "—",
                        propietario = e.Reclamacion?.Usuario?.Nombre ?? "—",
                        fecha_entrega = e.Fecha.ToString("yyyy-MM-dd"),
                        horas_recuperacion = $"{horas} h",
                        observaciones = e.Observaciones ?? "—"
                    };
                }).ToList();

                if (!string.IsNullOrWhiteSpace(filtro))
                    filas = filas.Where(x =>
                        x.objeto.ToLowerInvariant().Contains(filtro) ||
                        x.propietario.ToLowerInvariant().Contains(filtro) ||
                        x.observaciones.ToLowerInvariant().Contains(filtro)).ToList();

                return Ok(new
                {
                    success = true,
                    numero = 8,
                    nivel = "Avanzado",
                    titulo = "Reporte 8: Historial de Actas Oficiales y Tiempo de Recuperación (6 Tablas)",
                    columnas = new[] { "Acta #", "Objeto", "Categoría", "Ubicación", "Propietario", "Fecha Entrega", "Tiempo", "Observaciones" },
                    total = filas.Count,
                    filas
                });
            }

            case 9:
            {
                var filas = await _db.Usuarios
                    .Include(u => u.TipoUsuario)
                    .Select(u => new
                    {
                        id = u.Id,
                        nombre = u.Nombre,
                        correo = u.Correo,
                        rol = u.TipoUsuario != null ? u.TipoUsuario.Nombre : "—",
                        objetos_reportados = u.Objetos.Count(),
                        reclamaciones_enviadas = u.Reclamaciones.Count(),
                        actividad_total = u.Objetos.Count() + u.Reclamaciones.Count()
                    })
                    .OrderByDescending(x => x.actividad_total)
                    .ToListAsync();

                if (!string.IsNullOrWhiteSpace(filtro))
                    filas = filas.Where(x =>
                        x.nombre.ToLowerInvariant().Contains(filtro) ||
                        x.correo.ToLowerInvariant().Contains(filtro) ||
                        x.rol.ToLowerInvariant().Contains(filtro)).ToList();

                return Ok(new
                {
                    success = true,
                    numero = 9,
                    nivel = "Avanzado",
                    titulo = "Reporte 9: Ranking de Actividad por Usuario (4 Tablas)",
                    columnas = new[] { "ID", "Usuario", "Correo", "Rol", "Reportes", "Reclamaciones", "Actividad Total" },
                    total = filas.Count,
                    filas
                });
            }

            case 10:
            {
                var raw = await _db.Objetos
                    .Include(o => o.Categoria)
                    .Include(o => o.Ubicacion)
                    .Include(o => o.Estado)
                    .Include(o => o.Usuario)
                    .Include(o => o.Reclamaciones)
                    .Where(o => (o.EstadoId == 1 || o.EstadoId == 2) && !o.Reclamaciones!.Any())
                    .OrderBy(o => o.FechaReporte)
                    .ToListAsync();

                var now = DateTime.UtcNow;
                var filas = raw.Select(o => new
                {
                    id = o.Id,
                    objeto = o.Titulo,
                    categoria = o.Categoria?.Nombre ?? "—",
                    ubicacion = o.Ubicacion?.Nombre ?? "—",
                    estado = o.Estado?.Nombre ?? "—",
                    reportado_por = o.Usuario?.Nombre ?? "—",
                    dias_sin_reclamar = Math.Max(0, (int)(now - o.FechaReporte).TotalDays)
                }).ToList();

                if (!string.IsNullOrWhiteSpace(filtro))
                    filas = filas.Where(x =>
                        x.objeto.ToLowerInvariant().Contains(filtro) ||
                        x.categoria.ToLowerInvariant().Contains(filtro) ||
                        x.ubicacion.ToLowerInvariant().Contains(filtro)).ToList();

                return Ok(new
                {
                    success = true,
                    numero = 10,
                    nivel = "Avanzado",
                    titulo = "Reporte 10: Objetos Activos Sin Reclamación (5+ Tablas)",
                    columnas = new[] { "ID", "Objeto", "Categoría", "Ubicación", "Estado", "Reportado Por", "Días Pendiente" },
                    total = filas.Count,
                    filas
                });
            }

            default:
                return NotFound(new { success = false, mensaje = "Número de reporte inválido. Use un valor entre 1 y 10." });
        }
    }
}
