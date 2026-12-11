using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NominaUnicah.Datos;
using NominaUnicah.Models;

namespace NominaUnicah.Controllers;

public class HorasExtraController : Controller
{
    private readonly NominaContext _context;

    public HorasExtraController(NominaContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Empleados = await _context.Empleados.AsNoTracking().OrderBy(e => e.Codigo).ToListAsync();
        var registros = await _context.HorasExtra.AsNoTracking()
            .Include(h => h.Empleado)
            .OrderByDescending(h => h.Fecha).ThenByDescending(h => h.Id)
            .ToListAsync();
        return View(registros);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AdministradorOPlanillero)]
    public async Task<IActionResult> Create(int empleadoId, DateTime fecha, decimal horas, TipoHoraExtra tipo, bool aprobada)
    {
        if (!await _context.Empleados.AnyAsync(e => e.Id == empleadoId))
        {
            TempData["Error"] = "Seleccione un empleado.";
        }
        else if (horas <= 0 || horas > 12)
        {
            TempData["Error"] = "Las horas deben ser mayores que 0 y no superar 12 por registro.";
        }
        else if (fecha == default)
        {
            TempData["Error"] = "Indique la fecha.";
        }
        else
        {
            _context.HorasExtra.Add(new HoraExtra
            {
                EmpleadoId = empleadoId,
                Fecha = fecha.Date,
                Horas = horas,
                Tipo = tipo,
                Aprobada = aprobada
            });
            await _context.SaveChangesAsync();
            TempData["Exito"] = "Horas extra registradas.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> CambiarAprobacion(int id)
    {
        var registro = await _context.HorasExtra.FindAsync(id);
        if (registro == null)
        {
            return NotFound();
        }

        registro.Aprobada = !registro.Aprobada;
        await _context.SaveChangesAsync();
        TempData["Exito"] = registro.Aprobada ? "Registro aprobado." : "Registro marcado como no aprobado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AdministradorOPlanillero)]
    public async Task<IActionResult> Delete(int id)
    {
        var registro = await _context.HorasExtra.FindAsync(id);
        if (registro != null)
        {
            _context.HorasExtra.Remove(registro);
            await _context.SaveChangesAsync();
            TempData["Exito"] = "Registro eliminado.";
        }

        return RedirectToAction(nameof(Index));
    }
}
