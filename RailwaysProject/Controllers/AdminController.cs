    using Microsoft.AspNetCore.Authentication;
    using Microsoft.AspNetCore.Authentication.Cookies;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.EntityFrameworkCore;
    using RailwaysProject.Data;
    using RailwaysProject.Migrations;
    using RailwaysProject.Models;

    namespace RailwaysProject.Controllers
    {
        [Authorize(Roles = "Admin")]
        public class AdminController : Controller
        {
            private readonly AppDbContext _context;

            public AdminController(AppDbContext context)
            {
                _context = context;
            }

            public async Task<IActionResult> Dashboard()
            {
                var users = await _context.Users.ToListAsync();
                var reservations = await _context.Reservations.ToListAsync();
                var trains = await _context.Trains.ToListAsync();

                var stats = new DashboardViewModel
                {
                    TotalRevenue = reservations.Where(r => r.Status == "Confirmed").Sum(r => r.TotalFare), 
                    TotalBookings = reservations.Count,
                    TotalTrains = trains.Count,
                    TotalUsers = users.Count,

                    CancelledTickets = reservations.Count(r => r.Status == "Cancelled"),
                    WaitingListCount = reservations.Count(r => r.Status == "Waiting"),

                    UsersList = users
                };

                return View(stats);
            }
            [HttpGet]
            public IActionResult Create() 
            {
                return View();
            }

            [HttpPost]
            public async Task<IActionResult> Create(User user)
            {
                if (_context.Users.Any(x => x.Email == user.Email))
                {
                    TempData["Err"] = "Email already exists!";
                    return RedirectToAction("Dashboard");
                }

                if (!string.IsNullOrEmpty(user.Password))
                {
                    var hasher = new PasswordHasher<User>();
                    user.Password = hasher.HashPassword(user, user.Password);
                }

                _context.Users.Add(user);
                await _context.SaveChangesAsync();
                return RedirectToAction("Dashboard");
            }

            [HttpGet]
            public IActionResult Edit(int id)
            {
                var user = _context.Users.Find(id);
                if (user == null) return NotFound();
                return View(user);
            }

            [HttpPost]
            public async Task<IActionResult> Edit(User user)
            {
                var dbuser = await _context.Users.FindAsync(user.UserId);
                if (dbuser != null)
                {
                    dbuser.Name = user.Name;
                    dbuser.Email = user.Email;
                    dbuser.Role = user.Role;
                    dbuser.IsActive = user.IsActive;

                    await _context.SaveChangesAsync();
                }
                return RedirectToAction("Dashboard");
            }

            public async Task<IActionResult> Delete(int id)
            {
                var user = await _context.Users.FindAsync(id);
                if (user != null)
                {
                    _context.Users.Remove(user);
                    await _context.SaveChangesAsync();
                }
                return RedirectToAction("Dashboard");
            }

            public async Task<IActionResult> Logout()
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return RedirectToAction("Login", "Auth");
            }

            public async Task<IActionResult> Details(int id) 
            {
                var ticket = await _context.Reservations
                        .Include(x => x.Train)
                        .Include(x => x.Passengers)
                        .FirstOrDefaultAsync(x => x.ReservationId == id);
                if (ticket == null) return NotFound();
                return View(ticket);
            }

        [HttpGet]
        public async Task<IActionResult> DailyCash(DateTime? date, int page = 1)
        {
            int pageSize = 10;
            DateTime selectedDate = date ?? DateTime.Today;

            var allReservationsForDate = await _context.Reservations
                .Include(r => r.Train)
                .Where(r => r.JourneyDate.Date == selectedDate.Date)
                .ToListAsync();

            decimal confirmedTotal = allReservationsForDate
                .Where(r => r.Status == "Confirmed")
                .Sum(r => r.TotalFare);

            decimal waitingTotal = allReservationsForDate
                .Where(r => r.Status == "Waiting")
                .Sum(r => r.TotalFare);

            decimal cancelledTotal = allReservationsForDate
                .Where(r => r.Status == "Cancelled")
                .Sum(r => r.TotalFare);

            var pagedData = allReservationsForDate
                .OrderByDescending(r => r.ReservationId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var viewModel = new DashboardViewModel
            {
                Date = selectedDate,
                RecentReservations = pagedData,
                TotalBookings = allReservationsForDate.Count,

                TotalCollection = confirmedTotal, 
                WaitingCollection = waitingTotal,    
                TotalRefunds = cancelledTotal,     

                WaitingListCount = page,
                NetCash = confirmedTotal - cancelledTotal
            };

            return View(viewModel);
        }
    }
}