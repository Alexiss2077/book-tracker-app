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
    [Authorize(Policy = "Permiso:CLU_MODERAR_FORO")]
    public class MensajeClubController : Controller
    {
        private readonly BookTrackerContext _context;

        public MensajeClubController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: MensajeClub
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.MensajeClub.Include(m => m.IdClubLecturaNavigation).Include(m => m.IdUsuarioNavigation).AsNoTracking();
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdMensajeClub)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            SensitiveFieldProtector.MaskIfNotOwner(User, items);
            return View(items);
        }

        // GET: MensajeClub/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var mensajeClub = await _context.MensajeClub
                .Include(m => m.IdClubLecturaNavigation)
                .Include(m => m.IdUsuarioNavigation)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.IdMensajeClub == id);
            if (mensajeClub == null)
            {
                return NotFound();
            }

            SensitiveFieldProtector.MaskIfNotOwner(User, mensajeClub);
            return View(mensajeClub);
        }

        // GET: MensajeClub/Create
        public IActionResult Create()
        {
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: MensajeClub/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdMensajeClub,IdClubLectura,IdUsuario,ContenidoMensaje,FechaPublicacion,Descripcion")] MensajeClub mensajeClub)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(mensajeClub);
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
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub", mensajeClub.IdClubLectura);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", mensajeClub.IdUsuario);
            return View(mensajeClub);
        }

        // GET: MensajeClub/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var mensajeClub = await _context.MensajeClub.AsNoTracking().FirstOrDefaultAsync(x => x.IdMensajeClub == id);
            if (mensajeClub == null)
            {
                return NotFound();
            }
            if (!SensitiveFieldProtector.IsOwner(User, mensajeClub)) return Forbid();
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub", mensajeClub.IdClubLectura);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", mensajeClub.IdUsuario);
            return View(mensajeClub);
        }

        // POST: MensajeClub/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdMensajeClub,IdClubLectura,IdUsuario,ContenidoMensaje,FechaPublicacion,Descripcion")] MensajeClub mensajeClub)
        {
            if (id != mensajeClub.IdMensajeClub)
            {
                return NotFound();
            }
            var existingRow = await _context.MensajeClub.AsNoTracking().FirstOrDefaultAsync(x => x.IdMensajeClub == id);
            if (existingRow == null) return NotFound();
            if (!SensitiveFieldProtector.IsOwner(User, existingRow)) return Forbid();
            mensajeClub.CreadoPor = existingRow.CreadoPor;
            mensajeClub.FechaCreacion = existingRow.FechaCreacion;
            mensajeClub.Estatus = existingRow.Estatus;

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(mensajeClub);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MensajeClubExists(mensajeClub.IdMensajeClub))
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
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub", mensajeClub.IdClubLectura);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", mensajeClub.IdUsuario);
            return View(mensajeClub);
        }

        // GET: MensajeClub/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var mensajeClub = await _context.MensajeClub
                .Include(m => m.IdClubLecturaNavigation)
                .Include(m => m.IdUsuarioNavigation)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.IdMensajeClub == id);
            if (mensajeClub == null)
            {
                return NotFound();
            }
            if (!SensitiveFieldProtector.IsOwner(User, mensajeClub)) return Forbid();

            return View(mensajeClub);
        }

        // POST: MensajeClub/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var mensajeClub = await _context.MensajeClub.FirstOrDefaultAsync(x => x.IdMensajeClub == id);
            if (mensajeClub != null)
            {
                if (!SensitiveFieldProtector.IsOwner(User, mensajeClub)) return Forbid();
                _context.MensajeClub.Remove(mensajeClub);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MensajeClubExists(long id)
        {
            return _context.MensajeClub.Any(e => e.IdMensajeClub == id);
        }
    }
}
