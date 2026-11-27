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

namespace BookTracker.Web.Controllers_Admin
{
    [Authorize(Policy = "Permiso:SEC_GESTION_SESIONES")]
    public class TokenRecuperacionController : Controller
    {
        private readonly BookTrackerContext _context;

        public TokenRecuperacionController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: TokenRecuperacion
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.TokenRecuperacion.Include(t => t.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdTokenRecuperacion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: TokenRecuperacion/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tokenRecuperacion = await _context.TokenRecuperacion
                .Include(t => t.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdTokenRecuperacion == id);
            if (tokenRecuperacion == null)
            {
                return NotFound();
            }

            return View(tokenRecuperacion);
        }

    }
}
