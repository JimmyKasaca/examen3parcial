using Microsoft.EntityFrameworkCore;
using NominaUnicah.Datos;
using NominaUnicah.Models;

namespace NominaUnicah.Services;

public class ResultadoOperacion
{
    public bool Exito { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public int? PlanillaId { get; set; }

    public static ResultadoOperacion Ok(string mensaje, int? planillaId = null) =>
        new() { Exito = true, Mensaje = mensaje, PlanillaId = planillaId };

    public static ResultadoOperacion Error(string mensaje) =>
        new() { Exito = false, Mensaje = mensaje };
}

public class PlanillaService
{
    private readonly NominaContext _context;

    public PlanillaService(NominaContext context)
    {
        _context = context;
    }

    public async Task<ResultadoOperacion> GenerarAsync(int anio, int mes)
    {
        if (mes < 1 || mes > 12 || anio < 2000 || anio > 2100)
        {
            return ResultadoOperacion.Error("Periodo no valido.");
        }

        var planillas = await _context.Planillas.AsNoTracking().ToListAsync();

        if (planillas.Any(p => p.Anio == anio && p.Mes == mes && p.Estado != EstadoPlanilla.Anulada))
        {
            return ResultadoOperacion.Error($"Ya existe una planilla vigente para el periodo {anio}-{mes:D2}.");
        }

        var pendiente = planillas.FirstOrDefault(p =>
            p.Estado == EstadoPlanilla.Borrador || p.Estado == EstadoPlanilla.Aprobada);
        if (pendiente != null)
        {
            return ResultadoOperacion.Error(
                $"La planilla {pendiente.Periodo} esta en estado {pendiente.Estado}. Debe pagarla o anularla antes de generar otro periodo.");
        }

        var planilla = new Planilla
        {
            Anio = anio,
            Mes = mes,
            Estado = EstadoPlanilla.Borrador,
            FechaGeneracion = DateTime.Now
        };

        await CalcularDetallesAsync(planilla);
        _context.Planillas.Add(planilla);
        await _context.SaveChangesAsync();

        return ResultadoOperacion.Ok($"Planilla {planilla.Periodo} generada en borrador.", planilla.Id);
    }

    public async Task<ResultadoOperacion> RecalcularAsync(int id)
    {
        var planilla = await _context.Planillas.Include(p => p.Detalles).FirstOrDefaultAsync(p => p.Id == id);
        if (planilla == null)
        {
            return ResultadoOperacion.Error("La planilla no existe.");
        }

        if (planilla.Estado != EstadoPlanilla.Borrador)
        {
            return ResultadoOperacion.Error("Solo se puede recalcular una planilla en borrador.");
        }

        _context.DetallesPlanilla.RemoveRange(planilla.Detalles);
        planilla.Detalles.Clear();
        await CalcularDetallesAsync(planilla);
        planilla.FechaGeneracion = DateTime.Now;
        await _context.SaveChangesAsync();

        return ResultadoOperacion.Ok($"Planilla {planilla.Periodo} recalculada.", planilla.Id);
    }

    public async Task<ResultadoOperacion> AprobarAsync(int id)
    {
        var planilla = await _context.Planillas.FirstOrDefaultAsync(p => p.Id == id);
        if (planilla == null)
        {
            return ResultadoOperacion.Error("La planilla no existe.");
        }

        if (planilla.Estado != EstadoPlanilla.Borrador)
        {
            return ResultadoOperacion.Error("Solo se puede aprobar una planilla en borrador.");
        }

        planilla.Estado = EstadoPlanilla.Aprobada;
        await _context.SaveChangesAsync();
        return ResultadoOperacion.Ok($"Planilla {planilla.Periodo} aprobada.", planilla.Id);
    }

    public async Task<ResultadoOperacion> PagarAsync(int id)
    {
        var planilla = await _context.Planillas.Include(p => p.Detalles).FirstOrDefaultAsync(p => p.Id == id);
        if (planilla == null)
        {
            return ResultadoOperacion.Error("La planilla no existe.");
        }

        if (planilla.Estado != EstadoPlanilla.Aprobada)
        {
            return ResultadoOperacion.Error("Solo se puede pagar una planilla aprobada.");
        }

        var prestamos = await _context.Prestamos.OrderBy(p => p.Id).ToListAsync();
        foreach (var detalle in planilla.Detalles.Where(d => d.Prestamos > 0))
        {
            var pendiente = detalle.Prestamos;
            foreach (var prestamo in prestamos.Where(p => p.EmpleadoId == detalle.EmpleadoId && p.SaldoPendiente > 0))
            {
                var abono = Math.Min(Math.Min(prestamo.CuotaMensual, prestamo.SaldoPendiente), pendiente);
                prestamo.SaldoPendiente -= abono;
                pendiente -= abono;
                if (pendiente <= 0)
                {
                    break;
                }
            }
        }

        planilla.Estado = EstadoPlanilla.Pagada;
        await _context.SaveChangesAsync();
        return ResultadoOperacion.Ok($"Planilla {planilla.Periodo} pagada. Se actualizaron los saldos de prestamos.", planilla.Id);
    }

