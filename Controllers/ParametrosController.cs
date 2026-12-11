using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NominaUnicah.Datos;
using NominaUnicah.Models;

namespace NominaUnicah.Controllers;

public class ParametrosController : Controller
{
    private readonly NominaContext _context;

    public ParametrosController(NominaContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        return View(new ParametrosViewModel
        {
            Parametros = await _context.Parametros.AsNoTracking().FirstAsync(p => p.Id == 1),
            Tramos = await _context.TramosIsr.AsNoTracking().OrderBy(t => t.Orden).ToListAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> Guardar([Bind(Prefix = "Parametros")] ParametrosNomina cambios)
    {
        var valores = new[]
        {
            cambios.TechoIhss, cambios.TasaIhssEm, cambios.TasaIhssIvm, cambios.TasaRap,
            cambios.RecargoDiurna, cambios.RecargoMixta, cambios.RecargoNocturna, cambios.GastosMedicos
        };

        if (!ModelState.IsValid || valores.Any(v => v < 0))
        {
            TempData["Error"] = "Revise los valores: deben ser numeros no negativos.";
            return RedirectToAction(nameof(Index));
        }

        var parametros = await _context.Parametros.FirstAsync(p => p.Id == 1);
        parametros.TechoIhss = cambios.TechoIhss;
        parametros.TasaIhssEm = cambios.TasaIhssEm;
        parametros.TasaIhssIvm = cambios.TasaIhssIvm;
        parametros.TasaRap = cambios.TasaRap;
        parametros.RecargoDiurna = cambios.RecargoDiurna;
        parametros.RecargoMixta = cambios.RecargoMixta;
        parametros.RecargoNocturna = cambios.RecargoNocturna;
        parametros.GastosMedicos = cambios.GastosMedicos;
        await _context.SaveChangesAsync();

        TempData["Exito"] = "Parametros guardados. Las planillas ya generadas no cambian hasta que se recalculen.";
        return RedirectToAction(nameof(Index));
    }
}
