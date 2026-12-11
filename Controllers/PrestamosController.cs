using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NominaUnicah.Datos;
using NominaUnicah.Models;

namespace NominaUnicah.Controllers;

public class PrestamosController : Controller
{
    private readonly NominaContext _context;

    public PrestamosController(NominaContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Empleados = await _context.Empleados.AsNoTracking().OrderBy(e => e.Codigo).ToListAsync();
        var prestamos = await _context.Prestamos.AsNoTracking()
            .Include(p => p.Empleado)
            .OrderBy(p => p.Id)
            .ToListAsync();
        return View(prestamos);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> Create(int empleadoId, string descripcion, decimal monto, decimal cuota)
    {
        if (!await _context.Empleados.AnyAsync(e => e.Id == empleadoId))
        {
            TempData["Error"] = "Seleccione un empleado.";
        }
        else if (monto <= 0 || cuota <= 0 || cuota > monto)
        {
            TempData["Error"] = "El monto y la cuota deben ser mayores que cero y la cuota no puede superar el monto.";
        }
        else
        {
            _context.Prestamos.Add(new Prestamo
            {
                EmpleadoId = empleadoId,
                Descripcion = string.IsNullOrWhiteSpace(descripcion) ? "Prestamo" : descripcion.Trim(),
                MontoOriginal = monto,
                CuotaMensual = cuota,
                SaldoPendiente = monto
            });
            await _context.SaveChangesAsync();
            TempData["Exito"] = "Prestamo registrado.";
        }

        return RedirectToAction(nameof(Index));
    }
}
