    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.Mvc.Rendering;
    using Microsoft.EntityFrameworkCore;
    using RailwaysProject.Data;
    using RailwaysProject.Models;
using System.Security.Claims;

    namespace RailwaysProject.Controllers
    {
        [Authorize(Roles = "Clerk")]
        public class ReservationsController : Controller
        {
            private readonly AppDbContext _context;

            public ReservationsController(AppDbContext context)
            {
                _context = context;
            }

            public async Task<IActionResult> Dashboard(DateTime? date)
            {
                DateTime selectedDate = date ?? DateTime.Today;

                var reservations = await _context.Reservations
                    .Include(r => r.Train)
                    .Include(r => r.Passengers)
                    .Where(r => r.JourneyDate.Date == selectedDate.Date)
                    .OrderByDescending(r => r.ReservationId)
                    .ToListAsync();

                var viewModel = new DashboardViewModel
                {
                    SelectedDate = selectedDate,
                    RecentReservations = reservations,

                    TotalRevenue = reservations
                        .Where(r => r.Status != "Cancelled")
                        .Sum(r => r.TotalFare),

                    TotalBookings = reservations
                        .Count(r => r.Status != "Cancelled"),

                    CancelledTickets = reservations
                        .SelectMany(r => r.Passengers)
                        .Count(p => p.Status == "Cancelled"),

                    WaitingListCount = reservations
                        .Count(r => r.Status == "Waiting")
                };

                return View(viewModel);
            }

        [HttpGet]
        public IActionResult Create(DateTime? journeyDate)
        {
            var model = new Reservation
            {
                JourneyDate = journeyDate ?? DateTime.Today,
                TotalPassengers = 1,
                Passengers = new List<Passenger> { new Passenger() }
            };

            ViewBag.SelectedDate = journeyDate?.ToString("yyyy-MM-dd");
            ViewBag.FareId = new SelectList(_context.Fares, "FareId", "ClasssType");

            if (journeyDate.HasValue)
            {
                var day = journeyDate.Value.DayOfWeek.ToString();
                ViewBag.TrainId = _context.DayMasters
                    .Include(d => d.Train)
                    .Where(d => (day == "Monday" && d.Monday) || (day == "Tuesday" && d.Tuesday) ||
                                (day == "Wednesday" && d.Wednesday) || (day == "Thursday" && d.Thursday) ||
                                (day == "Friday" && d.Friday) || (day == "Saturday" && d.Saturday) ||
                                (day == "Sunday" && d.Sunday))
                    .Select(d => new SelectListItem
                    {
                        Value = d.Train.TrainId.ToString(),
                        Text = d.Train.TrainName
                    }).ToList();
            }
            else
            {
                ViewBag.TrainId = new List<SelectListItem>();
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Reservation reservation)
        {
            reservation.Passengers = reservation.Passengers
                .Where(p => !string.IsNullOrWhiteSpace(p.Name))
                .ToList();

            if (reservation.Passengers.Count == 0)
                ModelState.AddModelError("", "At least one passenger required.");

            if (reservation.JourneyDate < DateTime.Today)
                ModelState.AddModelError("JourneyDate", "Journey date cannot be past.");

            var train = await _context.Trains.FindAsync(reservation.TrainId);
            var fare = await _context.Fares.FindAsync(reservation.FareId);

            if (train == null || fare == null)
            {
                reservation.TotalPassengers = reservation.Passengers.Count;
                PrepareViewBags(reservation);
                return View(reservation);
            }

            int distance = await _context.TrainSchedules
                .Where(s => s.TrainId == reservation.TrainId)
                .MaxAsync(s => (int?)s.Distance) ?? 0;

            decimal baseFare = distance * fare.RatePerKm;
            reservation.TotalPassengers = reservation.Passengers.Count;
            reservation.BaseFare = baseFare;
            reservation.ReservationFee = fare.ReservationFee;
            reservation.SuperFastCharge = fare.SuperFastCharge;
            reservation.TotalFare = (baseFare + fare.ReservationFee + fare.SuperFastCharge) * reservation.TotalPassengers;

            reservation.PNR = Guid.NewGuid().ToString("N")[..10].ToUpper();
            reservation.ClasssType = fare.ClasssType;
            reservation.FromStationId = train.RouteFrom;
            reservation.ToStationId = train.RouteTo;
            reservation.Status = "Pending";
            reservation.CreatedAt = DateTime.Now;

            // Only count seats already booked for this train/date/class
            var bookedSeats = await _context.Passengers
                .Where(p => p.Reservation.TrainId == reservation.TrainId &&
                            p.Reservation.JourneyDate == reservation.JourneyDate &&
                            p.Reservation.ClasssType == reservation.ClasssType &&
                            p.Status != "Cancelled")
                .Select(p => p.SeatNo)
                .ToListAsync();

            // class capacity
            int classSeats = reservation.ClasssType switch
            {
                "AC1" => train.AC1,
                "AC2" => train.AC2,
                "AC3" => train.AC3,
                "Sleeper" => train.Sleeper,
                "General" => train.General,
                _ => 0
            };

            int availableSeats = Math.Max(0, classSeats - bookedSeats.Count);
            // Check if requested passengers exceed available seats
            if (availableSeats > 0 &&
     reservation.Passengers.Count > availableSeats &&
     !reservation.AcceptWaitingList)
            {
                TempData["Warning"] =
                    $"Only {availableSeats} seat(s) are available in {reservation.ClasssType}. " +
                    $"Tick the checkbox below if you want the remaining passengers to be placed on the waiting list.";
                ModelState.Clear();
                PrepareViewBags(reservation);
                return View(reservation);
            }

            int seatNo = 1;
            string[] berths = { "Lower", "Middle", "Upper", "Side Lower", "Side Upper" };
            int berthIndex = 0;
            bool anyAllocated = false;

            foreach (var p in reservation.Passengers)
            {
                if (availableSeats > 0)
                {
                    while (bookedSeats.Contains(seatNo.ToString())) seatNo++;
                    p.SeatNo = seatNo.ToString();
                    p.CoachNo = reservation.ClasssType[0] + "1";
                    p.Status = "Confirmed";
                    p.BerthType = berths[berthIndex];
                    p.Reservation = reservation;

                    bookedSeats.Add(p.SeatNo);
                    berthIndex = (berthIndex + 1) % berths.Length;
                    seatNo++;
                    availableSeats--;
                    anyAllocated = true;
                }
                else
                {
                    p.SeatNo = null;
                    p.CoachNo = null;
                    p.BerthType = null;

                    p.Status = "Waiting";
                    p.Reservation = reservation;

                    reservation.Status = "Waiting";
                }
            }

            // set reservation status depending on allocation
            if (anyAllocated)
            {
                reservation.Status = "Confirmed";
            }
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(currentUserId) && int.TryParse(currentUserId, out var parsedUserId))
            {
                reservation.UserId = parsedUserId;
            }
            ModelState.Clear();

            _context.Reservations.Add(reservation);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Payment), new { id = reservation.ReservationId });
        }
        public async Task<IActionResult> Edit(int id)
            {
                var reservation = await _context.Reservations
                    .Include(r => r.Passengers)
                    .FirstOrDefaultAsync(r => r.ReservationId == id);

                if (reservation == null) return NotFound();

                var day = reservation.JourneyDate.DayOfWeek.ToString();

                ViewBag.TrainId = _context.DayMasters
                    .Include(d => d.Train)
                    .Where(d =>
                        (day == "Monday" && d.Monday) ||
                        (day == "Tuesday" && d.Tuesday) ||
                        (day == "Wednesday" && d.Wednesday) ||
                        (day == "Thursday" && d.Thursday) ||
                        (day == "Friday" && d.Friday) ||
                        (day == "Saturday" && d.Saturday) ||
                        (day == "Sunday" && d.Sunday))
                    .Select(d => new SelectListItem
                    {
                        Value = d.Train.TrainId.ToString(),
                        Text = d.Train.TrainName
                    }).ToList();

                PrepareViewBags(reservation);
                return View(reservation);
            }

            [HttpPost]
            [ValidateAntiForgeryToken]
            public async Task<IActionResult> Edit(int id, Reservation model)
            {
                var res = await _context.Reservations
                    .Include(r => r.Passengers)
                    .FirstOrDefaultAsync(r => r.ReservationId == id);

                if (res == null) return NotFound();

                res.Status = model.Status;

                if (model.Passengers != null && model.Passengers.Count > 0)
                {
                    for (int i = 0; i < model.Passengers.Count; i++)
                    {
                        var pModel = model.Passengers[i];
                        var pDb = res.Passengers.FirstOrDefault(p => p.PassengerId == pModel.PassengerId);

                        if (pDb != null)
                        {
                            pDb.Name = pModel.Name;
                            pDb.Age = pModel.Age;
                            pDb.Gender = pModel.Gender;
                            pDb.IDCardNo = pModel.IDCardNo;
                        }
                        else
                        {
                            pModel.ReservationId = res.ReservationId;
                            res.Passengers.Add(pModel);
                        }
                    }
                }

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Dashboard),
                    new { date = res.JourneyDate.ToString("yyyy-MM-dd") });
            }

        public async Task<IActionResult> Delete(int id)
        {
            var res = await _context.Reservations
                .Include(r => r.Train)
                .FirstOrDefaultAsync(r => r.ReservationId == id);

            if (res == null)
                return NotFound();

            DateTime departureDateTime = res.JourneyDate.Date + res.Train.DepartureTime;

            if (DateTime.Now >= departureDateTime)
            {
                TempData["Error"] = "Completed journey bookings cannot be deleted.";
                return RedirectToAction(nameof(Dashboard));
            }

            _context.Reservations.Remove(res);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Reservation deleted successfully.";

            return RedirectToAction(nameof(Dashboard));
        }

        public async Task<IActionResult> PNRDetails(string pnr)
            {
                if (string.IsNullOrEmpty(pnr)) return View();

                var res = await _context.Reservations
                    .Include(r => r.Train)
                    .Include(r => r.Passengers)
                    .Include(r => r.Fare)
                    .FirstOrDefaultAsync(r => r.PNR == pnr.Trim());

                if (res == null)
                {
                    TempData["Error"] = "PNR Not Found";
                    return RedirectToAction(nameof(Dashboard));
                }

                return View(res);
            }
           [HttpGet]
