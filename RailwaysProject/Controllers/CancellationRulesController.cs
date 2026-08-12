using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RailwaysProject.Data;
using RailwaysProject.Models;

namespace RailwaysProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CancellationRulesController : Controller
    {
        private readonly AppDbContext _context;

        public CancellationRulesController(AppDbContext context) 
        {
        _context = context;
        }
        public IActionResult Index()
        {
            var rules = _context.CancellationRules.Include(r => r.Fare).ToList();
            return View(rules);
        }

        [HttpGet]
        public IActionResult Create() 
        {
            ViewBag.Fares = _context.Fares.ToList();
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Create(CancellationRule model)
        {
            ModelState.Remove("Fare");

            if (ModelState.IsValid)
            {
                _context.CancellationRules.Add(model);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index");
            }

            ViewBag.Fares = _context.Fares.ToList();
            return View(model);
        }



        [HttpGet]
        public IActionResult Edit(int id)
        {
            var rule = _context.CancellationRules.Find(id);
            if (rule == null) return NotFound();

            ViewBag.Fares = _context.Fares.ToList();
            return View(rule);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(CancellationRule model)
        {
            ModelState.Remove("Fare");

            if (ModelState.IsValid)
            {
                _context.CancellationRules.Update(model);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index");
            }

            ViewBag.Fares = _context.Fares.ToList();
            return View(model);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var rule = _context.CancellationRules.Find(id);
            if (rule == null) return NotFound();
            
                _context.CancellationRules.Remove(rule);
               await _context.SaveChangesAsync();
            
            return RedirectToAction("Index");
        }
    }
}
