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
    [Authorize(Policy = "Permiso:BIB_GESTION_COPIAS")]
    public class WishlistItemController : Controller
    {
        private readonly BookTrackerContext _context;

        public WishlistItemController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: WishlistItem
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.WishlistItem.Include(w => w.IdLibroNavigation).Include(w => w.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdWishlistItem)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: WishlistItem/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var wishlistItem = await _context.WishlistItem
                .Include(w => w.IdLibroNavigation)
                .Include(w => w.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdWishlistItem == id);
            if (wishlistItem == null)
            {
                return NotFound();
            }

            return View(wishlistItem);
        }

        // GET: WishlistItem/Create
        public IActionResult Create()
        {
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: WishlistItem/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdWishlistItem,IdUsuario,IdLibro,Prioridad,NotaDeseo,FechaAgregado,Descripcion")] WishlistItem wishlistItem)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(wishlistItem);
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
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", wishlistItem.IdLibro);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", wishlistItem.IdUsuario);
            return View(wishlistItem);
        }

        // GET: WishlistItem/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var wishlistItem = await _context.WishlistItem.FindAsync(id);
            if (wishlistItem == null)
            {
                return NotFound();
            }
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", wishlistItem.IdLibro);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", wishlistItem.IdUsuario);
            return View(wishlistItem);
        }

        // POST: WishlistItem/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdWishlistItem,IdUsuario,IdLibro,Prioridad,NotaDeseo,FechaAgregado,Descripcion")] WishlistItem wishlistItem)
        {
            if (id != wishlistItem.IdWishlistItem)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(wishlistItem);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!WishlistItemExists(wishlistItem.IdWishlistItem))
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
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", wishlistItem.IdLibro);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", wishlistItem.IdUsuario);
            return View(wishlistItem);
        }

        // GET: WishlistItem/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var wishlistItem = await _context.WishlistItem
                .Include(w => w.IdLibroNavigation)
                .Include(w => w.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdWishlistItem == id);
            if (wishlistItem == null)
            {
                return NotFound();
            }

            return View(wishlistItem);
        }

        // POST: WishlistItem/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var wishlistItem = await _context.WishlistItem.FindAsync(id);
            if (wishlistItem != null)
            {
                _context.WishlistItem.Remove(wishlistItem);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool WishlistItemExists(long id)
        {
            return _context.WishlistItem.Any(e => e.IdWishlistItem == id);
        }
    }
}
