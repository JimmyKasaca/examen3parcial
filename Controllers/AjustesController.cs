using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NominaUnicah.Datos;
using NominaUnicah.Models;

namespace NominaUnicah.Controllers;

public class AjustesController : Controller
{
    private readonly NominaContext _context;

    public AjustesController(NominaContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Empleados = await _context.Empleados.AsNoTracking().OrderBy(e => e.Codigo).ToListAsync();
        var ajustes = await _context.Ajustes.AsNoTracking()
            .Include(a => a.Empleado)
            .OrderByDescending(a => a.Anio).ThenByDescending(a => a.Mes).ThenByDescending(a => a.Id)
            .ToListAsync();
        return View(ajustes);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AdministradorOPlanillero)]
    public async Task<IActionResult> Create(int empleadoId, int anio, int mes, decimal monto, string motivo)
    {
        if (!await _context.Empleados.AnyAsync(e => e.Id == empleadoId))
        {
            TempData["Error"] = "Seleccione un empleado.";
        }
        else if (mes < 1 || mes > 12 || anio < 2000 || anio > 2100)
        {
            TempData["Error"] = "Periodo no valido.";
        }
        else if (monto == 0)
        {
            TempData["Error"] = "El monto no puede ser cero.";
        }
        else
        {
            _context.Ajustes.Add(new Ajuste
            {
                EmpleadoId = empleadoId,
                Anio = anio,
                Mes = mes,
                Monto = monto,
                Motivo = string.IsNullOrWhiteSpace(motivo) ? "Ajuste" : motivo.Trim()
            });
            await _context.SaveChangesAsync();
            TempData["Exito"] = "Ajuste registrado.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AdministradorOPlanillero)]
    public async Task<IActionResult> Delete(int id)
    {
        var ajuste = await _context.Ajustes.FindAsync(id);
        if (ajuste != null)
        {
            _context.Ajustes.Remove(ajuste);
            await _context.SaveChangesAsync();
            TempData["Exito"] = "Ajuste eliminado.";
        }

        return RedirectToAction(nameof(Index));
    }
}
