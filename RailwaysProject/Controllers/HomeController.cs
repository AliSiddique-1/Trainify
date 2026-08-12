using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RailwaysProject.Data;
using RailwaysProject.Models;
using System.Diagnostics;

namespace RailwaysProject.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AppDbContext _context;

        public HomeController(ILogger<HomeController> logger, AppDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index(DateTime? journeyDate)
        {
            journeyDate ??= DateTime.Today;
            string day = journeyDate.Value.DayOfWeek.ToString();

            var trains = await _context.DayMasters
                .Include(d => d.Train)
                .Where(d =>
                    (day == "Monday" && d.Monday) ||
                    (day == "Tuesday" && d.Tuesday) ||
                    (day == "Wednesday" && d.Wednesday) ||
                    (day == "Thursday" && d.Thursday) ||
                    (day == "Friday" && d.Friday) ||
                    (day == "Saturday" && d.Saturday) ||
                    (day == "Sunday" && d.Sunday))
                .Select(d => d.Train)
                .Distinct()
                .ToListAsync();

            ViewBag.Date = journeyDate;
            ViewBag.Trains = trains;
            return View(trains);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
