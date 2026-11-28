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
    [Authorize(Policy = "Permiso:ARCO_RESOLVER")]
    public class SolicitudArcoController : Controller
    {
        private readonly BookTrackerContext _context;

        public SolicitudArcoController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: SolicitudArco
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.SolicitudArco.Include(s => s.IdTipoSolicitudArcoNavigation).Include(s => s.IdUsuarioNavigation).AsNoTracking();
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdSolicitudArco)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            SensitiveFieldProtector.MaskIfNotOwner(User, items);
            return View(items);
        }

        // GET: SolicitudArco/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var solicitudArco = await _context.SolicitudArco
                .Include(s => s.IdTipoSolicitudArcoNavigation)
                .Include(s => s.IdUsuarioNavigation)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.IdSolicitudArco == id);
            if (solicitudArco == null)
            {
                return NotFound();
            }

            SensitiveFieldProtector.MaskIfNotOwner(User, solicitudArco);
            return View(solicitudArco);
        }

        // GET: SolicitudArco/Create
        public IActionResult Create()
        {
            ViewData["IdTipoSolicitudArco"] = new SelectList(_context.TipoSolicitudArco, "IdTipoSolicitudArco", "NombreTipo");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: SolicitudArco/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdSolicitudArco,IdUsuario,IdTipoSolicitudArco,Folio,EstadoSolicitud,DetalleSolicitud,Resolucion,FechaSolicitud,FechaResolucion,Descripcion")] SolicitudArco solicitudArco)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(solicitudArco);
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
            ViewData["IdTipoSolicitudArco"] = new SelectList(_context.TipoSolicitudArco, "IdTipoSolicitudArco", "NombreTipo", solicitudArco.IdTipoSolicitudArco);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", solicitudArco.IdUsuario);
            return View(solicitudArco);
        }

        // GET: SolicitudArco/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var solicitudArco = await _context.SolicitudArco.AsNoTracking().FirstOrDefaultAsync(x => x.IdSolicitudArco == id);
            if (solicitudArco == null)
            {
                return NotFound();
            }
            if (!SensitiveFieldProtector.IsOwner(User, solicitudArco)) return Forbid();
            ViewData["IdTipoSolicitudArco"] = new SelectList(_context.TipoSolicitudArco, "IdTipoSolicitudArco", "NombreTipo", solicitudArco.IdTipoSolicitudArco);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", solicitudArco.IdUsuario);
            return View(solicitudArco);
        }

        // POST: SolicitudArco/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdSolicitudArco,IdUsuario,IdTipoSolicitudArco,Folio,EstadoSolicitud,DetalleSolicitud,Resolucion,FechaSolicitud,FechaResolucion,Descripcion")] SolicitudArco solicitudArco)
        {
            if (id != solicitudArco.IdSolicitudArco)
            {
                return NotFound();
            }
            var existingRow = await _context.SolicitudArco.AsNoTracking().FirstOrDefaultAsync(x => x.IdSolicitudArco == id);
            if (existingRow == null) return NotFound();
            if (!SensitiveFieldProtector.IsOwner(User, existingRow)) return Forbid();
            solicitudArco.CreadoPor = existingRow.CreadoPor;
            solicitudArco.FechaCreacion = existingRow.FechaCreacion;
            solicitudArco.Estatus = existingRow.Estatus;

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(solicitudArco);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SolicitudArcoExists(solicitudArco.IdSolicitudArco))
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
            ViewData["IdTipoSolicitudArco"] = new SelectList(_context.TipoSolicitudArco, "IdTipoSolicitudArco", "NombreTipo", solicitudArco.IdTipoSolicitudArco);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", solicitudArco.IdUsuario);
            return View(solicitudArco);
        }

        // GET: SolicitudArco/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var solicitudArco = await _context.SolicitudArco
                .Include(s => s.IdTipoSolicitudArcoNavigation)
                .Include(s => s.IdUsuarioNavigation)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.IdSolicitudArco == id);
            if (solicitudArco == null)
            {
                return NotFound();
            }
            if (!SensitiveFieldProtector.IsOwner(User, solicitudArco)) return Forbid();

            return View(solicitudArco);
        }

        // POST: SolicitudArco/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var solicitudArco = await _context.SolicitudArco.FirstOrDefaultAsync(x => x.IdSolicitudArco == id);
            if (solicitudArco != null)
            {
                if (!SensitiveFieldProtector.IsOwner(User, solicitudArco)) return Forbid();
                _context.SolicitudArco.Remove(solicitudArco);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool SolicitudArcoExists(long id)
        {
            return _context.SolicitudArco.Any(e => e.IdSolicitudArco == id);
        }
    }
}