public async Task<IActionResult> CancelTicket(string pnr)
{
    if (string.IsNullOrEmpty(pnr))
    {
        ViewBag.CanCancel = false;
        return View();
    }

    var reservation = await _context.Reservations
        .Include(r => r.Train)
        .Include(r => r.Passengers)
        .FirstOrDefaultAsync(r => r.PNR == pnr);

    if (reservation == null)
    {
        ViewBag.CanCancel = false;
        TempData["Error"] = "Invalid PNR.";
        return View();
    }

    DateTime departure =
        reservation.JourneyDate.Date + reservation.Train.DepartureTime;

    ViewBag.CanCancel = DateTime.Now < departure;

    return View(reservation);
}
            [HttpPost]
            [ValidateAntiForgeryToken]
            public async Task<IActionResult> ConfirmCancellation(
                string pnr,
                List<int> selectedPassengers)
            {
                if (string.IsNullOrEmpty(pnr))
                    return RedirectToAction("CancelTicket");

                var reservation = await _context.Reservations
                    .Include(r => r.Passengers)
                    .FirstOrDefaultAsync(r => r.PNR == pnr);

                if (reservation == null)
                    return RedirectToAction("CancelTicket");
            reservation = await _context.Reservations
.Include(r => r.Train)
.Include(r => r.Passengers)
.FirstOrDefaultAsync(r => r.PNR == pnr);

            DateTime departureDateTime =
                reservation.JourneyDate.Date + reservation.Train.DepartureTime;

            if (DateTime.Now >= departureDateTime)
            {
                TempData["Error"] = "Completed journey tickets cannot be cancelled.";
                return RedirectToAction("CancelTicket", new { pnr });
            }

            if (selectedPassengers == null || !selectedPassengers.Any())
                {
                    TempData["Error"] = "Please select at least one passenger.";
                    return RedirectToAction("CancelTicket", new { pnr });
                }

                foreach (var passenger in reservation.Passengers)
                {
                    if (selectedPassengers.Contains(passenger.PassengerId))
                    {
                        passenger.Status = "Cancelled";
                    }
                }

                var activePassengers = reservation.Passengers
                    .Count(p => p.Status != "Cancelled");

                if (activePassengers == 0)
                {
                    reservation.Status = "Cancelled";
                    reservation.TotalFare = 0;
                }
                else
                {
                    decimal perPassengerFare =
                        reservation.TotalFare / reservation.Passengers.Count;

                    reservation.TotalFare = perPassengerFare * activePassengers;
                    reservation.Status = "Confirmed";
                }

                await _context.SaveChangesAsync();

                TempData["Success"] = "Selected passengers cancelled successfully.";

                return RedirectToAction("CancelTicket", new { pnr });
            }

            private void PrepareViewBags(Reservation r)
            {
                ViewBag.FareId = new SelectList(_context.Fares, "FareId", "ClasssType", r.FareId);
                ViewBag.TrainId = new SelectList(_context.Trains, "TrainId", "TrainName", r.TrainId);
            }

        private void CleanModelState()
        {
            string[] keys =
            {
        "Train", "Fare", "PNR", "Passengers",
        "ClasssType", "FromStationId", "ToStationId",
        "User", "UserId" 
    };
            foreach (var k in keys)
            {
                ModelState.Remove(k);
            }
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
        [HttpGet]
        public async Task<IActionResult> Payment(int id)
        {
            var reservation = await _context.Reservations
                .Include(r => r.Passengers)
                .Include(r => r.Train)
                .FirstOrDefaultAsync(r => r.ReservationId == id);

            if (reservation == null ||
   (reservation.Status != "Confirmed" &&
    reservation.Status != "Waiting" &&
    reservation.Status != "Pending"))
            {
                return NotFound();
            }

            return View(reservation);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPayment(int reservationId, string paymentMethod)
        {
            var reservation = await _context.Reservations
                .Include(r => r.Passengers)
                .Include(r => r.Train)
                .FirstOrDefaultAsync(r => r.ReservationId == reservationId);

            if (reservation == null) return NotFound();



            await _context.SaveChangesAsync();

            TempData["Success"] = "Payment Successful.";

            return RedirectToAction(nameof(PNRDetails),
                new { pnr = reservation.PNR });
        }
    }
    }
