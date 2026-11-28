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
    [Authorize(Policy = "Permiso:HAB_GESTION_METAS")]
    public class RegistroHabitoController : Controller
    {
        private readonly BookTrackerContext _context;

        public RegistroHabitoController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: RegistroHabito
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.RegistroHabito.Include(r => r.IdHabitoLecturaNavigation).Include(r => r.IdSesionLecturaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdRegistroHabito)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: RegistroHabito/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var registroHabito = await _context.RegistroHabito
                .Include(r => r.IdHabitoLecturaNavigation)
                .Include(r => r.IdSesionLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdRegistroHabito == id);
            if (registroHabito == null)
            {
                return NotFound();
            }

            return View(registroHabito);
        }

        // GET: RegistroHabito/Create
        public IActionResult Create()
        {
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito");
            ViewData["IdSesionLectura"] = new SelectList(_context.SesionLectura, "IdSesionLectura", "Descripcion");
            return View();
        }

        // POST: RegistroHabito/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdRegistroHabito,IdHabitoLectura,IdSesionLectura,FechaCumplimiento,MinutosRegistrados,Cumplido,Descripcion")] RegistroHabito registroHabito)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(registroHabito);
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
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito", registroHabito.IdHabitoLectura);
            ViewData["IdSesionLectura"] = new SelectList(_context.SesionLectura, "IdSesionLectura", "Descripcion", registroHabito.IdSesionLectura);
            return View(registroHabito);
        }

        // GET: RegistroHabito/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var registroHabito = await _context.RegistroHabito.FindAsync(id);
            if (registroHabito == null)
            {
                return NotFound();
            }
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito", registroHabito.IdHabitoLectura);
            ViewData["IdSesionLectura"] = new SelectList(_context.SesionLectura, "IdSesionLectura", "Descripcion", registroHabito.IdSesionLectura);
            return View(registroHabito);
        }

        // POST: RegistroHabito/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdRegistroHabito,IdHabitoLectura,IdSesionLectura,FechaCumplimiento,MinutosRegistrados,Cumplido,Descripcion")] RegistroHabito registroHabito)
        {
            if (id != registroHabito.IdRegistroHabito)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(registroHabito);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RegistroHabitoExists(registroHabito.IdRegistroHabito))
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
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito", registroHabito.IdHabitoLectura);
            ViewData["IdSesionLectura"] = new SelectList(_context.SesionLectura, "IdSesionLectura", "Descripcion", registroHabito.IdSesionLectura);
            return View(registroHabito);
        }

        // GET: RegistroHabito/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var registroHabito = await _context.RegistroHabito
                .Include(r => r.IdHabitoLecturaNavigation)
                .Include(r => r.IdSesionLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdRegistroHabito == id);
            if (registroHabito == null)
            {
                return NotFound();
            }

            return View(registroHabito);
        }

        // POST: RegistroHabito/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var registroHabito = await _context.RegistroHabito.FindAsync(id);
            if (registroHabito != null)
            {
                _context.RegistroHabito.Remove(registroHabito);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool RegistroHabitoExists(long id)
        {
            return _context.RegistroHabito.Any(e => e.IdRegistroHabito == id);
        }
    }
}
