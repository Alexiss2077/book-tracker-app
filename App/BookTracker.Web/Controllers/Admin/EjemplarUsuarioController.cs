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
    [Authorize(Policy = "Permiso:BIB_GESTION_PROPIA")]
    public class EjemplarUsuarioController : Controller
    {
        private readonly BookTrackerContext _context;

        public EjemplarUsuarioController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: EjemplarUsuario
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.EjemplarUsuario.Include(e => e.IdEdicionNavigation).Include(e => e.IdEstadoLecturaNavigation).Include(e => e.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdEjemplarUsuario)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: EjemplarUsuario/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ejemplarUsuario = await _context.EjemplarUsuario
                .Include(e => e.IdEdicionNavigation)
                .Include(e => e.IdEstadoLecturaNavigation)
                .Include(e => e.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdEjemplarUsuario == id);
            if (ejemplarUsuario == null)
            {
                return NotFound();
            }

            return View(ejemplarUsuario);
        }

        // GET: EjemplarUsuario/Create
        public IActionResult Create()
        {
            ViewData["IdEdicion"] = new SelectList(_context.Edicion, "IdEdicion", "Isbn13");
            ViewData["IdEstadoLectura"] = new SelectList(_context.EstadoLectura, "IdEstadoLectura", "NombreEstado");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: EjemplarUsuario/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdEjemplarUsuario,IdUsuario,IdEdicion,IdEstadoLectura,EsFavorito,FechaAltaBiblioteca,Descripcion")] EjemplarUsuario ejemplarUsuario)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(ejemplarUsuario);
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
            ViewData["IdEdicion"] = new SelectList(_context.Edicion, "IdEdicion", "Isbn13", ejemplarUsuario.IdEdicion);
            ViewData["IdEstadoLectura"] = new SelectList(_context.EstadoLectura, "IdEstadoLectura", "NombreEstado", ejemplarUsuario.IdEstadoLectura);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", ejemplarUsuario.IdUsuario);
            return View(ejemplarUsuario);
        }

        // GET: EjemplarUsuario/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ejemplarUsuario = await _context.EjemplarUsuario.FindAsync(id);
            if (ejemplarUsuario == null)
            {
                return NotFound();
            }
            ViewData["IdEdicion"] = new SelectList(_context.Edicion, "IdEdicion", "Isbn13", ejemplarUsuario.IdEdicion);
            ViewData["IdEstadoLectura"] = new SelectList(_context.EstadoLectura, "IdEstadoLectura", "NombreEstado", ejemplarUsuario.IdEstadoLectura);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", ejemplarUsuario.IdUsuario);
            return View(ejemplarUsuario);
        }

        // POST: EjemplarUsuario/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdEjemplarUsuario,IdUsuario,IdEdicion,IdEstadoLectura,EsFavorito,FechaAltaBiblioteca,Descripcion")] EjemplarUsuario ejemplarUsuario)
        {
            if (id != ejemplarUsuario.IdEjemplarUsuario)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(ejemplarUsuario);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EjemplarUsuarioExists(ejemplarUsuario.IdEjemplarUsuario))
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
            ViewData["IdEdicion"] = new SelectList(_context.Edicion, "IdEdicion", "Isbn13", ejemplarUsuario.IdEdicion);
            ViewData["IdEstadoLectura"] = new SelectList(_context.EstadoLectura, "IdEstadoLectura", "NombreEstado", ejemplarUsuario.IdEstadoLectura);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", ejemplarUsuario.IdUsuario);
            return View(ejemplarUsuario);
        }

        // GET: EjemplarUsuario/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ejemplarUsuario = await _context.EjemplarUsuario
                .Include(e => e.IdEdicionNavigation)
                .Include(e => e.IdEstadoLecturaNavigation)
                .Include(e => e.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdEjemplarUsuario == id);
            if (ejemplarUsuario == null)
            {
                return NotFound();
            }

            return View(ejemplarUsuario);
        }

        // POST: EjemplarUsuario/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var ejemplarUsuario = await _context.EjemplarUsuario.FindAsync(id);
            if (ejemplarUsuario != null)
            {
                _context.EjemplarUsuario.Remove(ejemplarUsuario);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool EjemplarUsuarioExists(long id)
        {
            return _context.EjemplarUsuario.Any(e => e.IdEjemplarUsuario == id);
        }
    }
}
