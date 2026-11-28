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
    [Authorize(Policy = "Permiso:SEC_GESTION_USUARIOS")]
    public class PoliticaContrasenaController : Controller
    {
        private readonly BookTrackerContext _context;

        public PoliticaContrasenaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: PoliticaContrasena
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.PoliticaContrasena.Include(p => p.IdRolNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdPoliticaContrasena)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: PoliticaContrasena/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var politicaContrasena = await _context.PoliticaContrasena
                .Include(p => p.IdRolNavigation)
                .FirstOrDefaultAsync(m => m.IdPoliticaContrasena == id);
            if (politicaContrasena == null)
            {
                return NotFound();
            }

            return View(politicaContrasena);
        }

        // GET: PoliticaContrasena/Create
        public IActionResult Create()
        {
            ViewData["IdRol"] = new SelectList(_context.Rol, "IdRol", "NombreRol");
            return View();
        }

        // POST: PoliticaContrasena/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdPoliticaContrasena,IdRol,LongitudMinima,RequiereMayuscula,RequiereNumero,RequiereSimbolo,DiasVigencia,MaxIntentosFallidos,Descripcion")] PoliticaContrasena politicaContrasena)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(politicaContrasena);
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
            ViewData["IdRol"] = new SelectList(_context.Rol, "IdRol", "NombreRol", politicaContrasena.IdRol);
            return View(politicaContrasena);
        }

        // GET: PoliticaContrasena/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var politicaContrasena = await _context.PoliticaContrasena.FindAsync(id);
            if (politicaContrasena == null)
            {
                return NotFound();
            }
            ViewData["IdRol"] = new SelectList(_context.Rol, "IdRol", "NombreRol", politicaContrasena.IdRol);
            return View(politicaContrasena);
        }

        // POST: PoliticaContrasena/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdPoliticaContrasena,IdRol,LongitudMinima,RequiereMayuscula,RequiereNumero,RequiereSimbolo,DiasVigencia,MaxIntentosFallidos,Descripcion")] PoliticaContrasena politicaContrasena)
        {
            if (id != politicaContrasena.IdPoliticaContrasena)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(politicaContrasena);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PoliticaContrasenaExists(politicaContrasena.IdPoliticaContrasena))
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
            ViewData["IdRol"] = new SelectList(_context.Rol, "IdRol", "NombreRol", politicaContrasena.IdRol);
            return View(politicaContrasena);
        }

        // GET: PoliticaContrasena/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var politicaContrasena = await _context.PoliticaContrasena
                .Include(p => p.IdRolNavigation)
                .FirstOrDefaultAsync(m => m.IdPoliticaContrasena == id);
            if (politicaContrasena == null)
            {
                return NotFound();
            }

            return View(politicaContrasena);
        }

        // POST: PoliticaContrasena/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var politicaContrasena = await _context.PoliticaContrasena.FindAsync(id);
            if (politicaContrasena != null)
            {
                _context.PoliticaContrasena.Remove(politicaContrasena);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool PoliticaContrasenaExists(long id)
        {
            return _context.PoliticaContrasena.Any(e => e.IdPoliticaContrasena == id);
        }
    }
}
