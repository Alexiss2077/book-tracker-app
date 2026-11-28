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
    public class ReunionClubController : Controller
    {
        private readonly BookTrackerContext _context;

        public ReunionClubController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: ReunionClub
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.ReunionClub.Include(r => r.IdClubLecturaNavigation).Include(r => r.IdLibroClubNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdReunionClub)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: ReunionClub/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var reunionClub = await _context.ReunionClub
                .Include(r => r.IdClubLecturaNavigation)
                .Include(r => r.IdLibroClubNavigation)
                .FirstOrDefaultAsync(m => m.IdReunionClub == id);
            if (reunionClub == null)
            {
                return NotFound();
            }

            return View(reunionClub);
        }

        // GET: ReunionClub/Create
        public IActionResult Create()
        {
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub");
            ViewData["IdLibroClub"] = new SelectList(_context.LibroClub, "IdLibroClub", "EstadoLecturaClub");
            return View();
        }

        // POST: ReunionClub/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdReunionClub,IdClubLectura,IdLibroClub,TituloReunion,FechaReunion,Modalidad,EnlaceOLugar,Descripcion")] ReunionClub reunionClub)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(reunionClub);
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
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub", reunionClub.IdClubLectura);
            ViewData["IdLibroClub"] = new SelectList(_context.LibroClub, "IdLibroClub", "EstadoLecturaClub", reunionClub.IdLibroClub);
            return View(reunionClub);
        }

        // GET: ReunionClub/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var reunionClub = await _context.ReunionClub.FindAsync(id);
            if (reunionClub == null)
            {
                return NotFound();
            }
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub", reunionClub.IdClubLectura);
            ViewData["IdLibroClub"] = new SelectList(_context.LibroClub, "IdLibroClub", "EstadoLecturaClub", reunionClub.IdLibroClub);
            return View(reunionClub);
        }

        // POST: ReunionClub/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdReunionClub,IdClubLectura,IdLibroClub,TituloReunion,FechaReunion,Modalidad,EnlaceOLugar,Descripcion")] ReunionClub reunionClub)
        {
            if (id != reunionClub.IdReunionClub)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(reunionClub);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ReunionClubExists(reunionClub.IdReunionClub))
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
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub", reunionClub.IdClubLectura);
            ViewData["IdLibroClub"] = new SelectList(_context.LibroClub, "IdLibroClub", "EstadoLecturaClub", reunionClub.IdLibroClub);
            return View(reunionClub);
        }

        // GET: ReunionClub/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var reunionClub = await _context.ReunionClub
                .Include(r => r.IdClubLecturaNavigation)
                .Include(r => r.IdLibroClubNavigation)
                .FirstOrDefaultAsync(m => m.IdReunionClub == id);
            if (reunionClub == null)
            {
                return NotFound();
            }

            return View(reunionClub);
        }

        // POST: ReunionClub/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var reunionClub = await _context.ReunionClub.FindAsync(id);
            if (reunionClub != null)
            {
                _context.ReunionClub.Remove(reunionClub);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ReunionClubExists(long id)
        {
            return _context.ReunionClub.Any(e => e.IdReunionClub == id);
        }
    }
}
