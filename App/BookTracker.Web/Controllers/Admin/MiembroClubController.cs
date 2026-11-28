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
    [Authorize(Policy = "Permiso:CLU_MODERAR_FORO")]
    public class MiembroClubController : Controller
    {
        private readonly BookTrackerContext _context;

        public MiembroClubController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: MiembroClub
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.MiembroClub.Include(m => m.IdClubLecturaNavigation).Include(m => m.IdRolClubNavigation).Include(m => m.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdMiembroClub)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: MiembroClub/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var miembroClub = await _context.MiembroClub
                .Include(m => m.IdClubLecturaNavigation)
                .Include(m => m.IdRolClubNavigation)
                .Include(m => m.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdMiembroClub == id);
            if (miembroClub == null)
            {
                return NotFound();
            }

            return View(miembroClub);
        }

        // GET: MiembroClub/Create
        public IActionResult Create()
        {
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub");
            ViewData["IdRolClub"] = new SelectList(_context.RolClub, "IdRolClub", "NombreRolClub");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: MiembroClub/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdMiembroClub,IdClubLectura,IdUsuario,IdRolClub,FechaIngreso,Descripcion")] MiembroClub miembroClub)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(miembroClub);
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
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub", miembroClub.IdClubLectura);
            ViewData["IdRolClub"] = new SelectList(_context.RolClub, "IdRolClub", "NombreRolClub", miembroClub.IdRolClub);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", miembroClub.IdUsuario);
            return View(miembroClub);
        }

        // GET: MiembroClub/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var miembroClub = await _context.MiembroClub.FindAsync(id);
            if (miembroClub == null)
            {
                return NotFound();
            }
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub", miembroClub.IdClubLectura);
            ViewData["IdRolClub"] = new SelectList(_context.RolClub, "IdRolClub", "NombreRolClub", miembroClub.IdRolClub);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", miembroClub.IdUsuario);
            return View(miembroClub);
        }

        // POST: MiembroClub/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdMiembroClub,IdClubLectura,IdUsuario,IdRolClub,FechaIngreso,Descripcion")] MiembroClub miembroClub)
        {
            if (id != miembroClub.IdMiembroClub)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(miembroClub);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MiembroClubExists(miembroClub.IdMiembroClub))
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
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub", miembroClub.IdClubLectura);
            ViewData["IdRolClub"] = new SelectList(_context.RolClub, "IdRolClub", "NombreRolClub", miembroClub.IdRolClub);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", miembroClub.IdUsuario);
            return View(miembroClub);
        }

        // GET: MiembroClub/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var miembroClub = await _context.MiembroClub
                .Include(m => m.IdClubLecturaNavigation)
                .Include(m => m.IdRolClubNavigation)
                .Include(m => m.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdMiembroClub == id);
            if (miembroClub == null)
            {
                return NotFound();
            }

            return View(miembroClub);
        }

        // POST: MiembroClub/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var miembroClub = await _context.MiembroClub.FindAsync(id);
            if (miembroClub != null)
            {
                _context.MiembroClub.Remove(miembroClub);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MiembroClubExists(long id)
        {
            return _context.MiembroClub.Any(e => e.IdMiembroClub == id);
        }
    }
}
