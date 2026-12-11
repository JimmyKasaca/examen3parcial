using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NominaUnicah.Datos;
using NominaUnicah.Models;

namespace NominaUnicah.Controllers;

public class EmpleadosController : Controller
{
    private readonly NominaContext _context;

    public EmpleadosController(NominaContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var empleados = await _context.Empleados.AsNoTracking()
            .Include(e => e.Departamento)
            .OrderBy(e => e.Codigo)
            .ToListAsync();
        return View(empleados);
    }

    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> Create()
    {
        await CargarDepartamentosAsync();
        return View(new Empleado { FechaIngreso = new DateTime(2026, 11, 1) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> Create(Empleado empleado)
    {
        empleado.Codigo = (empleado.Codigo ?? string.Empty).Trim().ToUpperInvariant();
        empleado.Nombre = (empleado.Nombre ?? string.Empty).Trim();
        await ValidarAsync(empleado);

        if (!ModelState.IsValid)
        {
            await CargarDepartamentosAsync();
            return View(empleado);
        }

        empleado.FechaIngreso = empleado.FechaIngreso.Date;
        empleado.FechaBaja = empleado.FechaBaja?.Date;
        _context.Empleados.Add(empleado);
        await _context.SaveChangesAsync();
        TempData["Exito"] = $"Empleado {empleado.Codigo} registrado.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> Edit(int id)
    {
        var empleado = await _context.Empleados.FindAsync(id);
        if (empleado == null)
        {
            return NotFound();
        }

        await CargarDepartamentosAsync();
        return View(empleado);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> Edit(int id, Empleado empleado)
    {
        var existente = await _context.Empleados.FindAsync(id);
        if (existente == null)
        {
            return NotFound();
        }

        empleado.Id = id;
        empleado.Codigo = existente.Codigo;
        empleado.Nombre = (empleado.Nombre ?? string.Empty).Trim();
        ModelState.Remove(nameof(Empleado.Codigo));
        await ValidarAsync(empleado);

        if (!ModelState.IsValid)
        {
            await CargarDepartamentosAsync();
            return View(empleado);
        }

        existente.Nombre = empleado.Nombre;
        existente.DepartamentoId = empleado.DepartamentoId;
        existente.Puesto = empleado.Puesto;
        existente.SalarioMensual = empleado.SalarioMensual;
        existente.FechaIngreso = empleado.FechaIngreso.Date;
        existente.FechaBaja = empleado.FechaBaja?.Date;
        await _context.SaveChangesAsync();
        TempData["Exito"] = $"Empleado {existente.Codigo} actualizado.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidarAsync(Empleado empleado)
    {
        if (empleado.SalarioMensual <= 0)
        {
            ModelState.AddModelError(nameof(Empleado.SalarioMensual), "El salario debe ser mayor que cero.");
        }

        if (empleado.FechaBaja.HasValue && empleado.FechaBaja.Value.Date < empleado.FechaIngreso.Date)
        {
            ModelState.AddModelError(nameof(Empleado.FechaBaja), "La fecha de baja no puede ser anterior al ingreso.");
        }

        if (!await _context.Departamentos.AnyAsync(d => d.Id == empleado.DepartamentoId))
        {
            ModelState.AddModelError(nameof(Empleado.DepartamentoId), "Seleccione un departamento.");
        }

        if (empleado.Id == 0 && await _context.Empleados.AnyAsync(e => e.Codigo == empleado.Codigo))
        {
            ModelState.AddModelError(nameof(Empleado.Codigo), "Ya existe un empleado con ese codigo.");
        }
    }

    private async Task CargarDepartamentosAsync()
    {
        var departamentos = await _context.Departamentos.AsNoTracking().OrderBy(d => d.Nombre).ToListAsync();
        ViewBag.Departamentos = new SelectList(departamentos, nameof(Departamento.Id), nameof(Departamento.Nombre));
    }
}
