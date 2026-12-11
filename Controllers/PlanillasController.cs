using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NominaUnicah.Datos;
using NominaUnicah.Models;
using NominaUnicah.Services;

namespace NominaUnicah.Controllers;

public class PlanillasController : Controller
{
    private readonly NominaContext _context;
    private readonly PlanillaService _planillas;

    public PlanillasController(NominaContext context, PlanillaService planillas)
    {
        _context = context;
        _planillas = planillas;
    }

    public async Task<IActionResult> Index()
    {
        var planillas = await _context.Planillas.AsNoTracking()
            .Include(p => p.Detalles)
            .OrderByDescending(p => p.Anio).ThenByDescending(p => p.Mes).ThenByDescending(p => p.Id)
            .ToListAsync();
        return View(planillas);
    }

    public async Task<IActionResult> Details(int id)
    {
        var planilla = await _context.Planillas.AsNoTracking()
            .Include(p => p.Detalles)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (planilla == null)
        {
            return NotFound();
        }

        planilla.Detalles = planilla.Detalles.OrderBy(d => d.CodigoEmpleado).ToList();
        return View(planilla);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AdministradorOPlanillero)]
    public async Task<IActionResult> Generar(int anio, int mes)
    {
        var resultado = await _planillas.GenerarAsync(anio, mes);
        return Responder(resultado);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AdministradorOPlanillero)]
    public async Task<IActionResult> Recalcular(int id)
    {
        return Responder(await _planillas.RecalcularAsync(id));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> Aprobar(int id)
    {
        return Responder(await _planillas.AprobarAsync(id));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> Pagar(int id)
    {
        return Responder(await _planillas.PagarAsync(id));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> Anular(int id)
    {
        return Responder(await _planillas.AnularAsync(id));
    }

    private IActionResult Responder(ResultadoOperacion resultado)
    {
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Mensaje;
        return resultado.PlanillaId.HasValue
            ? RedirectToAction(nameof(Details), new { id = resultado.PlanillaId.Value })
            : RedirectToAction(nameof(Index));
    }
}
