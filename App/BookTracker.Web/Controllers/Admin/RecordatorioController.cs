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
    public class RecordatorioController : Controller
    {
        private readonly BookTrackerContext _context;

        public RecordatorioController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: Recordatorio
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.Recordatorio.Include(r => r.IdCanalNotificacionNavigation).Include(r => r.IdHabitoLecturaNavigation).Include(r => r.IdMetaLecturaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdRecordatorio)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: Recordatorio/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var recordatorio = await _context.Recordatorio
                .Include(r => r.IdCanalNotificacionNavigation)
                .Include(r => r.IdHabitoLecturaNavigation)
                .Include(r => r.IdMetaLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdRecordatorio == id);
            if (recordatorio == null)
            {
                return NotFound();
            }

            return View(recordatorio);
        }

        // GET: Recordatorio/Create
        public IActionResult Create()
        {
            ViewData["IdCanalNotificacion"] = new SelectList(_context.CanalNotificacion, "IdCanalNotificacion", "NombreCanal");
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito");
            ViewData["IdMetaLectura"] = new SelectList(_context.MetaLectura, "IdMetaLectura", "TituloMeta");
            return View();
        }

        // POST: Recordatorio/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdRecordatorio,IdHabitoLectura,IdMetaLectura,IdCanalNotificacion,HoraRecordatorio,Frecuencia,ActivoRecordatorio,Descripcion")] Recordatorio recordatorio)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(recordatorio);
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
            ViewData["IdCanalNotificacion"] = new SelectList(_context.CanalNotificacion, "IdCanalNotificacion", "NombreCanal", recordatorio.IdCanalNotificacion);
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito", recordatorio.IdHabitoLectura);
            ViewData["IdMetaLectura"] = new SelectList(_context.MetaLectura, "IdMetaLectura", "TituloMeta", recordatorio.IdMetaLectura);
            return View(recordatorio);
        }

        // GET: Recordatorio/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var recordatorio = await _context.Recordatorio.FindAsync(id);
            if (recordatorio == null)
            {
                return NotFound();
            }
            ViewData["IdCanalNotificacion"] = new SelectList(_context.CanalNotificacion, "IdCanalNotificacion", "NombreCanal", recordatorio.IdCanalNotificacion);
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito", recordatorio.IdHabitoLectura);
            ViewData["IdMetaLectura"] = new SelectList(_context.MetaLectura, "IdMetaLectura", "TituloMeta", recordatorio.IdMetaLectura);
            return View(recordatorio);
        }

        // POST: Recordatorio/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdRecordatorio,IdHabitoLectura,IdMetaLectura,IdCanalNotificacion,HoraRecordatorio,Frecuencia,ActivoRecordatorio,Descripcion")] Recordatorio recordatorio)
        {
            if (id != recordatorio.IdRecordatorio)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(recordatorio);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RecordatorioExists(recordatorio.IdRecordatorio))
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
            ViewData["IdCanalNotificacion"] = new SelectList(_context.CanalNotificacion, "IdCanalNotificacion", "NombreCanal", recordatorio.IdCanalNotificacion);
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito", recordatorio.IdHabitoLectura);
            ViewData["IdMetaLectura"] = new SelectList(_context.MetaLectura, "IdMetaLectura", "TituloMeta", recordatorio.IdMetaLectura);
            return View(recordatorio);
        }

        // GET: Recordatorio/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var recordatorio = await _context.Recordatorio
                .Include(r => r.IdCanalNotificacionNavigation)
                .Include(r => r.IdHabitoLecturaNavigation)
                .Include(r => r.IdMetaLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdRecordatorio == id);
            if (recordatorio == null)
            {
                return NotFound();
            }

            return View(recordatorio);
        }

        // POST: Recordatorio/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var recordatorio = await _context.Recordatorio.FindAsync(id);
            if (recordatorio != null)
            {
                _context.Recordatorio.Remove(recordatorio);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool RecordatorioExists(long id)
        {
            return _context.Recordatorio.Any(e => e.IdRecordatorio == id);
        }
    }
}
