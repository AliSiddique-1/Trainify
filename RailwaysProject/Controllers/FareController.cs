using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RailwaysProject.Data;
using RailwaysProject.Models;
using System.Threading.Tasks;

namespace RailwaysProject.Controllers
{

    [Authorize(Roles="Admin")]
    public class FareController : Controller
    {
        private readonly AppDbContext _context;

        public FareController(AppDbContext context) 
        {
            _context = context;
        }


        public IActionResult Index()
        {
            var data =_context.Fares.ToList();
            return View(data);
        }

        [HttpGet]
        public IActionResult Create() 
        {
            ViewBag.Fares = _context.Fares.ToList();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Fare fare) 
        {
            ViewBag.Fares = _context.Fares.ToList();
            if (!ModelState.IsValid) return View(fare);
            _context.Fares.Add(fare);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult Edit(int id) 
        {
            var data = _context.Fares.Find(id);
            if(data == null) return NotFound();
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Fare fare) 
        {
            if (!ModelState.IsValid) return View(fare);

            _context.Fares.Update(fare);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(int id) 
        {
            var data = _context.Fares.Find(id);
            if (data == null) return NotFound();

            _context.Fares.Remove(data);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        public decimal CalculateFare(int trainId, int fromStopOrder, int toStopOrder, string classType)
        {
            var schedules = _context.TrainSchedules
                .Where(x => x.TrainId == trainId)
                .OrderBy(x => x.StopOrder)
                .ToList();

            int totalDistance = schedules
                .Where(x => x.StopOrder >= fromStopOrder && x.StopOrder < toStopOrder)
                .Sum(x => x.Distance);

            var rule = _context.Fares.FirstOrDefault(x => x.ClasssType == classType);
            if (rule == null)
                return 0;

            decimal fare = (decimal)totalDistance * rule.RatePerKm
                           + rule.ReservationFee
                           + rule.SuperFastCharge;

            return fare;
        }

    }
}
