using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RailwaysProject.Data;
using RailwaysProject.Models;
using System.Threading.Tasks;

namespace RailwaysProject.Controllers
{

    [Authorize(Roles="Admin")]
    public class TrainScheduleController : Controller
    {
        private readonly AppDbContext _context;

        public TrainScheduleController(AppDbContext context) 
        {
            _context = context;
        }
        public IActionResult Index()
        {
            ViewBag.Trains = _context.Trains.ToList();
            ViewBag.Stations = _context.Stations.ToList();
            var data = _context.TrainSchedules
                .Include(x=>x.Train)
                .ToList();
            return View(data);
        }

        [HttpGet]
        public IActionResult Create(int ? trainId) 
        {
            ViewBag.Trains = _context.Trains.ToList();
            ViewBag.Stations = _context.Stations.ToList();
            TrainSchedule selectedTrain = new TrainSchedule();
            if (trainId.HasValue) 
            {
                var existing = _context.TrainSchedules
                        .Include(x => x.Train)
                        .Include(x=>x.Station)
                        .FirstOrDefault(x => x.TrainId == trainId.Value);
            }
            return View(selectedTrain);
        }

        [HttpPost]
        public async Task<IActionResult> Create(TrainSchedule trainSchedule)
        {
            ViewBag.Trains = _context.Trains.ToList();

            if (!_context.Trains.Any(c => c.TrainId == trainSchedule.TrainId))
            {
                ViewBag.Err = "Selected train does not exist in database!";
                return View(trainSchedule);
            }

            await _context.TrainSchedules.AddAsync(trainSchedule);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult Edit(int id) 
        {
            var data = _context.TrainSchedules.Find(id);
            if (data == null) return NotFound();
            ViewBag.Trains = _context.Trains.ToList();
            ViewBag.Stations = _context.Stations.ToList();
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(TrainSchedule trainSchedule) 
        {
            ViewBag.Trains = _context.Trains.ToList();
            ViewBag.Stations = _context.Stations.ToList();
            if(!_context.Trains.Any(c=>c.TrainId == trainSchedule.TrainId)) 
            {
                ViewBag.Err = "Selected Train doe't exist";
                return View(trainSchedule);
            }
         
            var existing = await _context.TrainSchedules.FindAsync(trainSchedule.Id);
            if (existing == null) NotFound();

            existing.TrainId=trainSchedule.TrainId;
            existing.Station.StationName = trainSchedule.Station.StationName;
            existing.Distance= trainSchedule.Distance;
            existing.ArrivalTime = trainSchedule.ArrivalTime;
            existing.DepartureTime= trainSchedule.DepartureTime;
            existing.StopOrder = trainSchedule.StopOrder;

            _context.TrainSchedules.Update(existing);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(int id) 
        {
            var data = _context.TrainSchedules.Find(id);
            if (data != null)
            {
                _context.TrainSchedules.Remove(data);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }
    }
}
