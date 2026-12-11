using System.ComponentModel.DataAnnotations;

namespace NominaUnicah.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Ingrese el correo.")]
    [EmailAddress]
    [Display(Name = "Correo")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese la contrasena.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contrasena")]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public class InicioViewModel
{
    public int EmpleadosVigentes { get; set; }
    public int PrestamosConSaldo { get; set; }
    public int HorasExtraPendientes { get; set; }
    public int Escenario { get; set; }
    public List<Planilla> Planillas { get; set; } = new();
}

public class FilaReporteDepartamento
{
    public string Departamento { get; set; } = string.Empty;
    public int Empleados { get; set; }
    public decimal TotalIngresos { get; set; }
    public decimal TotalDeducciones { get; set; }
    public decimal TotalNeto { get; set; }
}

public class ReporteDepartamentosViewModel
{
    public int Anio { get; set; }
    public int Mes { get; set; }
    public List<FilaReporteDepartamento> Filas { get; set; } = new();
}

public class ParametrosViewModel
{
    public ParametrosNomina Parametros { get; set; } = new();
    public List<TramoIsr> Tramos { get; set; } = new();
}
