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
    [Authorize(Policy = "Permiso:SEC_GESTION_SESIONES")]
    public class BitacoraAccesoController : Controller
    {
        private readonly BookTrackerContext _context;

        public BitacoraAccesoController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: BitacoraAcceso
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.BitacoraAcceso.Include(b => b.IdSesionUsuarioNavigation).Include(b => b.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdBitacoraAcceso)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: BitacoraAcceso/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bitacoraAcceso = await _context.BitacoraAcceso
                .Include(b => b.IdSesionUsuarioNavigation)
                .Include(b => b.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdBitacoraAcceso == id);
            if (bitacoraAcceso == null)
            {
                return NotFound();
            }

            return View(bitacoraAcceso);
        }

        // GET: BitacoraAcceso/Create
        public IActionResult Create()
        {
            ViewData["IdSesionUsuario"] = new SelectList(_context.SesionUsuario, "IdSesionUsuario", "IpOrigen");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: BitacoraAcceso/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdBitacoraAcceso,IdUsuario,IdSesionUsuario,CorreoIntentado,IpOrigen,Resultado,MotivoFallo,FechaEvento,Descripcion")] BitacoraAcceso bitacoraAcceso)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(bitacoraAcceso);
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
            ViewData["IdSesionUsuario"] = new SelectList(_context.SesionUsuario, "IdSesionUsuario", "IpOrigen", bitacoraAcceso.IdSesionUsuario);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", bitacoraAcceso.IdUsuario);
            return View(bitacoraAcceso);
        }

        // GET: BitacoraAcceso/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bitacoraAcceso = await _context.BitacoraAcceso.FindAsync(id);
            if (bitacoraAcceso == null)
            {
                return NotFound();
            }
            ViewData["IdSesionUsuario"] = new SelectList(_context.SesionUsuario, "IdSesionUsuario", "IpOrigen", bitacoraAcceso.IdSesionUsuario);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", bitacoraAcceso.IdUsuario);
            return View(bitacoraAcceso);
        }

        // POST: BitacoraAcceso/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdBitacoraAcceso,IdUsuario,IdSesionUsuario,CorreoIntentado,IpOrigen,Resultado,MotivoFallo,FechaEvento,Descripcion")] BitacoraAcceso bitacoraAcceso)
        {
            if (id != bitacoraAcceso.IdBitacoraAcceso)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(bitacoraAcceso);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BitacoraAccesoExists(bitacoraAcceso.IdBitacoraAcceso))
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
            ViewData["IdSesionUsuario"] = new SelectList(_context.SesionUsuario, "IdSesionUsuario", "IpOrigen", bitacoraAcceso.IdSesionUsuario);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", bitacoraAcceso.IdUsuario);
            return View(bitacoraAcceso);
        }

        // GET: BitacoraAcceso/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bitacoraAcceso = await _context.BitacoraAcceso
                .Include(b => b.IdSesionUsuarioNavigation)
                .Include(b => b.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdBitacoraAcceso == id);
            if (bitacoraAcceso == null)
            {
                return NotFound();
            }

            return View(bitacoraAcceso);
        }

        // POST: BitacoraAcceso/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var bitacoraAcceso = await _context.BitacoraAcceso.FindAsync(id);
            if (bitacoraAcceso != null)
            {
                _context.BitacoraAcceso.Remove(bitacoraAcceso);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool BitacoraAccesoExists(long id)
        {
            return _context.BitacoraAcceso.Any(e => e.IdBitacoraAcceso == id);
        }
    }
}
