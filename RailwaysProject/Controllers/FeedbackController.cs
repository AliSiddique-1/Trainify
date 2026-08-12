using Microsoft.AspNetCore.Mvc;
using RailwaysProject.Data;
using RailwaysProject.Models;


namespace Trainify.Controllers
{
    public class FeedbackController : Controller
    {
        private readonly AppDbContext _context;

        public FeedbackController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Feedback feedback)
        {
            if (ModelState.IsValid)
            {
                feedback.CreatedAt = DateTime.Now;
                feedback.IsApproved = false;

                _context.Feedbacks.Add(feedback);
                _context.SaveChanges();

                TempData["Success"] = "Thank you! Your feedback has been submitted successfully.";
            }

            return RedirectToAction("Index", "Home");
        }
    }
}