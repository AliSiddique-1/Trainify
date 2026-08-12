using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RailwaysProject.Data;
using RailwaysProject.Models;

namespace RailwaysProject.Controllers
{
    [Authorize(Roles = "Clerk")]
    public class ClerkController : Controller
    {
        private readonly AppDbContext _context;

        public ClerkController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard(DateTime? date)
        {
            var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

            var clerk = await _context.Users.FindAsync(userId);

            if (clerk == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            if (!clerk.IsActive)
            {
                await HttpContext.SignOutAsync();
                TempData["Error"] = "Your account has been deactivated by Admin.";
                return RedirectToAction("Login", "Auth");
            }

            DateTime selectedDate = date ?? DateTime.Today;

            var reservations = await _context.Reservations
                .Include(r => r.Train)
                .Include(r => r.Passengers)
                .Where(r => r.JourneyDate.Date == selectedDate.Date)
                .ToListAsync();

            var viewModel = new DashboardViewModel
            {
                SelectedDate = selectedDate,
                RecentReservations = reservations,

                TotalRevenue = reservations
                    .Where(r => r.Status == "Confirmed")
                    .Sum(r => r.TotalFare),

                TotalBookings = reservations
                    .Count(r => r.Status != "Cancelled"),

                CancelledTickets = reservations
                    .Count(r => r.Status == "Cancelled"),

                WaitingListCount = reservations
                    .Count(r => r.Status == "Waiting")
            };

            return View(viewModel);
        }
    }
}
