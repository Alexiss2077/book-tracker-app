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
    public class ParticipanteRetoController : Controller
    {
        private readonly BookTrackerContext _context;

        public ParticipanteRetoController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: ParticipanteReto
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.ParticipanteReto.Include(p => p.IdRetoLecturaNavigation).Include(p => p.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdParticipanteReto)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: ParticipanteReto/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var participanteReto = await _context.ParticipanteReto
                .Include(p => p.IdRetoLecturaNavigation)
                .Include(p => p.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdParticipanteReto == id);
            if (participanteReto == null)
            {
                return NotFound();
            }

            return View(participanteReto);
        }

        // GET: ParticipanteReto/Create
        public IActionResult Create()
        {
            ViewData["IdRetoLectura"] = new SelectList(_context.RetoLectura, "IdRetoLectura", "NombreReto");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: ParticipanteReto/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdParticipanteReto,IdRetoLectura,IdUsuario,AvanceLibros,Completado,FechaInscripcion,Descripcion")] ParticipanteReto participanteReto)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(participanteReto);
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
            ViewData["IdRetoLectura"] = new SelectList(_context.RetoLectura, "IdRetoLectura", "NombreReto", participanteReto.IdRetoLectura);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", participanteReto.IdUsuario);
            return View(participanteReto);
        }

        // GET: ParticipanteReto/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var participanteReto = await _context.ParticipanteReto.FindAsync(id);
            if (participanteReto == null)
            {
                return NotFound();
            }
            ViewData["IdRetoLectura"] = new SelectList(_context.RetoLectura, "IdRetoLectura", "NombreReto", participanteReto.IdRetoLectura);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", participanteReto.IdUsuario);
            return View(participanteReto);
        }

        // POST: ParticipanteReto/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdParticipanteReto,IdRetoLectura,IdUsuario,AvanceLibros,Completado,FechaInscripcion,Descripcion")] ParticipanteReto participanteReto)
        {
            if (id != participanteReto.IdParticipanteReto)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(participanteReto);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ParticipanteRetoExists(participanteReto.IdParticipanteReto))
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
            ViewData["IdRetoLectura"] = new SelectList(_context.RetoLectura, "IdRetoLectura", "NombreReto", participanteReto.IdRetoLectura);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", participanteReto.IdUsuario);
            return View(participanteReto);
        }

        // GET: ParticipanteReto/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var participanteReto = await _context.ParticipanteReto
                .Include(p => p.IdRetoLecturaNavigation)
                .Include(p => p.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdParticipanteReto == id);
            if (participanteReto == null)
            {
                return NotFound();
            }

            return View(participanteReto);
        }

        // POST: ParticipanteReto/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var participanteReto = await _context.ParticipanteReto.FindAsync(id);
            if (participanteReto != null)
            {
                _context.ParticipanteReto.Remove(participanteReto);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ParticipanteRetoExists(long id)
        {
            return _context.ParticipanteReto.Any(e => e.IdParticipanteReto == id);
        }
    }
}
