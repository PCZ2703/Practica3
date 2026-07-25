using ClaseEF.Data;
using ClaseEF.Models;
using ClaseEF.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ClaseEF.Controllers;

// Cualquier usuario logueado (Administrador o Cliente) puede entrar aqui.
// El filtrado fino se hace adentro de cada accion segun el rol.
public class CitasController : Controller
{
    private readonly ClaseEfContext _context;

    public CitasController(ClaseEfContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var servicios = await _context.Servicios.ToDictionaryAsync(s => s.Id, s => s.Nombre);

        var query = _context.CITAs.AsQueryable();

        // Si no es Administrador, se filtra para que solo vea las citas
        // registradas con su propio correo de cuenta.
        if (!User.IsInRole("Administrador"))
        {
            var miCorreo = User.Identity?.Name ?? string.Empty;
            query = query.Where(c => c.Correo == miCorreo);
        }

        var model = await query
            .OrderByDescending(c => c.FechaDeLaCita)
            .Select(c => new CitaListItemViewModel
            {
                Cita = c
            })
            .ToListAsync();

        foreach (var item in model)
        {
            item.NombreServicio = servicios.TryGetValue(item.Cita.IdServicio, out var nombre)
                ? nombre
                : "Sin servicio";
        }

        return View(model);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var cita = await _context.CITAs.FirstOrDefaultAsync(m => m.Id == id);
        if (cita is null)
        {
            return NotFound();
        }

        // Un Cliente no puede ver el detalle de una cita que no es suya,
        // aunque adivine el id en la URL.
        if (!User.IsInRole("Administrador") && cita.Correo != User.Identity?.Name)
        {
            return Forbid();
        }

        return View(await BuildDetailsViewModelAsync(cita));
    }

    public async Task<IActionResult> Create()
    {
        var cita = new CITA
        {
            FechaNacimiento = DateTime.Today.AddYears(-18),
            FechaDeLaCita = DateTime.Now.AddDays(1),
            FechaDeRegistro = DateTime.Now
        };

        // Al Cliente se le precarga (y se le bloqueara en la vista) su propio correo.
        if (!User.IsInRole("Administrador"))
        {
            cita.Correo = User.Identity?.Name ?? string.Empty;
        }

        return View(await BuildViewModelAsync(cita));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CitaFormViewModel viewModel)
    {
        if (!await _context.Servicios.AnyAsync())
        {
            ModelState.AddModelError("Cita.IdServicio", "Primero crea al menos un servicio.");
        }

        // Un Cliente no puede registrar una cita a nombre de otro correo,
        // aunque manipule el formulario: se lo forzamos en el servidor.
        if (!User.IsInRole("Administrador"))
        {
            viewModel.Cita.Correo = User.Identity?.Name ?? string.Empty;
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildViewModelAsync(viewModel.Cita));
        }

        viewModel.Cita.FechaDeRegistro = DateTime.Now;
        _context.Add(viewModel.Cita);
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Cita creada con Entity Framework.";
        return RedirectToAction(nameof(Index));
    }

    // Editar y eliminar citas queda reservado al Administrador.
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var cita = await _context.CITAs.FindAsync(id);
        if (cita is null)
        {
            return NotFound();
        }

        return View(await BuildViewModelAsync(cita));
    }

    [Authorize(Roles = "Administrador")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CitaFormViewModel viewModel)
    {
        if (id != viewModel.Cita.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildViewModelAsync(viewModel.Cita));
        }

        var citaDb = await _context.CITAs.FindAsync(id);
        if (citaDb is null)
        {
            return NotFound();
        }

        citaDb.NombreDeLaPersona = viewModel.Cita.NombreDeLaPersona;
        citaDb.Identificacion = viewModel.Cita.Identificacion;
        citaDb.Telefono = viewModel.Cita.Telefono;
        citaDb.Correo = viewModel.Cita.Correo;
        citaDb.FechaNacimiento = viewModel.Cita.FechaNacimiento;
        citaDb.Direccion = viewModel.Cita.Direccion;
        citaDb.MontoTotal = viewModel.Cita.MontoTotal;
        citaDb.FechaDeLaCita = viewModel.Cita.FechaDeLaCita;
        citaDb.IdServicio = viewModel.Cita.IdServicio;

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Cita actualizada con Entity Framework.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var cita = await _context.CITAs.FirstOrDefaultAsync(m => m.Id == id);
        if (cita is null)
        {
            return NotFound();
        }

        return View(await BuildDetailsViewModelAsync(cita));
    }

    [Authorize(Roles = "Administrador")]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var cita = await _context.CITAs.FindAsync(id);
        if (cita is not null)
        {
            _context.CITAs.Remove(cita);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Cita eliminada con Entity Framework.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<CitaFormViewModel> BuildViewModelAsync(CITA cita)
    {
        return new CitaFormViewModel
        {
            Cita = cita,
            Servicios = await _context.Servicios
                .OrderBy(s => s.Nombre)
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = $"{s.Nombre} | Monto: {s.Monto:C}"
                })
                .ToListAsync()
        };
    }

    private async Task<CitaDetailsViewModel> BuildDetailsViewModelAsync(CITA cita)
    {
        var servicio = await _context.Servicios
            .Where(s => s.Id == cita.IdServicio)
            .Select(s => s.Nombre)
            .FirstOrDefaultAsync() ?? "Sin servicio";

        return new CitaDetailsViewModel
        {
            Cita = cita,
            NombreServicio = servicio
        };
    }
}