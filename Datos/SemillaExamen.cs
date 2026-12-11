using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NominaUnicah.Models;
using NominaUnicah.Services;

namespace NominaUnicah.Datos;

public class DatosSemilla
{
    public ParametrosNomina Parametros { get; set; } = new();
    public List<TramoIsr> TramosIsr { get; set; } = new();
    public List<Departamento> Departamentos { get; set; } = new();
    public List<Empleado> Empleados { get; set; } = new();
    public List<PasoGuion> Historia { get; set; } = new();
}

/// <summary>
/// Crea la base de datos, los usuarios de prueba y los datos del examen.
/// </summary>
public class SemillaExamen
{
    public const string ContrasenaExamen = "Examen.Nomina2026";

    private static readonly (string Correo, string Rol)[] Usuarios =
    {
        ("admin@nomina.test", Roles.Administrador),
        ("planillero@nomina.test", Roles.Planillero),
        ("consulta@nomina.test", Roles.Consulta)
    };

    private readonly NominaContext _context;
    private readonly EjecutorGuion _ejecutor;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IWebHostEnvironment _environment;

    public SemillaExamen(
        NominaContext context,
        EjecutorGuion ejecutor,
        UserManager<IdentityUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IWebHostEnvironment environment)
    {
        _context = context;
        _ejecutor = ejecutor;
        _userManager = userManager;
        _roleManager = roleManager;
        _environment = environment;
    }

    public async Task InicializarAsync()
    {
        await _context.Database.EnsureCreatedAsync();
        await CrearUsuariosAsync();

        if (!await _context.Empleados.AnyAsync())
        {
            await RestaurarAsync(1);
        }
    }

    public const int TotalEscenarios = 8;

    private string RutaEscenario => Path.Combine(_environment.ContentRootPath, "escenario.txt");

    /// <summary>Escenario cargado actualmente (1 si no se ha elegido ninguno).</summary>
    public int EscenarioActual()
    {
        return File.Exists(RutaEscenario) && int.TryParse(File.ReadAllText(RutaEscenario).Trim(), out var n) ? n : 1;
    }

    /// <summary>
    /// Ajusta los datos base al escenario indicado: salarios, horas extra, prestamos y ajustes cambian
    /// de un escenario a otro. El calculo es determinista: el mismo escenario siempre produce los mismos datos.
    /// </summary>
    public static void AplicarEscenario(DatosSemilla datos, int escenario)
    {
        long estado = (escenario * 7919L + 13) % 2147483647;
        int Siguiente(int n)
        {
            estado = estado * 48271 % 2147483647;
            return (int)(estado % n);
        }

        static decimal Redondear(decimal valor, decimal paso) =>
            Math.Round(valor / paso, MidpointRounding.AwayFromZero) * paso;

        foreach (var empleado in datos.Empleados)
        {
            empleado.SalarioMensual = Redondear(empleado.SalarioMensual * (870 + Siguiente(281)) / 1000m, 50m);
        }

        foreach (var paso in datos.Historia)
        {
            switch (paso.Op)
            {
                case "horaExtra":
                    paso.Horas = Math.Max(0.5m, paso.Horas!.Value + 0.5m * (Siguiente(5) - 2));
                    break;
                case "prestamo":
                    paso.Monto = Redondear(paso.Monto!.Value * (850 + Siguiente(301)) / 1000m, 100m);
                    paso.Cuota = Math.Min(paso.Monto.Value, Redondear(paso.Cuota!.Value * (850 + Siguiente(301)) / 1000m, 10m));
                    break;
                case "ajuste":
                    paso.Monto = Redondear(paso.Monto!.Value * (800 + Siguiente(401)) / 1000m, 1m);
                    break;
                case "salario":
                case "alta":
                    paso.Salario = Redondear(paso.Salario!.Value * (870 + Siguiente(281)) / 1000m, 50m);
                    break;
            }
        }
    }

    /// <summary>
    /// Borra los datos de nomina y los vuelve a cargar desde Datos/semilla.json con el escenario indicado.
    /// No modifica los usuarios.
    /// </summary>
    public async Task RestaurarAsync(int escenario)
    {
        if (escenario < 1 || escenario > TotalEscenarios)
        {
            throw new ArgumentOutOfRangeException(nameof(escenario));
        }

        var ruta = Path.Combine(_environment.ContentRootPath, "Datos", "semilla.json");
        var opciones = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        opciones.Converters.Add(new JsonStringEnumConverter());
        var datos = JsonSerializer.Deserialize<DatosSemilla>(await File.ReadAllTextAsync(ruta), opciones)
                    ?? throw new InvalidOperationException("No se pudo leer Datos/semilla.json.");
        AplicarEscenario(datos, escenario);

        _context.ChangeTracker.Clear();
        await _context.DetallesPlanilla.ExecuteDeleteAsync();
        await _context.Planillas.ExecuteDeleteAsync();
        await _context.Ajustes.ExecuteDeleteAsync();
        await _context.Ausencias.ExecuteDeleteAsync();
        await _context.HorasExtra.ExecuteDeleteAsync();
        await _context.Prestamos.ExecuteDeleteAsync();
        await _context.Empleados.ExecuteDeleteAsync();
        await _context.Departamentos.ExecuteDeleteAsync();
        await _context.TramosIsr.ExecuteDeleteAsync();
        await _context.Parametros.ExecuteDeleteAsync();
        await _context.Database.ExecuteSqlRawAsync(
            "DELETE FROM sqlite_sequence WHERE name NOT LIKE 'AspNet%'");

        datos.Parametros.Id = 1;
        _context.Parametros.Add(datos.Parametros);
        _context.TramosIsr.AddRange(datos.TramosIsr);
        _context.Departamentos.AddRange(datos.Departamentos);
        _context.Empleados.AddRange(datos.Empleados);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        await _ejecutor.EjecutarAsync(datos.Historia);
        await File.WriteAllTextAsync(RutaEscenario, escenario.ToString());
    }

    private async Task CrearUsuariosAsync()
    {
        foreach (var rol in new[] { Roles.Administrador, Roles.Planillero, Roles.Consulta })
        {
            if (!await _roleManager.RoleExistsAsync(rol))
            {
                await _roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        foreach (var (correo, rol) in Usuarios)
        {
            if (await _userManager.FindByEmailAsync(correo) != null)
            {
                continue;
            }

            var usuario = new IdentityUser { UserName = correo, Email = correo, EmailConfirmed = true };
            var resultado = await _userManager.CreateAsync(usuario, ContrasenaExamen);
            if (resultado.Succeeded)
            {
                await _userManager.AddToRoleAsync(usuario, rol);
            }
        }
    }
}
