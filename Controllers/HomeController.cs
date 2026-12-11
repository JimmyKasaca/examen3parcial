using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NominaUnicah.Datos;
using NominaUnicah.Models;

namespace NominaUnicah.Controllers;

public class HomeController : Controller
{
    private readonly NominaContext _context;
    private readonly SemillaExamen _semilla;

    public HomeController(NominaContext context, SemillaExamen semilla)
    {
        _context = context;
        _semilla = semilla;
    }

    public async Task<IActionResult> Index()
    {
        var prestamos = await _context.Prestamos.AsNoTracking().ToListAsync();
        var modelo = new InicioViewModel
        {
            EmpleadosVigentes = await _context.Empleados.CountAsync(e => e.FechaBaja == null),
            PrestamosConSaldo = prestamos.Count(p => p.SaldoPendiente > 0),
            HorasExtraPendientes = await _context.HorasExtra.CountAsync(h => !h.Aprobada),
            Escenario = _semilla.EscenarioActual(),
            Planillas = await _context.Planillas.AsNoTracking()
                .OrderByDescending(p => p.Anio).ThenByDescending(p => p.Mes).ThenByDescending(p => p.Id)
                .ToListAsync()
        };

        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> Restaurar(int escenario)
    {
        if (escenario < 1 || escenario > SemillaExamen.TotalEscenarios)
        {
            TempData["Error"] = "Elija un escenario entre 1 y " + SemillaExamen.TotalEscenarios + ".";
            return RedirectToAction(nameof(Index));
        }

        await _semilla.RestaurarAsync(escenario);
        TempData["Exito"] = $"Escenario {escenario} cargado con sus datos iniciales.";
        return RedirectToAction(nameof(Index));
    }
}
