using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RailwaysProject.Data; 
using RailwaysProject.Models;
using System.Linq;
using System.Threading.Tasks;

namespace RailwaysProject.Controllers
{
    public class DayMasterController : Controller
    {
        private readonly AppDbContext _context;

        public DayMasterController(AppDbContext context)
        {
            _context = context;
        }
        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.DayMasters.Include(d => d.Train);
            ViewBag.Trains = await _context.Trains
                                           .OrderBy(t => t.TrainName)
                                           .ToListAsync();

            return View(await appDbContext.ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,TrainId,Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday")] DayMaster dayMaster)
        {
            _context.Add(dayMaster);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
            ViewData["TrainId"] = new SelectList(_context.Trains, "TrainId", "TrainId", dayMaster.TrainId);
            return View(dayMaster);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var dayMaster = await _context.DayMasters.FindAsync(id);

            if (dayMaster == null)
            {
                return NotFound();
            }

            _context.DayMasters.Remove(dayMaster);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}