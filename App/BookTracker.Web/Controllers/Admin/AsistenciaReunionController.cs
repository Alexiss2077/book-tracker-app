using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using BookTracker.Web.Data;
using BookTracker.Web.Models;
using BookTracker.Web.Infrastructure;

namespace BookTracker.Web.Controllers_Admin
{
    [Authorize(Policy = "Permiso:CLU_MODERAR_FORO")]
    public class AsistenciaReunionController : Controller
    {
        private readonly BookTrackerContext _context;

        public AsistenciaReunionController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: AsistenciaReunion
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.AsistenciaReunion.Include(a => a.IdMiembroClubNavigation).Include(a => a.IdReunionClubNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdAsistenciaReunion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: AsistenciaReunion/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var asistenciaReunion = await _context.AsistenciaReunion
                .Include(a => a.IdMiembroClubNavigation)
                .Include(a => a.IdReunionClubNavigation)
                .FirstOrDefaultAsync(m => m.IdAsistenciaReunion == id);
            if (asistenciaReunion == null)
            {
                return NotFound();
            }

            return View(asistenciaReunion);
        }

        // GET: AsistenciaReunion/Create
        public IActionResult Create()
        {
            ViewData["IdMiembroClub"] = new SelectList(_context.MiembroClub, "IdMiembroClub", "Descripcion");
            ViewData["IdReunionClub"] = new SelectList(_context.ReunionClub, "IdReunionClub", "TituloReunion");
            return View();
        }

        // POST: AsistenciaReunion/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdAsistenciaReunion,IdReunionClub,IdMiembroClub,EstadoAsistencia,FechaConfirmacion,Descripcion")] AsistenciaReunion asistenciaReunion)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(asistenciaReunion);
                try
                {
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex)
                {
                    // Valor único repetido, regla CHECK o llave foránea: se muestra el motivo en el formulario
                    this.AddDbUpdateError(ex, _context);
                }
            }
            ViewData["IdMiembroClub"] = new SelectList(_context.MiembroClub, "IdMiembroClub", "Descripcion", asistenciaReunion.IdMiembroClub);
            ViewData["IdReunionClub"] = new SelectList(_context.ReunionClub, "IdReunionClub", "TituloReunion", asistenciaReunion.IdReunionClub);
            return View(asistenciaReunion);
        }

        // GET: AsistenciaReunion/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var asistenciaReunion = await _context.AsistenciaReunion.FindAsync(id);
            if (asistenciaReunion == null)
            {
                return NotFound();
            }
            ViewData["IdMiembroClub"] = new SelectList(_context.MiembroClub, "IdMiembroClub", "Descripcion", asistenciaReunion.IdMiembroClub);
            ViewData["IdReunionClub"] = new SelectList(_context.ReunionClub, "IdReunionClub", "TituloReunion", asistenciaReunion.IdReunionClub);
            return View(asistenciaReunion);
        }

        // POST: AsistenciaReunion/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdAsistenciaReunion,IdReunionClub,IdMiembroClub,EstadoAsistencia,FechaConfirmacion,Descripcion")] AsistenciaReunion asistenciaReunion)
        {
            if (id != asistenciaReunion.IdAsistenciaReunion)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(asistenciaReunion);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AsistenciaReunionExists(asistenciaReunion.IdAsistenciaReunion))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (DbUpdateException ex)
                {
                    this.AddDbUpdateError(ex, _context);
                }
                if (ModelState.IsValid)
                {
                    return RedirectToAction(nameof(Index));
                }
            }
            ViewData["IdMiembroClub"] = new SelectList(_context.MiembroClub, "IdMiembroClub", "Descripcion", asistenciaReunion.IdMiembroClub);
            ViewData["IdReunionClub"] = new SelectList(_context.ReunionClub, "IdReunionClub", "TituloReunion", asistenciaReunion.IdReunionClub);
            return View(asistenciaReunion);
        }

        // GET: AsistenciaReunion/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var asistenciaReunion = await _context.AsistenciaReunion
                .Include(a => a.IdMiembroClubNavigation)
                .Include(a => a.IdReunionClubNavigation)
                .FirstOrDefaultAsync(m => m.IdAsistenciaReunion == id);
            if (asistenciaReunion == null)
            {
                return NotFound();
            }

            return View(asistenciaReunion);
        }

        // POST: AsistenciaReunion/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var asistenciaReunion = await _context.AsistenciaReunion.FindAsync(id);
            if (asistenciaReunion != null)
            {
                _context.AsistenciaReunion.Remove(asistenciaReunion);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool AsistenciaReunionExists(long id)
        {
            return _context.AsistenciaReunion.Any(e => e.IdAsistenciaReunion == id);
        }
    }
}
