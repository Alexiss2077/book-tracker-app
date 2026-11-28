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
    [Authorize(Policy = "Permiso:SEC_GESTION_USUARIOS")]
    public class PerfilUsuarioController : Controller
    {
        private readonly BookTrackerContext _context;

        public PerfilUsuarioController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: PerfilUsuario
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.PerfilUsuario.Include(p => p.IdUsuarioNavigation).AsNoTracking();
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdPerfilUsuario)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            SensitiveFieldProtector.MaskIfNotOwner(User, items);
            return View(items);
        }

        // GET: PerfilUsuario/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var perfilUsuario = await _context.PerfilUsuario
                .Include(p => p.IdUsuarioNavigation)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.IdPerfilUsuario == id);
            if (perfilUsuario == null)
            {
                return NotFound();
            }

            SensitiveFieldProtector.MaskIfNotOwner(User, perfilUsuario);
            return View(perfilUsuario);
        }

        // GET: PerfilUsuario/Create
        public IActionResult Create()
        {
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: PerfilUsuario/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdPerfilUsuario,IdUsuario,Nombre,ApellidoPaterno,ApellidoMaterno,FechaNacimiento,Pais,Biografia,Descripcion")] PerfilUsuario perfilUsuario)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(perfilUsuario);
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", perfilUsuario.IdUsuario);
            return View(perfilUsuario);
        }

        // GET: PerfilUsuario/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var perfilUsuario = await _context.PerfilUsuario.AsNoTracking().FirstOrDefaultAsync(x => x.IdPerfilUsuario == id);
            if (perfilUsuario == null)
            {
                return NotFound();
            }
            if (!SensitiveFieldProtector.IsOwner(User, perfilUsuario)) return Forbid();
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", perfilUsuario.IdUsuario);
            return View(perfilUsuario);
        }

        // POST: PerfilUsuario/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdPerfilUsuario,IdUsuario,Nombre,ApellidoPaterno,ApellidoMaterno,FechaNacimiento,Pais,Biografia,Descripcion")] PerfilUsuario perfilUsuario)
        {
            if (id != perfilUsuario.IdPerfilUsuario)
            {
                return NotFound();
            }
            var existingRow = await _context.PerfilUsuario.AsNoTracking().FirstOrDefaultAsync(x => x.IdPerfilUsuario == id);
            if (existingRow == null) return NotFound();
            if (!SensitiveFieldProtector.IsOwner(User, existingRow)) return Forbid();
            perfilUsuario.CreadoPor = existingRow.CreadoPor;
            perfilUsuario.FechaCreacion = existingRow.FechaCreacion;
            perfilUsuario.Estatus = existingRow.Estatus;

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(perfilUsuario);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PerfilUsuarioExists(perfilUsuario.IdPerfilUsuario))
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", perfilUsuario.IdUsuario);
            return View(perfilUsuario);
        }

        // GET: PerfilUsuario/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var perfilUsuario = await _context.PerfilUsuario
                .Include(p => p.IdUsuarioNavigation)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.IdPerfilUsuario == id);
            if (perfilUsuario == null)
            {
                return NotFound();
            }
            if (!SensitiveFieldProtector.IsOwner(User, perfilUsuario)) return Forbid();

            return View(perfilUsuario);
        }

        // POST: PerfilUsuario/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var perfilUsuario = await _context.PerfilUsuario.FirstOrDefaultAsync(x => x.IdPerfilUsuario == id);
            if (perfilUsuario != null)
            {
                if (!SensitiveFieldProtector.IsOwner(User, perfilUsuario)) return Forbid();
                _context.PerfilUsuario.Remove(perfilUsuario);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool PerfilUsuarioExists(long id)
        {
            return _context.PerfilUsuario.Any(e => e.IdPerfilUsuario == id);
        }
    }
}
