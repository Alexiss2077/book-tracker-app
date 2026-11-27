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
    [Authorize(Policy = "Permiso:AUD_CONSULTAR_BITACORA")]
    public class AuditoriaTransaccionController : Controller
    {
        private readonly BookTrackerContext _context;

        public AuditoriaTransaccionController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: AuditoriaTransaccion
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.AuditoriaTransaccion.Include(a => a.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdAuditoriaTransaccion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: AuditoriaTransaccion/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var auditoriaTransaccion = await _context.AuditoriaTransaccion
                .Include(a => a.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdAuditoriaTransaccion == id);
            if (auditoriaTransaccion == null)
            {
                return NotFound();
            }

            return View(auditoriaTransaccion);
        }

        // GET: AuditoriaTransaccion/Create
        public IActionResult Create()
        {
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: AuditoriaTransaccion/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdAuditoriaTransaccion,IdUsuario,NombreTabla,IdRegistroAfectado,TipoOperacion,IpOrigen,FechaOperacion,Descripcion")] AuditoriaTransaccion auditoriaTransaccion)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(auditoriaTransaccion);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", auditoriaTransaccion.IdUsuario);
            return View(auditoriaTransaccion);
        }

        // GET: AuditoriaTransaccion/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var auditoriaTransaccion = await _context.AuditoriaTransaccion.FindAsync(id);
            if (auditoriaTransaccion == null)
            {
                return NotFound();
            }
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", auditoriaTransaccion.IdUsuario);
            return View(auditoriaTransaccion);
        }

        // POST: AuditoriaTransaccion/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdAuditoriaTransaccion,IdUsuario,NombreTabla,IdRegistroAfectado,TipoOperacion,IpOrigen,FechaOperacion,Descripcion")] AuditoriaTransaccion auditoriaTransaccion)
        {
            if (id != auditoriaTransaccion.IdAuditoriaTransaccion)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(auditoriaTransaccion);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AuditoriaTransaccionExists(auditoriaTransaccion.IdAuditoriaTransaccion))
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", auditoriaTransaccion.IdUsuario);
            return View(auditoriaTransaccion);
        }

        // GET: AuditoriaTransaccion/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var auditoriaTransaccion = await _context.AuditoriaTransaccion
                .Include(a => a.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdAuditoriaTransaccion == id);
            if (auditoriaTransaccion == null)
            {
                return NotFound();
            }

            return View(auditoriaTransaccion);
        }

        // POST: AuditoriaTransaccion/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var auditoriaTransaccion = await _context.AuditoriaTransaccion.FindAsync(id);
            if (auditoriaTransaccion != null)
            {
                _context.AuditoriaTransaccion.Remove(auditoriaTransaccion);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool AuditoriaTransaccionExists(long id)
        {
            return _context.AuditoriaTransaccion.Any(e => e.IdAuditoriaTransaccion == id);
        }
    }
}
