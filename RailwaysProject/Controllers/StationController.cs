using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RailwaysProject.Data;
using RailwaysProject.Models;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace RailwaysProject.Controllers
{
    [Authorize(Roles="Admin")]
    public class StationController : Controller
    {
        private readonly AppDbContext _context;

        public StationController(AppDbContext context) 
        {
        _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var stations = await _context.Stations.ToListAsync();
            return View(stations);
        }


        //[HttpGet]
        //public IActionResult Create() 
        //{
        //    return RedirectToAction("Index");
        //}

        [HttpPost]
        public async Task<IActionResult> Create(Station station) 
        {
            if (!ModelState.IsValid) 
            return View("Index",station);

            if (await _context.Stations.AnyAsync(x => x.StationCode == station.StationCode))
            {
                TempData["Err"] = "Station Code Already Exists";
                var stations = await _context.Stations.ToListAsync();
                return View("Index",station);
            }

            _context.Stations.Add(station);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id) 
        {
            var station = await _context.Stations.FindAsync(id);
            if (station == null) return NotFound();
            return View(station);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Station station)
        {
            if (!ModelState.IsValid) return View(station);
            _context.Stations.Update(station);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }


        public async Task<IActionResult> Delete(int id) 
        {
            var station = await _context.Stations.FindAsync(id);
            if (station == null) return NotFound();

            _context.Stations.Remove(station);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }
    }
}
