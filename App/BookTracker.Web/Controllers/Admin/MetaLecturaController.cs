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
    public class MetaLecturaController : Controller
    {
        private readonly BookTrackerContext _context;

        public MetaLecturaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: MetaLectura
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.MetaLectura.Include(m => m.IdTipoMetaNavigation).Include(m => m.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdMetaLectura)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: MetaLectura/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var metaLectura = await _context.MetaLectura
                .Include(m => m.IdTipoMetaNavigation)
                .Include(m => m.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdMetaLectura == id);
            if (metaLectura == null)
            {
                return NotFound();
            }

            return View(metaLectura);
        }

        // GET: MetaLectura/Create
        public IActionResult Create()
        {
            ViewData["IdTipoMeta"] = new SelectList(_context.TipoMeta, "IdTipoMeta", "NombreTipo");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: MetaLectura/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdMetaLectura,IdUsuario,IdTipoMeta,TituloMeta,ValorObjetivo,FechaInicio,FechaFin,EstadoMeta,Descripcion")] MetaLectura metaLectura)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(metaLectura);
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
            ViewData["IdTipoMeta"] = new SelectList(_context.TipoMeta, "IdTipoMeta", "NombreTipo", metaLectura.IdTipoMeta);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", metaLectura.IdUsuario);
            return View(metaLectura);
        }

        // GET: MetaLectura/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var metaLectura = await _context.MetaLectura.FindAsync(id);
            if (metaLectura == null)
            {
                return NotFound();
            }
            ViewData["IdTipoMeta"] = new SelectList(_context.TipoMeta, "IdTipoMeta", "NombreTipo", metaLectura.IdTipoMeta);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", metaLectura.IdUsuario);
            return View(metaLectura);
        }

        // POST: MetaLectura/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdMetaLectura,IdUsuario,IdTipoMeta,TituloMeta,ValorObjetivo,FechaInicio,FechaFin,EstadoMeta,Descripcion")] MetaLectura metaLectura)
        {
            if (id != metaLectura.IdMetaLectura)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(metaLectura);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MetaLecturaExists(metaLectura.IdMetaLectura))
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
            ViewData["IdTipoMeta"] = new SelectList(_context.TipoMeta, "IdTipoMeta", "NombreTipo", metaLectura.IdTipoMeta);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", metaLectura.IdUsuario);
            return View(metaLectura);
        }

        // GET: MetaLectura/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var metaLectura = await _context.MetaLectura
                .Include(m => m.IdTipoMetaNavigation)
                .Include(m => m.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdMetaLectura == id);
            if (metaLectura == null)
            {
                return NotFound();
            }

            return View(metaLectura);
        }

        // POST: MetaLectura/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var metaLectura = await _context.MetaLectura.FindAsync(id);
            if (metaLectura != null)
            {
                _context.MetaLectura.Remove(metaLectura);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MetaLecturaExists(long id)
        {
            return _context.MetaLectura.Any(e => e.IdMetaLectura == id);
        }
    }
}
