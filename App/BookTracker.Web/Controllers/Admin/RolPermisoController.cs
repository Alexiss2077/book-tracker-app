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
    public class RolPermisoController : Controller
    {
        private readonly BookTrackerContext _context;

        public RolPermisoController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: RolPermiso
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.RolPermiso.Include(r => r.IdPermisoNavigation).Include(r => r.IdRolNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdRolPermiso)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: RolPermiso/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var rolPermiso = await _context.RolPermiso
                .Include(r => r.IdPermisoNavigation)
                .Include(r => r.IdRolNavigation)
                .FirstOrDefaultAsync(m => m.IdRolPermiso == id);
            if (rolPermiso == null)
            {
                return NotFound();
            }

            return View(rolPermiso);
        }

        // GET: RolPermiso/Create
        public IActionResult Create()
        {
            ViewData["IdPermiso"] = new SelectList(_context.Permiso, "IdPermiso", "CodigoPermiso");
            ViewData["IdRol"] = new SelectList(_context.Rol, "IdRol", "NombreRol");
            return View();
        }

        // POST: RolPermiso/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdRolPermiso,IdRol,IdPermiso,Descripcion")] RolPermiso rolPermiso)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(rolPermiso);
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
            ViewData["IdPermiso"] = new SelectList(_context.Permiso, "IdPermiso", "CodigoPermiso", rolPermiso.IdPermiso);
            ViewData["IdRol"] = new SelectList(_context.Rol, "IdRol", "NombreRol", rolPermiso.IdRol);
            return View(rolPermiso);
        }

        // GET: RolPermiso/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var rolPermiso = await _context.RolPermiso.FindAsync(id);
            if (rolPermiso == null)
            {
                return NotFound();
            }
            ViewData["IdPermiso"] = new SelectList(_context.Permiso, "IdPermiso", "CodigoPermiso", rolPermiso.IdPermiso);
            ViewData["IdRol"] = new SelectList(_context.Rol, "IdRol", "NombreRol", rolPermiso.IdRol);
            return View(rolPermiso);
        }

        // POST: RolPermiso/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdRolPermiso,IdRol,IdPermiso,Descripcion")] RolPermiso rolPermiso)
        {
            if (id != rolPermiso.IdRolPermiso)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(rolPermiso);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RolPermisoExists(rolPermiso.IdRolPermiso))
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
            ViewData["IdPermiso"] = new SelectList(_context.Permiso, "IdPermiso", "CodigoPermiso", rolPermiso.IdPermiso);
            ViewData["IdRol"] = new SelectList(_context.Rol, "IdRol", "NombreRol", rolPermiso.IdRol);
            return View(rolPermiso);
        }

        // GET: RolPermiso/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var rolPermiso = await _context.RolPermiso
                .Include(r => r.IdPermisoNavigation)
                .Include(r => r.IdRolNavigation)
                .FirstOrDefaultAsync(m => m.IdRolPermiso == id);
            if (rolPermiso == null)
            {
                return NotFound();
            }

            return View(rolPermiso);
        }

        // POST: RolPermiso/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var rolPermiso = await _context.RolPermiso.FindAsync(id);
            if (rolPermiso != null)
            {
                _context.RolPermiso.Remove(rolPermiso);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool RolPermisoExists(long id)
        {
            return _context.RolPermiso.Any(e => e.IdRolPermiso == id);
        }
    }
}
