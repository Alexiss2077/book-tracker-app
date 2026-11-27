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

namespace BookTracker.Web.Controllers_Admin
{
    [Authorize(Policy = "Permiso:COM_PUBLICAR_RESENA")]
    public class ResenaController : Controller
    {
        private readonly BookTrackerContext _context;

        public ResenaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: Resena
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.Resena.Include(r => r.IdCicloLecturaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdResena)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: Resena/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var resena = await _context.Resena
                .Include(r => r.IdCicloLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdResena == id);
            if (resena == null)
            {
                return NotFound();
            }

            return View(resena);
        }

        // GET: Resena/Create
        public IActionResult Create()
        {
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo");
            return View();
        }

        // POST: Resena/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdResena,IdCicloLectura,TituloResena,ContenidoResena,ContieneSpoilers,Visibilidad,FechaPublicacion,Descripcion")] Resena resena)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(resena);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", resena.IdCicloLectura);
            return View(resena);
        }

        // GET: Resena/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var resena = await _context.Resena.FindAsync(id);
            if (resena == null)
            {
                return NotFound();
            }
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", resena.IdCicloLectura);
            return View(resena);
        }

        // POST: Resena/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdResena,IdCicloLectura,TituloResena,ContenidoResena,ContieneSpoilers,Visibilidad,FechaPublicacion,Descripcion")] Resena resena)
        {
            if (id != resena.IdResena)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(resena);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ResenaExists(resena.IdResena))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", resena.IdCicloLectura);
            return View(resena);
        }

        // GET: Resena/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var resena = await _context.Resena
                .Include(r => r.IdCicloLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdResena == id);
            if (resena == null)
            {
                return NotFound();
            }

            return View(resena);
        }

        // POST: Resena/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var resena = await _context.Resena.FindAsync(id);
            if (resena != null)
            {
                _context.Resena.Remove(resena);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ResenaExists(long id)
        {
            return _context.Resena.Any(e => e.IdResena == id);
        }
    }
}
