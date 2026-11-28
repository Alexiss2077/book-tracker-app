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
using BookTracker.Web.Security;
using BookTracker.Web.Infrastructure;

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
            var query = _context.Resena.Include(r => r.IdCicloLecturaNavigation)
                .ThenInclude(c => c.IdEjemplarUsuarioNavigation);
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
            SensitiveFieldProtector.MaskIfNotOwner(User, items);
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
                .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdResena == id);
            if (resena == null)
            {
                return NotFound();
            }

            SensitiveFieldProtector.MaskIfNotOwner(User, resena);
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

            var resena = await _context.Resena.AsNoTracking().Include(x => x.IdCicloLecturaNavigation).ThenInclude(c => c.IdEjemplarUsuarioNavigation).FirstOrDefaultAsync(x => x.IdResena == id);
            if (resena == null)
            {
                return NotFound();
            }
            if (!SensitiveFieldProtector.IsOwner(User, resena)) return Forbid();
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
            var existingRow = await _context.Resena.AsNoTracking().Include(x => x.IdCicloLecturaNavigation).ThenInclude(c => c.IdEjemplarUsuarioNavigation).FirstOrDefaultAsync(x => x.IdResena == id);
            if (existingRow == null) return NotFound();
            if (!SensitiveFieldProtector.IsOwner(User, existingRow)) return Forbid();
            resena.CreadoPor = existingRow.CreadoPor;
            resena.FechaCreacion = existingRow.FechaCreacion;
            resena.Estatus = existingRow.Estatus;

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
                catch (DbUpdateException ex)
                {
                    this.AddDbUpdateError(ex, _context);
                }
                if (ModelState.IsValid)
                {
                    return RedirectToAction(nameof(Index));
                }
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
                .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdResena == id);
            if (resena == null)
            {
                return NotFound();
            }
            if (!SensitiveFieldProtector.IsOwner(User, resena)) return Forbid();

            return View(resena);
        }

        // POST: Resena/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var resena = await _context.Resena.Include(x => x.IdCicloLecturaNavigation).ThenInclude(c => c.IdEjemplarUsuarioNavigation).FirstOrDefaultAsync(x => x.IdResena == id);
            if (resena != null)
            {
                if (!SensitiveFieldProtector.IsOwner(User, resena)) return Forbid();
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
