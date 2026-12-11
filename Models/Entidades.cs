using System.ComponentModel.DataAnnotations;

namespace NominaUnicah.Models;

public class Departamento
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Nombre { get; set; } = string.Empty;
}

public class Empleado
{
    public int Id { get; set; }

    [Required, MaxLength(10)]
    public string Codigo { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;

    public int DepartamentoId { get; set; }
    public Departamento? Departamento { get; set; }

    [Required, MaxLength(100)]
    public string Puesto { get; set; } = string.Empty;

    public decimal SalarioMensual { get; set; }

    public DateTime FechaIngreso { get; set; }

    public DateTime? FechaBaja { get; set; }
}

public enum TipoHoraExtra
{
    Diurna = 0,
    Mixta = 1,
    Nocturna = 2
}

public class HoraExtra
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public Empleado? Empleado { get; set; }
    public DateTime Fecha { get; set; }
    public decimal Horas { get; set; }
    public TipoHoraExtra Tipo { get; set; }
    public bool Aprobada { get; set; }
}

public class Ausencia
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public Empleado? Empleado { get; set; }
    public DateTime Fecha { get; set; }
    public int Dias { get; set; }
    public bool ConGoce { get; set; }
}

public class Prestamo
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public Empleado? Empleado { get; set; }

    [Required, MaxLength(120)]
    public string Descripcion { get; set; } = string.Empty;

    public decimal MontoOriginal { get; set; }
    public decimal CuotaMensual { get; set; }
    public decimal SaldoPendiente { get; set; }
}

/// <summary>
/// Correccion que se aplica en la planilla del periodo indicado.
/// Monto positivo: ingreso adicional. Monto negativo: deduccion.
/// </summary>
public class Ajuste
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public Empleado? Empleado { get; set; }
    public int Anio { get; set; }
    public int Mes { get; set; }
    public decimal Monto { get; set; }

    [Required, MaxLength(200)]
    public string Motivo { get; set; } = string.Empty;
}

public class ParametrosNomina
{
    public int Id { get; set; }

    [Display(Name = "Techo de cotizacion IHSS (L)")]
    public decimal TechoIhss { get; set; }

    [Display(Name = "Tasa IHSS Enfermedad y Maternidad (%)")]
    public decimal TasaIhssEm { get; set; }

    [Display(Name = "Tasa IHSS Invalidez, Vejez y Muerte (%)")]
    public decimal TasaIhssIvm { get; set; }

    [Display(Name = "Tasa RAP sobre el excedente del techo (%)")]
    public decimal TasaRap { get; set; }

    [Display(Name = "Recargo hora extra diurna (%)")]
    public decimal RecargoDiurna { get; set; }

    [Display(Name = "Recargo hora extra mixta (%)")]
    public decimal RecargoMixta { get; set; }

    [Display(Name = "Recargo hora extra nocturna (%)")]
    public decimal RecargoNocturna { get; set; }

    [Display(Name = "Deduccion anual por gastos medicos (L)")]
    public decimal GastosMedicos { get; set; }
}

public class TramoIsr
{
    public int Id { get; set; }
    public int Orden { get; set; }

    /// <summary>Limite superior anual del tramo. Null en el ultimo tramo.</summary>
    public decimal? Hasta { get; set; }

    public decimal Tasa { get; set; }
}

public enum EstadoPlanilla
{
    Borrador = 0,
    Aprobada = 1,
    Pagada = 2,
    Anulada = 3
}

public class Planilla
{
    public int Id { get; set; }
    public int Anio { get; set; }
    public int Mes { get; set; }
    public EstadoPlanilla Estado { get; set; }
    public DateTime FechaGeneracion { get; set; }
    public decimal TotalIngresos { get; set; }
    public decimal TotalDeducciones { get; set; }
    public decimal TotalNeto { get; set; }
    public List<DetallePlanilla> Detalles { get; set; } = new();

    public string Periodo => $"{Anio}-{Mes:D2}";
}

public class DetallePlanilla
{
    public int Id { get; set; }
    public int PlanillaId { get; set; }
    public Planilla? Planilla { get; set; }
    public int EmpleadoId { get; set; }
    public Empleado? Empleado { get; set; }

    // Copia de los datos del empleado en el momento de generar la planilla.
    public string CodigoEmpleado { get; set; } = string.Empty;
    public string NombreEmpleado { get; set; } = string.Empty;
    public string Departamento { get; set; } = string.Empty;
    public decimal SalarioMensual { get; set; }

    public int DiasTrabajados { get; set; }
    public decimal SalarioDevengado { get; set; }
    public decimal HorasExtra { get; set; }
    public decimal Ajustes { get; set; }
    public decimal TotalIngresos { get; set; }

    public decimal Ihss { get; set; }
    public decimal Rap { get; set; }
    public decimal Isr { get; set; }
    public decimal Prestamos { get; set; }
    public decimal OtrasDeducciones { get; set; }
    public decimal TotalDeducciones { get; set; }

    public decimal Neto { get; set; }
}

public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Planillero = "Planillero";
    public const string Consulta = "Consulta";
    public const string AdministradorOPlanillero = Administrador + "," + Planillero;
}
