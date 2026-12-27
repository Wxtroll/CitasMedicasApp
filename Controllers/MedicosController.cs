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
    public class MedicosController : Controller
    {
        private readonly CitasMedicasContext _context;

        public MedicosController(CitasMedicasContext context)
        {
            _context = context;
        }

        // GET: Medicos
        public async Task<IActionResult> Index()
        {
            var citasMedicasContext = _context.Medicos.Include(m => m.Especialidad);
            return View(await citasMedicasContext.ToListAsync());
        }

        // GET: Medicos/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var medico = await _context.Medicos
                .Include(m => m.Especialidad)
                .FirstOrDefaultAsync(m => m.MedicoId == id);
            if (medico == null)
            {
                return NotFound();
            }

            return View(medico);
        }

        // GET: Medicos/Create
        public IActionResult Create()
        {
            ViewData["EspecialidadId"] = new SelectList(_context.Especialidades, "EspecialidadId", "Nombre");
            return View();
        }

        // POST: Medicos/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("EspecialidadId,Nombres,Apellidos,NumeroJvpm,Telefono,Correo")] Medico medico)
        {
            ModelState.Remove("Especialidad");
            if (ModelState.IsValid)
            {
                medico.Activo = true;
                _context.Add(medico);
                if (await _context.GuardarCatalogoAsync(ModelState, nameof(medico.NumeroJvpm),
                    "Ya hay un médico con ese número de JVPM."))
                    return RedirectToAction(nameof(Index));
            }
            ViewData["EspecialidadId"] = new SelectList(_context.Especialidades, "EspecialidadId", "Nombre", medico.EspecialidadId);
            return View(medico);
        }

        // GET: Medicos/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var medico = await _context.Medicos.FindAsync(id);
            if (medico == null)
            {
                return NotFound();
            }
            ViewData["EspecialidadId"] = new SelectList(_context.Especialidades, "EspecialidadId", "Nombre", medico.EspecialidadId);
            return View(medico);
        }

        // POST: Medicos/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("MedicoId,EspecialidadId,Nombres,Apellidos,NumeroJvpm,Telefono,Correo,Activo")] Medico medico)
        {
            if (id != medico.MedicoId)
            {
                return NotFound();
            }

            ModelState.Remove("Especialidad");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(medico);
                    if (await _context.GuardarCatalogoAsync(ModelState, nameof(medico.NumeroJvpm),
                        "Ya hay un médico con ese número de JVPM."))
                        return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MedicoExists(medico.MedicoId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }
            ViewData["EspecialidadId"] = new SelectList(_context.Especialidades, "EspecialidadId", "Nombre", medico.EspecialidadId);
            return View(medico);
        }

        // GET: Medicos/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var medico = await _context.Medicos
                .Include(m => m.Especialidad)
                .FirstOrDefaultAsync(m => m.MedicoId == id);
            if (medico == null)
            {
                return NotFound();
            }

            return View(medico);
        }

        // POST: Medicos/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var medico = await _context.Medicos.FindAsync(id);
            if (medico != null && !await _context.EliminarDelCatalogoAsync(medico))
                TempData["Error"] = "No se puede eliminar el registro porque tiene citas asociadas.";
            return RedirectToAction(nameof(Index));
        }

        private bool MedicoExists(int id)
        {
            return _context.Medicos.Any(e => e.MedicoId == id);
        }
    }
}
