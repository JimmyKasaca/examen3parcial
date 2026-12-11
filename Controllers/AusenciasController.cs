using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NominaUnicah.Datos;
using NominaUnicah.Models;

namespace NominaUnicah.Controllers;

public class AusenciasController : Controller
{
    private readonly NominaContext _context;

    public AusenciasController(NominaContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Empleados = await _context.Empleados.AsNoTracking().OrderBy(e => e.Codigo).ToListAsync();
        var registros = await _context.Ausencias.AsNoTracking()
            .Include(a => a.Empleado)
            .OrderByDescending(a => a.Fecha).ThenByDescending(a => a.Id)
            .ToListAsync();
        return View(registros);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AdministradorOPlanillero)]
    public async Task<IActionResult> Create(int empleadoId, DateTime fecha, int dias, bool conGoce)
    {
        if (!await _context.Empleados.AnyAsync(e => e.Id == empleadoId))
        {
            TempData["Error"] = "Seleccione un empleado.";
        }
        else if (dias < 1 || dias > 30)
        {
            TempData["Error"] = "Los dias deben estar entre 1 y 30.";
        }
        else if (fecha == default)
        {
            TempData["Error"] = "Indique la fecha.";
        }
        else
        {
            _context.Ausencias.Add(new Ausencia
            {
                EmpleadoId = empleadoId,
                Fecha = fecha.Date,
                Dias = dias,
                ConGoce = conGoce
            });
            await _context.SaveChangesAsync();
            TempData["Exito"] = "Ausencia registrada.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AdministradorOPlanillero)]
    public async Task<IActionResult> Delete(int id)
    {
        var registro = await _context.Ausencias.FindAsync(id);
        if (registro != null)
        {
            _context.Ausencias.Remove(registro);
            await _context.SaveChangesAsync();
            TempData["Exito"] = "Ausencia eliminada.";
        }

        return RedirectToAction(nameof(Index));
    }
}
