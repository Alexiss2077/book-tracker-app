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
    [Authorize(Policy = "Permiso:COM_PUBLICAR_RESENA")]
    public class ResenaComentarioController : Controller
    {
        private readonly BookTrackerContext _context;

        public ResenaComentarioController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: ResenaComentario
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.ResenaComentario.Include(r => r.IdResenaNavigation).Include(r => r.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdResenaComentario)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: ResenaComentario/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var resenaComentario = await _context.ResenaComentario
                .Include(r => r.IdResenaNavigation)
                .Include(r => r.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdResenaComentario == id);
            if (resenaComentario == null)
            {
                return NotFound();
            }

            return View(resenaComentario);
        }

        // GET: ResenaComentario/Create
        public IActionResult Create()
        {
            ViewData["IdResena"] = new SelectList(_context.Resena, "IdResena", "TituloResena");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: ResenaComentario/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdResenaComentario,IdResena,IdUsuario,ContenidoComentario,FechaComentario,Descripcion")] ResenaComentario resenaComentario)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(resenaComentario);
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
            ViewData["IdResena"] = new SelectList(_context.Resena, "IdResena", "TituloResena", resenaComentario.IdResena);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", resenaComentario.IdUsuario);
            return View(resenaComentario);
        }

        // GET: ResenaComentario/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var resenaComentario = await _context.ResenaComentario.FindAsync(id);
            if (resenaComentario == null)
            {
                return NotFound();
            }
            ViewData["IdResena"] = new SelectList(_context.Resena, "IdResena", "TituloResena", resenaComentario.IdResena);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", resenaComentario.IdUsuario);
            return View(resenaComentario);
        }

        // POST: ResenaComentario/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdResenaComentario,IdResena,IdUsuario,ContenidoComentario,FechaComentario,Descripcion")] ResenaComentario resenaComentario)
        {
            if (id != resenaComentario.IdResenaComentario)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(resenaComentario);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ResenaComentarioExists(resenaComentario.IdResenaComentario))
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
            ViewData["IdResena"] = new SelectList(_context.Resena, "IdResena", "TituloResena", resenaComentario.IdResena);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", resenaComentario.IdUsuario);
            return View(resenaComentario);
        }

        // GET: ResenaComentario/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var resenaComentario = await _context.ResenaComentario
                .Include(r => r.IdResenaNavigation)
                .Include(r => r.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdResenaComentario == id);
            if (resenaComentario == null)
            {
                return NotFound();
            }

            return View(resenaComentario);
        }

        // POST: ResenaComentario/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var resenaComentario = await _context.ResenaComentario.FindAsync(id);
            if (resenaComentario != null)
            {
                _context.ResenaComentario.Remove(resenaComentario);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ResenaComentarioExists(long id)
        {
            return _context.ResenaComentario.Any(e => e.IdResenaComentario == id);
        }
    }
}
