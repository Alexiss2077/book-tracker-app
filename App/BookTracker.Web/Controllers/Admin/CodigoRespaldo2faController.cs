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
    public class CodigoRespaldo2faController : Controller
    {
        private readonly BookTrackerContext _context;

        public CodigoRespaldo2faController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: CodigoRespaldo2fa
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.CodigoRespaldo2fa.Include(c => c.IdMetodo2faNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdCodigoRespaldo2fa)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: CodigoRespaldo2fa/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var codigoRespaldo2fa = await _context.CodigoRespaldo2fa
                .Include(c => c.IdMetodo2faNavigation)
                .FirstOrDefaultAsync(m => m.IdCodigoRespaldo2fa == id);
            if (codigoRespaldo2fa == null)
            {
                return NotFound();
            }

            return View(codigoRespaldo2fa);
        }

    }
}
