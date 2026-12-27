using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using CitasMedicasApp.Data;
using CitasMedicasApp.Models;

namespace CitasMedicasApp.Controllers
{
    public class PacientesController : Controller
    {
        private readonly CitasMedicasContext _context;

        public PacientesController(CitasMedicasContext context)
        {
            _context = context;
        }

        // GET: Pacientes
        public async Task<IActionResult> Index()
        {
            return View(await _context.Pacientes.ToListAsync());
        }

        // GET: Pacientes/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var paciente = await _context.Pacientes
                .FirstOrDefaultAsync(m => m.PacienteId == id);
            if (paciente == null)
            {
                return NotFound();
            }

            return View(paciente);
        }

        // GET: Pacientes/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Pacientes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Dui,Nombres,Apellidos,FechaNacimiento,Sexo,Telefono,Correo,Direccion")] Paciente paciente)
        {
            ValidarNacimiento(paciente);
            if (ModelState.IsValid)
            {
                _context.Add(paciente);
                if (await _context.GuardarCatalogoAsync(ModelState, nameof(paciente.Dui),
                    "Ya hay un paciente con ese DUI."))
                    return RedirectToAction(nameof(Index));
            }
            return View(paciente);
        }

        // GET: Pacientes/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var paciente = await _context.Pacientes.FindAsync(id);
            if (paciente == null)
            {
                return NotFound();
            }
            return View(paciente);
        }

        // POST: Pacientes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("PacienteId,Dui,Nombres,Apellidos,FechaNacimiento,Sexo,Telefono,Correo,Direccion")] Paciente paciente)
        {
            if (id != paciente.PacienteId)
            {
                return NotFound();
            }

            ValidarNacimiento(paciente);
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(paciente);
                    _context.Entry(paciente).Property(p => p.FechaRegistro).IsModified = false;
                    if (await _context.GuardarCatalogoAsync(ModelState, nameof(paciente.Dui),
                        "Ya hay un paciente con ese DUI."))
                        return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PacienteExists(paciente.PacienteId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }
            return View(paciente);
        }

        // GET: Pacientes/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var paciente = await _context.Pacientes
                .FirstOrDefaultAsync(m => m.PacienteId == id);
            if (paciente == null)
            {
                return NotFound();
            }

            return View(paciente);
        }

        // POST: Pacientes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var paciente = await _context.Pacientes.FindAsync(id);
            if (paciente != null && !await _context.EliminarDelCatalogoAsync(paciente))
                TempData["Error"] = "No se puede eliminar el registro porque tiene citas asociadas.";
            return RedirectToAction(nameof(Index));
        }

        private void ValidarNacimiento(Paciente paciente)
        {
            if (paciente.FechaNacimiento == default || paciente.FechaNacimiento > DateOnly.FromDateTime(DateTime.Today))
                ModelState.AddModelError(nameof(paciente.FechaNacimiento), "Indica una fecha de nacimiento válida, hasta hoy.");
        }

        private bool PacienteExists(int id)
        {
            return _context.Pacientes.Any(e => e.PacienteId == id);
        }
    }
}