    public async Task<ResultadoOperacion> AnularAsync(int id)
    {
        var planilla = await _context.Planillas.FirstOrDefaultAsync(p => p.Id == id);
        if (planilla == null)
        {
            return ResultadoOperacion.Error("La planilla no existe.");
        }

        if (planilla.Estado == EstadoPlanilla.Pagada)
        {
            return ResultadoOperacion.Error("Una planilla pagada no se puede anular. Registre un ajuste para el siguiente periodo.");
        }

        if (planilla.Estado == EstadoPlanilla.Anulada)
        {
            return ResultadoOperacion.Error("La planilla ya esta anulada.");
        }

        planilla.Estado = EstadoPlanilla.Anulada;
        await _context.SaveChangesAsync();
        return ResultadoOperacion.Ok($"Planilla {planilla.Periodo} anulada.", planilla.Id);
    }

    private async Task CalcularDetallesAsync(Planilla planilla)
    {
        var inicio = new DateTime(planilla.Anio, planilla.Mes, 1);
        var fin = inicio.AddMonths(1).AddDays(-1);

        var parametros = await _context.Parametros.AsNoTracking().FirstAsync(p => p.Id == 1);
        var tramos = await _context.TramosIsr.AsNoTracking().OrderBy(t => t.Orden).ToListAsync();
        var empleados = await _context.Empleados.AsNoTracking()
            .Include(e => e.Departamento)
            .OrderBy(e => e.Codigo)
            .ToListAsync();
        var horasExtra = await _context.HorasExtra.AsNoTracking()
            .Where(h => h.Fecha >= inicio && h.Fecha <= fin && h.Aprobada)
            .OrderBy(h => h.Id)
            .ToListAsync();
        var ausencias = await _context.Ausencias.AsNoTracking()
            .Where(a => a.Fecha >= inicio && a.Fecha <= fin && !a.ConGoce)
            .ToListAsync();
        var ajustes = await _context.Ajustes.AsNoTracking()
            .Where(a => a.Anio == planilla.Anio && a.Mes == planilla.Mes)
            .ToListAsync();
        var prestamos = await _context.Prestamos.AsNoTracking().OrderBy(p => p.Id).ToListAsync();

        foreach (var empleado in empleados)
        {
            if (empleado.FechaIngreso.Date > fin)
            {
                continue;
            }

            if (empleado.FechaBaja.HasValue && empleado.FechaBaja.Value.Date < inicio)
            {
                continue;
            }

            var entrada = new EntradaCalculo
            {
                SalarioMensual = empleado.SalarioMensual,
                FechaIngreso = empleado.FechaIngreso,
                FechaBaja = empleado.FechaBaja,
                Anio = planilla.Anio,
                Mes = planilla.Mes,
                DiasAusenciaSinGoce = ausencias.Where(a => a.EmpleadoId == empleado.Id).Sum(a => a.Dias),
                HorasExtra = horasExtra.Where(h => h.EmpleadoId == empleado.Id).ToList(),
                Ajustes = ajustes.Where(a => a.EmpleadoId == empleado.Id).ToList(),
                Prestamos = prestamos.Where(p => p.EmpleadoId == empleado.Id).ToList()
            };

            var calculo = CalculadoraNomina.Calcular(entrada, parametros, tramos);

            planilla.Detalles.Add(new DetallePlanilla
            {
                EmpleadoId = empleado.Id,
                CodigoEmpleado = empleado.Codigo,
                NombreEmpleado = empleado.Nombre,
                Departamento = empleado.Departamento?.Nombre ?? string.Empty,
                SalarioMensual = empleado.SalarioMensual,
                DiasTrabajados = calculo.DiasTrabajados,
                SalarioDevengado = calculo.SalarioDevengado,
                HorasExtra = calculo.HorasExtra,
                Ajustes = calculo.Ajustes,
                TotalIngresos = calculo.TotalIngresos,
                Ihss = calculo.Ihss,
                Rap = calculo.Rap,
                Isr = calculo.Isr,
                Prestamos = calculo.Prestamos,
                OtrasDeducciones = calculo.OtrasDeducciones,
                TotalDeducciones = calculo.TotalDeducciones,
                Neto = calculo.Neto
            });
        }

        planilla.TotalIngresos = planilla.Detalles.Sum(d => d.TotalIngresos);
        planilla.TotalDeducciones = planilla.Detalles.Sum(d => d.TotalDeducciones);
        planilla.TotalNeto = planilla.Detalles.Sum(d => d.Neto);
    }
}
