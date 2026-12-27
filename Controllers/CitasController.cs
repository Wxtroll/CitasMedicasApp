using CitasMedicasApp.Data;
using CitasMedicasApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CitasMedicasApp.Controllers;

public class CitasController(CitasMedicasContext context) : Controller
{
    private IQueryable<Cita> ConDetalles() => context.Citas.AsNoTracking()
        .Include(c => c.Consultorio).Include(c => c.Medico).Include(c => c.Paciente)
        .Include(c => c.Consulta);

    public async Task<IActionResult> Index() =>
        View(await ConDetalles().OrderBy(c => c.FechaHora).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var cita = await ConDetalles().SingleOrDefaultAsync(c => c.CitaId == id);
        return cita == null ? NotFound() : View(cita);
    }

    public Task<IActionResult> Create() => Formulario(new CitaForm());

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Create(CitaForm datos)
    {
        datos.CitaId = 0;
        return Guardar(datos);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var cita = await context.Citas.Include(c => c.Consulta).SingleOrDefaultAsync(c => c.CitaId == id);
        if (cita == null) return NotFound();
        if (!cita.Editable()) return Avisar();
        return await Formulario(CitaForm.Desde(cita));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CitaForm datos)
    {
        if (id <= 0 || id != datos.CitaId) return NotFound();
        return await Guardar(datos);
    }

    private async Task<IActionResult> Guardar(CitaForm datos)
    {
        if (ModelState.IsValid)
        {
            var error = await context.GuardarTurnoAsync(datos);
            if (error == null) return RedirectToAction(nameof(Index));
            if (error == Agenda.Cambio) return Avisar();
            ModelState.AddModelError("", error);
        }
        return await Formulario(datos);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var cita = await ConDetalles().SingleOrDefaultAsync(c => c.CitaId == id);
        if (cita == null) return NotFound();
        return cita.Editable() ? View(cita) : Avisar();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Cancelar(int id, byte[]? version) => Finalizar(id, version, eliminar: false);

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteConfirmed(int id, byte[]? version) => Finalizar(id, version, eliminar: true);

    private async Task<IActionResult> Finalizar(int id, byte[]? version, bool eliminar)
    {
        var cita = await context.Citas.Include(c => c.Consulta).SingleOrDefaultAsync(c => c.CitaId == id);
        if (cita == null || !cita.Editable() || !cita.MismaVersion(version)) return Avisar();
        if (eliminar) context.Citas.Remove(cita);
        else cita.Estado = "Cancelada";
        try
        {
            await context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateConcurrencyException) { return Avisar(); }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 547 })
        {
            return Avisar();
        }
    }

    private IActionResult Avisar()
    {
        TempData["Error"] = Agenda.Cambio;
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> Formulario(CitaForm datos)
    {
        ViewBag.Pacientes = new SelectList(await context.Pacientes.OrderBy(p => p.Apellidos)
            .Select(p => new { p.PacienteId, Nombre = p.Nombres + " " + p.Apellidos }).ToListAsync(),
            "PacienteId", "Nombre", datos.PacienteId);
        ViewBag.Medicos = new SelectList(await context.Medicos.Where(m => m.Activo).OrderBy(m => m.Apellidos)
            .Select(m => new { m.MedicoId, Nombre = m.Nombres + " " + m.Apellidos }).ToListAsync(),
            "MedicoId", "Nombre", datos.MedicoId);
        ViewBag.Consultorios = new SelectList(await context.Consultorios.Where(c => c.Activo).OrderBy(c => c.Numero)
            .ToListAsync(), "ConsultorioId", "Numero", datos.ConsultorioId);
        return View(datos);
    }
}
