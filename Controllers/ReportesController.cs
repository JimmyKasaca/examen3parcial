using Microsoft.AspNetCore.Mvc;
using NominaUnicah.Models;
using NominaUnicah.Services;

namespace NominaUnicah.Controllers;

public class ReportesController : Controller
{
    private readonly ReporteService _reportes;

    public ReportesController(ReporteService reportes)
    {
        _reportes = reportes;
    }

    public async Task<IActionResult> Departamentos(int anio = 2026, int mes = 11)
    {
        return View(new ReporteDepartamentosViewModel
        {
            Anio = anio,
            Mes = mes,
            Filas = await _reportes.PorDepartamentoAsync(anio, mes)
        });
    }
}
