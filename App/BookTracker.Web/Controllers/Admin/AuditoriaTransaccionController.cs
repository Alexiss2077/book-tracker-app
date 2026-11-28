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
    // Bitácora de auditoría: solo lectura (no se crea, edita ni da de baja desde el panel; OWASP ASVS V7.3)
    [Authorize(Policy = "Permiso:AUD_CONSULTAR_BITACORA")]
    public class AuditoriaTransaccionController : Controller
    {
        private readonly BookTrackerContext _context;

        public AuditoriaTransaccionController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: AuditoriaTransaccion
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.AuditoriaTransaccion.Include(a => a.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdAuditoriaTransaccion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: AuditoriaTransaccion/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var auditoriaTransaccion = await _context.AuditoriaTransaccion
                .Include(a => a.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdAuditoriaTransaccion == id);
            if (auditoriaTransaccion == null)
            {
                return NotFound();
            }

            return View(auditoriaTransaccion);
        }
    }
}
