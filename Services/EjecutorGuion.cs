using Microsoft.EntityFrameworkCore;
using NominaUnicah.Datos;
using NominaUnicah.Models;

namespace NominaUnicah.Services;

/// <summary>
/// Un paso del historial con el que se construyen los datos del examen (Datos/semilla.json).
/// </summary>
public class PasoGuion
{
    public string Op { get; set; } = string.Empty;
    public string? Empleado { get; set; }
    public int? Anio { get; set; }
    public int? Mes { get; set; }
    public DateTime? Fecha { get; set; }
    public decimal? Horas { get; set; }
    public TipoHoraExtra? Tipo { get; set; }
    public bool? Aprobada { get; set; }
    public int? Dias { get; set; }
    public bool? ConGoce { get; set; }
    public decimal? Monto { get; set; }
    public decimal? Cuota { get; set; }
    public string? Texto { get; set; }
    public decimal? Salario { get; set; }
    public string? Departamento { get; set; }
    public string? Nombre { get; set; }
    public string? Puesto { get; set; }
    public string? Clave { get; set; }
    public decimal? Valor { get; set; }
}

public class EjecutorGuion
{
    private readonly NominaContext _context;
    private readonly PlanillaService _planillas;

    public EjecutorGuion(NominaContext context, PlanillaService planillas)
    {
        _context = context;
        _planillas = planillas;
    }

    public async Task EjecutarAsync(IEnumerable<PasoGuion> pasos)
    {
        foreach (var paso in pasos)
        {
            await EjecutarAsync(paso);
        }
    }

    public async Task EjecutarAsync(PasoGuion paso)
    {
        switch (paso.Op)
        {
            case "horaExtra":
                _context.HorasExtra.Add(new HoraExtra
                {
                    EmpleadoId = await IdEmpleadoAsync(paso.Empleado),
                    Fecha = paso.Fecha!.Value.Date,
                    Horas = paso.Horas!.Value,
                    Tipo = paso.Tipo!.Value,
                    Aprobada = paso.Aprobada ?? true
                });
                await _context.SaveChangesAsync();
                break;

            case "ausencia":
                _context.Ausencias.Add(new Ausencia
                {
                    EmpleadoId = await IdEmpleadoAsync(paso.Empleado),
                    Fecha = paso.Fecha!.Value.Date,
                    Dias = paso.Dias!.Value,
                    ConGoce = paso.ConGoce ?? false
                });
                await _context.SaveChangesAsync();
                break;

            case "prestamo":
                _context.Prestamos.Add(new Prestamo
                {
                    EmpleadoId = await IdEmpleadoAsync(paso.Empleado),
                    Descripcion = paso.Texto ?? "Prestamo",
                    MontoOriginal = paso.Monto!.Value,
                    CuotaMensual = paso.Cuota!.Value,
                    SaldoPendiente = paso.Monto!.Value
                });
                await _context.SaveChangesAsync();
                break;

            case "ajuste":
                _context.Ajustes.Add(new Ajuste
                {
                    EmpleadoId = await IdEmpleadoAsync(paso.Empleado),
                    Anio = paso.Anio!.Value,
                    Mes = paso.Mes!.Value,
                    Monto = paso.Monto!.Value,
                    Motivo = paso.Texto ?? "Ajuste"
                });
                await _context.SaveChangesAsync();
                break;

            case "salario":
                (await EmpleadoAsync(paso.Empleado)).SalarioMensual = paso.Salario!.Value;
                await _context.SaveChangesAsync();
                break;

            case "traslado":
                (await EmpleadoAsync(paso.Empleado)).DepartamentoId = await IdDepartamentoAsync(paso.Departamento);
                await _context.SaveChangesAsync();
                break;

            case "baja":
                (await EmpleadoAsync(paso.Empleado)).FechaBaja = paso.Fecha!.Value.Date;
                await _context.SaveChangesAsync();
                break;

            case "alta":
                _context.Empleados.Add(new Empleado
                {
                    Codigo = paso.Empleado!,
                    Nombre = paso.Nombre!,
                    DepartamentoId = await IdDepartamentoAsync(paso.Departamento),
                    Puesto = paso.Puesto ?? "Sin puesto",
                    SalarioMensual = paso.Salario!.Value,
                    FechaIngreso = paso.Fecha!.Value.Date
                });
                await _context.SaveChangesAsync();
                break;

            case "parametro":
                var parametros = await _context.Parametros.FirstAsync(p => p.Id == 1);
                AsignarParametro(parametros, paso.Clave!, paso.Valor!.Value);
                await _context.SaveChangesAsync();
                break;

            case "generar":
                Exigir(await _planillas.GenerarAsync(paso.Anio!.Value, paso.Mes!.Value));
                break;

            case "recalcular":
                Exigir(await _planillas.RecalcularAsync(await IdPlanillaVigenteAsync(paso)));
                break;

            case "aprobar":
                Exigir(await _planillas.AprobarAsync(await IdPlanillaVigenteAsync(paso)));
                break;

            case "pagar":
                Exigir(await _planillas.PagarAsync(await IdPlanillaVigenteAsync(paso)));
                break;

            case "anular":
                Exigir(await _planillas.AnularAsync(await IdPlanillaVigenteAsync(paso)));
                break;

            default:
                throw new InvalidOperationException($"Paso no reconocido: {paso.Op}");
        }

        _context.ChangeTracker.Clear();
    }

    public static void AsignarParametro(ParametrosNomina parametros, string clave, decimal valor)
    {
        switch (clave)
        {
            case "TechoIhss": parametros.TechoIhss = valor; break;
            case "TasaIhssEm": parametros.TasaIhssEm = valor; break;
            case "TasaIhssIvm": parametros.TasaIhssIvm = valor; break;
            case "TasaRap": parametros.TasaRap = valor; break;
            case "RecargoDiurna": parametros.RecargoDiurna = valor; break;
            case "RecargoMixta": parametros.RecargoMixta = valor; break;
            case "RecargoNocturna": parametros.RecargoNocturna = valor; break;
            case "GastosMedicos": parametros.GastosMedicos = valor; break;
            default: throw new InvalidOperationException($"Parametro no reconocido: {clave}");
        }
    }

    private static void Exigir(ResultadoOperacion resultado)
    {
        if (!resultado.Exito)
        {
            throw new InvalidOperationException(resultado.Mensaje);
        }
    }

    private async Task<Empleado> EmpleadoAsync(string? codigo)
    {
        return await _context.Empleados.FirstAsync(e => e.Codigo == codigo);
    }

    private async Task<int> IdEmpleadoAsync(string? codigo)
    {
        return (await EmpleadoAsync(codigo)).Id;
    }

    private async Task<int> IdDepartamentoAsync(string? nombre)
    {
        return (await _context.Departamentos.FirstAsync(d => d.Nombre == nombre)).Id;
    }

    private async Task<int> IdPlanillaVigenteAsync(PasoGuion paso)
    {
        var planilla = await _context.Planillas.AsNoTracking()
            .Where(p => p.Anio == paso.Anio && p.Mes == paso.Mes && p.Estado != EstadoPlanilla.Anulada)
            .OrderByDescending(p => p.Id)
            .FirstAsync();
        return planilla.Id;
    }
}
