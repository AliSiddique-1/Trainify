using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RailwaysProject.Data;
using RailwaysProject.Models;
using System.Threading.Tasks;
using static System.Collections.Specialized.BitVector32;

namespace RailwaysProject.Controllers
{

    [Authorize(Roles="Admin")]
    public class TrainController : Controller
    {
        private readonly AppDbContext _context;

        public TrainController(AppDbContext context) 
        {
            _context = context;
        }

        [HttpGet]

        public async Task<IActionResult> Index()
        {
            var trains = await _context.Trains.ToListAsync();
            return View(trains);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Train train) 
        {
            if (!ModelState.IsValid) 
            {
                var trains = await _context.Trains.ToListAsync();
                return View("Index");
            }

            if(await _context.Trains.AnyAsync(x=>x.TrainNo == train.TrainNo))
            {
                TempData["Err"] = "Train No Already Exists";
                return RedirectToAction("Index");
          
            }

            _context.Trains.Add(train);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id) 
        {
            var train = await _context.Trains.FindAsync(id);
            if (train == null) return NotFound();

            return View(train);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Train train) 
        {
            if (!ModelState.IsValid) return View(train);
            _context.Trains.Update(train);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(int id) 
        {
        var train = await _context.Trains.FindAsync(id);
            if (train == null) return NotFound();

            _context.Trains.Remove(train);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }
    }
}
