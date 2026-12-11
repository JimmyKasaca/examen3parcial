using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NominaUnicah.Models;

namespace NominaUnicah.Datos;

public class NominaContext : IdentityDbContext<IdentityUser>
{
    public NominaContext(DbContextOptions<NominaContext> options) : base(options)
    {
    }

    public DbSet<Departamento> Departamentos => Set<Departamento>();
    public DbSet<Empleado> Empleados => Set<Empleado>();
    public DbSet<HoraExtra> HorasExtra => Set<HoraExtra>();
    public DbSet<Ausencia> Ausencias => Set<Ausencia>();
    public DbSet<Prestamo> Prestamos => Set<Prestamo>();
    public DbSet<Ajuste> Ajustes => Set<Ajuste>();
    public DbSet<ParametrosNomina> Parametros => Set<ParametrosNomina>();
    public DbSet<TramoIsr> TramosIsr => Set<TramoIsr>();
    public DbSet<Planilla> Planillas => Set<Planilla>();
    public DbSet<DetallePlanilla> DetallesPlanilla => Set<DetallePlanilla>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Departamento>().HasIndex(d => d.Nombre).IsUnique();
        modelBuilder.Entity<Empleado>().HasIndex(e => e.Codigo).IsUnique();
        modelBuilder.Entity<Empleado>()
            .HasOne(e => e.Departamento)
            .WithMany()
            .HasForeignKey(e => e.DepartamentoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Planilla>().Ignore(p => p.Periodo);
        modelBuilder.Entity<Planilla>().HasIndex(p => new { p.Anio, p.Mes });
        modelBuilder.Entity<DetallePlanilla>()
            .HasOne(d => d.Planilla)
            .WithMany(p => p.Detalles)
            .HasForeignKey(d => d.PlanillaId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<DetallePlanilla>()
            .HasOne(d => d.Empleado)
            .WithMany()
            .HasForeignKey(d => d.EmpleadoId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DetallePlanilla>().HasIndex(d => new { d.PlanillaId, d.EmpleadoId }).IsUnique();

        modelBuilder.Entity<TramoIsr>().HasIndex(t => t.Orden).IsUnique();
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 4);
    }
}
