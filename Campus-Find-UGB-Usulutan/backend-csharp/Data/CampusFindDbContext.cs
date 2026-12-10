using CampusFind.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusFind.Api.Data;

public class CampusFindDbContext : DbContext
{
    public CampusFindDbContext(DbContextOptions<CampusFindDbContext> options) : base(options) { }

    public DbSet<TipoUsuario> TiposUsuario => Set<TipoUsuario>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Ubicacion> Ubicaciones => Set<Ubicacion>();
    public DbSet<Estado> Estados => Set<Estado>();
    public DbSet<EstadoReclamacion> EstadosReclamacion => Set<EstadoReclamacion>();
    public DbSet<Objeto> Objetos => Set<Objeto>();
    public DbSet<Reclamacion> Reclamaciones => Set<Reclamacion>();
    public DbSet<Entrega> Entregas => Set<Entrega>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Unicidad en catálogos y correo
        modelBuilder.Entity<TipoUsuario>().HasIndex(x => x.Nombre).IsUnique();
        modelBuilder.Entity<Usuario>().HasIndex(x => x.Correo).IsUnique();
        modelBuilder.Entity<Categoria>().HasIndex(x => x.Nombre).IsUnique();
        modelBuilder.Entity<Estado>().HasIndex(x => x.Nombre).IsUnique();
        modelBuilder.Entity<EstadoReclamacion>().HasIndex(x => x.Nombre).IsUnique();
        modelBuilder.Entity<Entrega>().HasIndex(x => x.ReclamacionId).IsUnique();

        // Índices de rendimiento
        modelBuilder.Entity<Objeto>().HasIndex(x => x.CategoriaId).HasDatabaseName("IX_objetos_categoria");
        modelBuilder.Entity<Objeto>().HasIndex(x => x.UbicacionId).HasDatabaseName("IX_objetos_ubicacion");
        modelBuilder.Entity<Objeto>().HasIndex(x => x.EstadoId).HasDatabaseName("IX_objetos_estado");
        modelBuilder.Entity<Objeto>().HasIndex(x => x.FechaReporte).HasDatabaseName("IX_objetos_fecha");
        modelBuilder.Entity<Reclamacion>().HasIndex(x => x.ObjetoId).HasDatabaseName("IX_reclamaciones_objeto");
        modelBuilder.Entity<Reclamacion>().HasIndex(x => x.UsuarioId).HasDatabaseName("IX_reclamaciones_usuario");

        // Relaciones 3FN sin ciclos de cascada en SQL Server
        modelBuilder.Entity<Usuario>()
            .HasOne(u => u.TipoUsuario)
            .WithMany(t => t.Usuarios)
            .HasForeignKey(u => u.TipoUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Objeto>()
            .HasOne(o => o.Usuario)
            .WithMany(u => u.Objetos)
            .HasForeignKey(o => o.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Objeto>()
            .HasOne(o => o.Categoria)
            .WithMany(c => c.Objetos)
            .HasForeignKey(o => o.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Objeto>()
            .HasOne(o => o.Ubicacion)
            .WithMany(u => u.Objetos)
            .HasForeignKey(o => o.UbicacionId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Objeto>()
            .HasOne(o => o.Estado)
            .WithMany(e => e.Objetos)
            .HasForeignKey(o => o.EstadoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Reclamacion>()
            .HasOne(r => r.Objeto)
            .WithMany(o => o.Reclamaciones)
            .HasForeignKey(r => r.ObjetoId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Reclamacion>()
            .HasOne(r => r.Usuario)
            .WithMany(u => u.Reclamaciones)
            .HasForeignKey(r => r.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Reclamacion>()
            .HasOne(r => r.EstadoReclamacion)
            .WithMany(er => er.Reclamaciones)
            .HasForeignKey(r => r.EstadoReclamacionId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Entrega>()
            .HasOne(e => e.Reclamacion)
            .WithOne(r => r.Entrega)
            .HasForeignKey<Entrega>(e => e.ReclamacionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
