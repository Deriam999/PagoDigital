using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PagoDigital.Models;

namespace PagoDigital.Data;

public class AppDbContext : IdentityDbContext<Usuario>
{
    public AppDbContext(DbContextOptions<AppDbContext> opciones) : base(opciones)
    {
    }

    public DbSet<Cuenta> Cuentas => Set<Cuenta>();
    public DbSet<Recarga> Recargas => Set<Recarga>();
    public DbSet<Cobro> Cobros => Set<Cobro>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<Movimiento> Movimientos => Set<Movimiento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configura primero las tablas de Identity (AspNetUsers, AspNetRoles...)
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Cuenta>(entidad =>
        {
            entidad.Property(c => c.Saldo).HasPrecision(18, 2);
            // Un usuario tiene una sola cuenta
            entidad.HasIndex(c => c.UsuarioId).IsUnique();
            entidad.HasOne(c => c.Usuario)
                   .WithOne(u => u.Cuenta)
                   .HasForeignKey<Cuenta>(c => c.UsuarioId)
                   .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Recarga>(entidad =>
        {
            entidad.Property(r => r.Monto).HasPrecision(18, 2);
            entidad.Property(r => r.Estado).HasConversion<string>().HasMaxLength(20);
            entidad.HasOne(r => r.Cuenta)
                   .WithMany()
                   .HasForeignKey(r => r.CuentaId)
                   .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Cobro>(entidad =>
        {
            entidad.Property(c => c.Monto).HasPrecision(18, 2);
            entidad.Property(c => c.Descripcion).HasMaxLength(200).IsRequired();
            entidad.Property(c => c.Codigo).HasMaxLength(6).IsRequired();
            entidad.Property(c => c.Estado).HasConversion<string>().HasMaxLength(20);

            // El código no puede repetirse entre cobros Pendientes (requisito del documento)
            entidad.HasIndex(c => c.Codigo)
                   .IsUnique()
                   .HasFilter("[Estado] = 'Pendiente'");

            entidad.HasOne(c => c.Conductor)
                   .WithMany()
                   .HasForeignKey(c => c.ConductorId)
                   .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Pago>(entidad =>
        {
            entidad.Property(p => p.Monto).HasPrecision(18, 2);

            // Un cobro solo puede tener un pago: segunda defensa del "uso único"
            entidad.HasIndex(p => p.CobroId).IsUnique();

            entidad.HasOne(p => p.Cobro)
                   .WithOne(c => c.Pago)
                   .HasForeignKey<Pago>(p => p.CobroId)
                   .OnDelete(DeleteBehavior.Restrict);

            entidad.HasOne(p => p.Cliente)
                   .WithMany()
                   .HasForeignKey(p => p.ClienteId)
                   .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Movimiento>(entidad =>
        {
            entidad.Property(m => m.Monto).HasPrecision(18, 2);
            entidad.Property(m => m.SaldoResultante).HasPrecision(18, 2);
            entidad.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(20);
            entidad.HasOne(m => m.Cuenta)
                   .WithMany()
                   .HasForeignKey(m => m.CuentaId)
                   .OnDelete(DeleteBehavior.Restrict);
        });
    }
}