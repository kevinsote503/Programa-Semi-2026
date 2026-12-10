using CampusFind.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusFind.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(CampusFindDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        // 1. Tipos de usuario
        if (!await db.TiposUsuario.AnyAsync())
        {
            db.TiposUsuario.AddRange(
                new TipoUsuario { Nombre = "estudiante" },
                new TipoUsuario { Nombre = "docente" },
                new TipoUsuario { Nombre = "personal" },
                new TipoUsuario { Nombre = "administrador" }
            );
            await db.SaveChangesAsync();
        }

        // 2. Categorías
        if (!await db.Categorias.AnyAsync())
        {
            db.Categorias.AddRange(
                new Categoria { Nombre = "Electrónica" },
                new Categoria { Nombre = "Documentos e Identificaciones" },
                new Categoria { Nombre = "Mochilas y Bolsos" },
                new Categoria { Nombre = "Ropa y Accesorios" },
                new Categoria { Nombre = "Libros y Cuadernos" },
                new Categoria { Nombre = "Llaves y Llaveros" },
                new Categoria { Nombre = "Botellas y Termos" },
                new Categoria { Nombre = "Otros" }
            );
            await db.SaveChangesAsync();
        }

        // 3. Ubicaciones geolocalizadas UGB Usulután
        if (!await db.Ubicaciones.AnyAsync())
        {
            db.Ubicaciones.AddRange(
                new Ubicacion { Nombre = "Biblioteca UGB Usulután", Edificio = "Campus UGB Usulután", Descripcion = "Sala de lectura y consulta académica, Campus Regional UGB Usulután (Km. 113 Carretera El Litoral)", Latitud = 13.34218, Longitud = -88.41792 },
                new Ubicacion { Nombre = "Cafetería Universitaria UGB", Edificio = "Campus UGB Usulután", Descripcion = "Área de comedor estudiantil y mesas techadas dentro del Campus UGB Usulután", Latitud = 13.34192, Longitud = -88.41825 },
                new Ubicacion { Nombre = "Laboratorio de Cómputo UGB", Edificio = "Área de Informática UGB", Descripcion = "Laboratorios de sistemas y prácticas tecnológicas del Campus Regional UGB Usulután", Latitud = 13.34232, Longitud = -88.41772 },
                new Ubicacion { Nombre = "Cancha y Zona Deportiva UGB", Edificio = "Campus UGB Usulután", Descripcion = "Cancha multiusos y graderías recreativas del Campus Regional UGB Usulután", Latitud = 13.34178, Longitud = -88.41768 },
                new Ubicacion { Nombre = "Recepción y Caseta de Vigilancia UGB", Edificio = "Acceso Principal UGB", Descripcion = "Entrada principal Km. 113 Carretera El Litoral, atención estudiantil y resguardo de objetos", Latitud = 13.34205, Longitud = -88.41845 },
                new Ubicacion { Nombre = "Parque Central Raúl Francisco Munguía", Edificio = "Centro de Usulután", Descripcion = "Plaza principal del centro de Usulután y zona de abordaje de transporte estudiantil", Latitud = 13.34382, Longitud = -88.43823 },
                new Ubicacion { Nombre = "Edificio de Aulas UGB", Edificio = "Campus UGB Usulután", Descripcion = "Módulo principal de salones de clases del Campus Regional UGB Usulután", Latitud = 13.34238, Longitud = -88.41812 }
            );
            await db.SaveChangesAsync();
        }

        // 4. Estados de objetos
        if (!await db.Estados.AnyAsync())
        {
            db.Estados.AddRange(
                new Estado { Nombre = "perdido" },
                new Estado { Nombre = "encontrado" },
                new Estado { Nombre = "recuperado" }
            );
            await db.SaveChangesAsync();
        }

        // 5. Estados de reclamación
        if (!await db.EstadosReclamacion.AnyAsync())
        {
            db.EstadosReclamacion.AddRange(
                new EstadoReclamacion { Nombre = "pendiente" },
                new EstadoReclamacion { Nombre = "aprobada" },
                new EstadoReclamacion { Nombre = "rechazada" }
            );
            await db.SaveChangesAsync();
        }

        // 6. Usuarios semilla (contraseña: password123)
        if (!await db.Usuarios.AnyAsync())
        {
            var hash = BCrypt.Net.BCrypt.HashPassword("password123", 10);
            db.Usuarios.AddRange(
                new Usuario { Nombre = "Coordinador de Seguridad y Hallazgos", Correo = "admin@campusfind.edu", Contrasena = hash, Telefono = "555-0100", TipoUsuarioId = 4 },
                new Usuario { Nombre = "Valeria Morales", Correo = "estudiante@campusfind.edu", Contrasena = hash, Telefono = "555-0101", TipoUsuarioId = 1 },
                new Usuario { Nombre = "Prof. Carlos Méndez", Correo = "docente@campusfind.edu", Contrasena = hash, Telefono = "555-0102", TipoUsuarioId = 2 },
                new Usuario { Nombre = "Marta Gómez (Vigilancia)", Correo = "personal@campusfind.edu", Contrasena = hash, Telefono = "555-0103", TipoUsuarioId = 3 }
            );
            await db.SaveChangesAsync();
        }

        // 7. Objetos semilla
        if (!await db.Objetos.AnyAsync())
        {
            var now = DateTime.UtcNow;
            db.Objetos.AddRange(
                new Objeto { UsuarioId = 2, CategoriaId = 1, UbicacionId = 1, EstadoId = 1, Titulo = "Calculadora Texas Instruments TI-84 Plus", Descripcion = "Calculadora gráfica color negro con funda protectora gris clara. Tiene una calcomanía de fórmula física en la tapa trasera.", FechaReporte = now.AddDays(-2), Latitud = 13.34220, Longitud = -88.41790 },
                new Objeto { UsuarioId = 4, CategoriaId = 1, UbicacionId = 3, EstadoId = 2, Titulo = "Auriculares Inalámbricos Sony WH-CH520", Descripcion = "Auriculares de diadema color azul marino, encontrados sobre el escritorio de la terminal de cómputo número 12.", FechaReporte = now.AddDays(-1), Latitud = 13.34234, Longitud = -88.41770 },
                new Objeto { UsuarioId = 2, CategoriaId = 2, UbicacionId = 2, EstadoId = 1, Titulo = "Credencial Universitaria y Tarjeta de Transporte", Descripcion = "Portacredencial de acrílico con cinta azul de la UGB. A nombre de Valeria M.", FechaReporte = now.AddDays(-3), Latitud = 13.34194, Longitud = -88.41822 },
                new Objeto { UsuarioId = 3, CategoriaId = 3, UbicacionId = 7, EstadoId = 2, Titulo = "Mochila Jansport Color Verde Oliva", Descripcion = "Contiene libreta de apuntes de Cálculo Vectorial y una cartuchera negra con bolígrafos y lápices.", FechaReporte = now.AddHours(-4), Latitud = 13.34240, Longitud = -88.41810 },
                new Objeto { UsuarioId = 4, CategoriaId = 6, UbicacionId = 6, EstadoId = 2, Titulo = "Llavero con 3 llaves y figura metálica de búho", Descripcion = "Llavero metálico hallado en una de las bancas del Parque Central Raúl Francisco Munguía en Usulután.", FechaReporte = now.AddDays(-1), Latitud = 13.34382, Longitud = -88.43823 },
                new Objeto { UsuarioId = 2, CategoriaId = 7, UbicacionId = 4, EstadoId = 3, Titulo = "Termo Hydro Flask 32oz Azul Cielo", Descripcion = "Termo de acero inoxidable con calcomanía universitaria en la parte frontal.", FechaReporte = now.AddDays(-5), Latitud = 13.34180, Longitud = -88.41766 }
            );
            await db.SaveChangesAsync();
        }

        // 8. Reclamaciones semilla
        if (!await db.Reclamaciones.AnyAsync())
        {
            var now = DateTime.UtcNow;
            db.Reclamaciones.AddRange(
                new Reclamacion { ObjetoId = 2, UsuarioId = 2, Descripcion = "Creo que los auriculares son míos. Son marca Sony modelo azul marino, tienen una pequeña raspadura en el auricular izquierdo y la almohadilla derecha está ligeramente desgastada.", Fecha = now.AddHours(-18), EstadoReclamacionId = 1 },
                new Reclamacion { ObjetoId = 6, UsuarioId = 2, Descripcion = "El termo tiene mis iniciales VM en la base con marcador permanente y la calcomanía del búho deportivo.", Fecha = now.AddDays(-4), EstadoReclamacionId = 2 }
            );
            await db.SaveChangesAsync();
        }

        // 9. Entregas semilla
        if (!await db.Entregas.AnyAsync())
        {
            db.Entregas.Add(new Entrega
            {
                ReclamacionId = 2,
                Fecha = DateTime.UtcNow.AddDays(-3),
                Observaciones = "Entrega formal realizada en caseta de seguridad central previa verificación de identidad con credencial universitaria."
            });
            await db.SaveChangesAsync();
        }
    }
}
