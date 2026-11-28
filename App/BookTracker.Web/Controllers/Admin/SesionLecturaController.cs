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
    [Authorize(Policy = "Permiso:LEC_REGISTRAR_SESION")]
    public class SesionLecturaController : Controller
    {
        private readonly BookTrackerContext _context;

        public SesionLecturaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: SesionLectura
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.SesionLectura.Include(s => s.IdCicloLecturaNavigation).Include(s => s.IdDispositivoUsuarioNavigation).Include(s => s.IdLugarLecturaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdSesionLectura)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: SesionLectura/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var sesionLectura = await _context.SesionLectura
                .Include(s => s.IdCicloLecturaNavigation)
                .Include(s => s.IdDispositivoUsuarioNavigation)
                .Include(s => s.IdLugarLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdSesionLectura == id);
            if (sesionLectura == null)
            {
                return NotFound();
            }

            return View(sesionLectura);
        }

        // GET: SesionLectura/Create
        public IActionResult Create()
        {
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo");
            ViewData["IdDispositivoUsuario"] = new SelectList(_context.DispositivoUsuario, "IdDispositivoUsuario", "NombreDispositivo");
            ViewData["IdLugarLectura"] = new SelectList(_context.LugarLectura, "IdLugarLectura", "NombreLugar");
            return View();
        }

        // POST: SesionLectura/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdSesionLectura,IdCicloLectura,IdLugarLectura,IdDispositivoUsuario,FechaInicio,FechaFin,PaginaInicio,PaginaFin,MinutosNetos,PaginasPorMinuto,Descripcion")] SesionLectura sesionLectura)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(sesionLectura);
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
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", sesionLectura.IdCicloLectura);
            ViewData["IdDispositivoUsuario"] = new SelectList(_context.DispositivoUsuario, "IdDispositivoUsuario", "NombreDispositivo", sesionLectura.IdDispositivoUsuario);
            ViewData["IdLugarLectura"] = new SelectList(_context.LugarLectura, "IdLugarLectura", "NombreLugar", sesionLectura.IdLugarLectura);
            return View(sesionLectura);
        }

        // GET: SesionLectura/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var sesionLectura = await _context.SesionLectura.FindAsync(id);
            if (sesionLectura == null)
            {
                return NotFound();
            }
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", sesionLectura.IdCicloLectura);
            ViewData["IdDispositivoUsuario"] = new SelectList(_context.DispositivoUsuario, "IdDispositivoUsuario", "NombreDispositivo", sesionLectura.IdDispositivoUsuario);
            ViewData["IdLugarLectura"] = new SelectList(_context.LugarLectura, "IdLugarLectura", "NombreLugar", sesionLectura.IdLugarLectura);
            return View(sesionLectura);
        }

        // POST: SesionLectura/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdSesionLectura,IdCicloLectura,IdLugarLectura,IdDispositivoUsuario,FechaInicio,FechaFin,PaginaInicio,PaginaFin,MinutosNetos,PaginasPorMinuto,Descripcion")] SesionLectura sesionLectura)
        {
            if (id != sesionLectura.IdSesionLectura)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(sesionLectura);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SesionLecturaExists(sesionLectura.IdSesionLectura))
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
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", sesionLectura.IdCicloLectura);
            ViewData["IdDispositivoUsuario"] = new SelectList(_context.DispositivoUsuario, "IdDispositivoUsuario", "NombreDispositivo", sesionLectura.IdDispositivoUsuario);
            ViewData["IdLugarLectura"] = new SelectList(_context.LugarLectura, "IdLugarLectura", "NombreLugar", sesionLectura.IdLugarLectura);
            return View(sesionLectura);
        }

        // GET: SesionLectura/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var sesionLectura = await _context.SesionLectura
                .Include(s => s.IdCicloLecturaNavigation)
                .Include(s => s.IdDispositivoUsuarioNavigation)
                .Include(s => s.IdLugarLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdSesionLectura == id);
            if (sesionLectura == null)
            {
                return NotFound();
            }

            return View(sesionLectura);
        }

        // POST: SesionLectura/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var sesionLectura = await _context.SesionLectura.FindAsync(id);
            if (sesionLectura != null)
            {
                _context.SesionLectura.Remove(sesionLectura);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool SesionLecturaExists(long id)
        {
            return _context.SesionLectura.Any(e => e.IdSesionLectura == id);
        }
    }
}
