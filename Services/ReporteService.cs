using Microsoft.EntityFrameworkCore;
using NominaUnicah.Datos;
using NominaUnicah.Models;

namespace NominaUnicah.Services;

public class ReporteService
{
    private readonly NominaContext _context;

    public ReporteService(NominaContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Totales de la planilla de un periodo agrupados por departamento.
    /// </summary>
    public async Task<List<FilaReporteDepartamento>> PorDepartamentoAsync(int anio, int mes)
    {
        var detalles = await _context.DetallesPlanilla
            .AsNoTracking()
            .Include(d => d.Planilla)
            .Include(d => d.Empleado)
                .ThenInclude(e => e!.Departamento)
            .Where(d => d.Planilla!.Anio == anio && d.Planilla.Mes == mes)
            .ToListAsync();

        return detalles
            .GroupBy(d => d.Empleado!.Departamento!.Nombre)
            .Select(grupo => new FilaReporteDepartamento
            {
                Departamento = grupo.Key,
                Empleados = grupo.Count(),
                TotalIngresos = grupo.Sum(d => d.TotalIngresos),
                TotalDeducciones = grupo.Sum(d => d.TotalDeducciones),
                TotalNeto = grupo.Sum(d => d.Neto)
            })
            .OrderBy(fila => fila.Departamento)
            .ToList();
    }
}
