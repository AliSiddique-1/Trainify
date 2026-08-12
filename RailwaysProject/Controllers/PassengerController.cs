    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.EntityFrameworkCore;
    using RailwaysProject.Data;
    using RailwaysProject.Models;
    using System.Security.Claims;
    using System.Linq;

    namespace RailwaysProject.Controllers
    {
        [Authorize(Roles = "Passenger,Admin,Clerk")]
        public class PassengerController : Controller
        {
            private readonly AppDbContext _context;

            public PassengerController(AppDbContext context)
            {
                _context = context;
            }

            public async Task<IActionResult> Index()
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                int.TryParse(userIdStr, out var userId);

                var reservations = await _context.Reservations
                    .Include(r => r.Train)
                    .Where(r => r.UserId == userId)
                    .OrderByDescending(r => r.JourneyDate)
                    .ToListAsync();

                return View(reservations);
            }

            [HttpGet]
            public IActionResult PNRCheck()
            {
                return View();
            }

            [HttpPost]
            public async Task<IActionResult> PNRCheck(string pnr)
            {
                Reservation? reservation = null;

                if (!string.IsNullOrEmpty(pnr))
                {
                    reservation = await _context.Reservations
                        .Include(r => r.Train)
                        .Include(r => r.Passengers)
                        .FirstOrDefaultAsync(r => r.PNR == pnr.Trim());
                }

                if (reservation == null)
                {
                    ViewBag.Error = string.IsNullOrEmpty(pnr) ? "Please enter PNR" : "PNR not found";
                    reservation = new Reservation();
                }

                return View(reservation);
            }

            [HttpGet]
            public IActionResult SearchTrain()
            {
                return View();
            }

            [HttpPost]
            public async Task<IActionResult> SearchTrain(DateTime journeyDate)
            {
                // prevent searching for past dates
                if (journeyDate.Date < DateTime.Today)
                {
                    ViewBag.Date = journeyDate;
                    ViewBag.Error = "Please select today or a future date.";
                    return View("TrainResult", new List<Train>());
                }
                string day = journeyDate.DayOfWeek.ToString();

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
                return View("TrainResult", trains);
            }
            [HttpGet]
            public async Task<IActionResult> TrainSchedule(int trainId)
            {
                var schedule = await _context.TrainSchedules
                    .Include(s => s.Station)
                    .Where(s => s.TrainId == trainId)
                    .OrderBy(s => s.StopOrder)
                    .ToListAsync();

                var train = await _context.Trains.FindAsync(trainId);

                ViewBag.TrainId = trainId;
                ViewBag.TrainName = train?.TrainName ?? "Train";

                if (schedule.Any())
                {
                    ViewBag.RouteFrom = schedule.First().Station?.StationName ?? "N/A";
                    ViewBag.RouteTo = schedule.Last().Station?.StationName ?? "N/A";

                    var duration = schedule.Last().ArrivalTime - schedule.First().DepartureTime;
                    ViewBag.Duration = $"{(int)duration.TotalHours}h {duration.Minutes}m";
                }
                else
                {
                    ViewBag.RouteFrom = "N/A";
                    ViewBag.RouteTo = "N/A";
                    ViewBag.Duration = "0h";
                }

                return View(schedule);
            }

            [HttpGet]
            public async Task<IActionResult> Book(int trainId, DateTime date, int totalPassengers = 1)
            {
                if (date.Date < DateTime.Today)
                {
                    TempData["Error"] = "Selected journey date is in the past. Please choose today or a future date.";
                    return RedirectToAction("SearchTrain");
                }
                var train = await _context.Trains.FindAsync(trainId);
                if (train == null) return NotFound();

                ViewBag.ClassTypes = new List<string>
                {
                    train.AC1 > 0 ? "AC1" : null,
                    train.AC2 > 0 ? "AC2" : null,
                    train.AC3 > 0 ? "AC3" : null,
                    train.Sleeper > 0 ? "Sleeper" : null,
                    train.General > 0 ? "General" : null
                }.Where(x => x != null).ToList();

                var model = new Reservation
                {
                    TrainId = trainId,
                    JourneyDate = date,
                    TotalPassengers = totalPassengers,
                    Train = train,
                    Passengers = Enumerable.Range(0, Math.Max(1, totalPassengers))
                                           .Select(i => new Passenger()).ToList()
                };

                    ModelState.Clear();
                    return View(model);
            }

            [HttpPost]
            public async Task<IActionResult> Book([Bind("TrainId,JourneyDate,ClasssType,TotalPassengers,Passengers,AcceptPartialAllocation")] BookingInputModel input)
            {
                var train = await _context.Trains.FindAsync(input.TrainId);
                if (train == null) return NotFound();

                var serverFields = new[] { "PNR", "FareId", "Fare", "Train", "TrainId", "ToStationId", "FromStationId", "BaseFare", "ReservationFee", "SuperFastCharge", "TotalFare", "Status", "CreatedAt" };
                foreach (var k in serverFields)
                {
                    if (ModelState.ContainsKey(k)) ModelState.Remove(k);
                }

                int totalClassSeats = input.ClasssType switch
                {
                    "AC1" => train.AC1,
                    "AC2" => train.AC2,
                    "AC3" => train.AC3,
                    "Sleeper" => train.Sleeper,
                    "General" => train.General,
                    _ => 0
                };

                var action = (Request.Form["formAction"].FirstOrDefault() ?? "").ToLowerInvariant();
                if (string.IsNullOrEmpty(action))
                {
                    var hasPassengerFields = Request.Form.Keys.Any(k => k.StartsWith("Passengers["));
                    action = hasPassengerFields ? "confirm" : "check";
                }

                if (action == "confirm")
                {
                    var keysToRemove = new[] { "PNR", "FareId", "Train", "ToStationId", "FromStationId", "BaseFare", "ReservationFee", "SuperFastCharge", "TotalFare", "Status", "CreatedAt" };
                    foreach (var k in keysToRemove)
                    {
                        if (ModelState.ContainsKey(k)) ModelState.Remove(k);
                    }
                }

                if (action == "check")
                {
                    var model = new Reservation
                    {
                        TrainId = train.TrainId,
                        Train = train,
                        JourneyDate = input.JourneyDate,
                        ClasssType = input.ClasssType,
                        TotalPassengers = input.TotalPassengers,
                        Passengers = Enumerable.Range(0, Math.Max(1, input.TotalPassengers))
                                               .Select(i => new Passenger()).ToList()
                    };
                    ViewBag.ClassTypes = new List<string>
                    {
                        train.AC1 > 0 ? "AC1" : null,
                        train.AC2 > 0 ? "AC2" : null,
                        train.AC3 > 0 ? "AC3" : null,
                        train.Sleeper > 0 ? "Sleeper" : null,
                        train.General > 0 ? "General" : null
                    }.Where(x => x != null).ToList();

                    if (!string.IsNullOrEmpty(model.ClasssType))
                    {
                        int classSeats = model.ClasssType switch
                        {
                            "AC1" => train.AC1,
                            "AC2" => train.AC2,
                            "AC3" => train.AC3,
                            "Sleeper" => train.Sleeper,
                            "General" => train.General,
                            _ => 0
                        };
                        var bookedCount = await _context.Passengers
                            .Where(p => p.Reservation.TrainId == model.TrainId &&
                                        p.Reservation.JourneyDate == model.JourneyDate &&
                                        p.Reservation.ClasssType == model.ClasssType &&
                                        p.Status != "Cancelled")
                            .CountAsync();

                        var avail = Math.Max(0, classSeats - bookedCount);
                        ViewBag.AvailableSeats = avail;
                        if (avail == 0)
                        {
                            ViewBag.Info = "Selected class is full — if you proceed reservations will be added to WAITING list.";
                        }
                        else if (avail < model.TotalPassengers)
                        {
                            ViewBag.Info = $"Only {avail} seat(s) available — remaining will be added to WAITING list.";
                        }
                    }
                    return View(model);
                }
                var reservation = new Reservation
                {
                    TrainId = train.TrainId,
                    Train = train,
                    JourneyDate = input.JourneyDate,
                    ClasssType = input.ClasssType,
                    Passengers = input.Passengers.Where(p => !string.IsNullOrWhiteSpace(p.Name)).ToList(),
                    TotalPassengers = input.Passengers.Count(p => !string.IsNullOrWhiteSpace(p.Name))
                };

                if (!reservation.Passengers.Any())
                {
                    ModelState.AddModelError("", "At least one passenger is required.");
                    ViewBag.ClassTypes = new List<string>
                    {
                        train.AC1 > 0 ? "AC1" : null,
                        train.AC2 > 0 ? "AC2" : null,
                        train.AC3 > 0 ? "AC3" : null,
                        train.Sleeper > 0 ? "Sleeper" : null,
                        train.General > 0 ? "General" : null
                    }.Where(x => x != null).ToList();
                    return View(reservation);
                }

                var fare = await _context.Fares.FirstOrDefaultAsync(f => f.ClasssType == reservation.ClasssType);
                if (fare == null)
                {
                    ModelState.AddModelError("", "Fare details not found.");
                    ViewBag.ClassTypes = new List<string>
                    {
                        train.AC1 > 0 ? "AC1" : null,
                        train.AC2 > 0 ? "AC2" : null,
                        train.AC3 > 0 ? "AC3" : null,
                        train.Sleeper > 0 ? "Sleeper" : null,
                        train.General > 0 ? "General" : null
                    }.Where(x => x != null).ToList();
                    return View(reservation);
                }

                int distance = await _context.TrainSchedules
                    .Where(s => s.TrainId == reservation.TrainId)
                    .MaxAsync(s => (int?)s.Distance) ?? 0;

                reservation.FromStationId = train.RouteFrom ?? "";
                reservation.ToStationId = train.RouteTo ?? "";
                reservation.FareId = fare.FareId;
                reservation.BaseFare = distance * fare.RatePerKm;
                reservation.ReservationFee = fare.ReservationFee;
                reservation.SuperFastCharge = fare.SuperFastCharge;
                reservation.TotalPassengers = reservation.Passengers.Count;
                reservation.TotalFare = (reservation.BaseFare + reservation.ReservationFee + reservation.SuperFastCharge) * reservation.TotalPassengers;

                var bookedSeats = await _context.Passengers
                    .Where(p => p.Reservation.TrainId == reservation.TrainId &&
                                p.Reservation.JourneyDate == reservation.JourneyDate &&
                                p.Reservation.ClasssType == reservation.ClasssType &&
                                p.Status != "Cancelled")
                    .Select(p => p.SeatNo).ToListAsync();

                int availableSeats = Math.Max(0, totalClassSeats - bookedSeats.Count);
                if (availableSeats > 0 && availableSeats < reservation.TotalPassengers && !input.AcceptPartialAllocation)
                {
                    ViewBag.AvailableSeats = availableSeats;
                    ViewBag.PartialNeeded = true;
                    ViewBag.Info = $"Only {availableSeats} seat(s) available. Check the box below to accept partial allocation and place the remaining passengers on the waiting list.";
                    ViewBag.ClassTypes = new List<string>
                    {
                        train.AC1 > 0 ? "AC1" : null,
                        train.AC2 > 0 ? "AC2" : null,
                        train.AC3 > 0 ? "AC3" : null,
                        train.Sleeper > 0 ? "Sleeper" : null,
                        train.General > 0 ? "General" : null
                    }.Where(x => x != null).ToList();
                    return View(reservation);
                }
                int nextSeat = 1;
                while (bookedSeats.Contains(nextSeat.ToString())) nextSeat++;
            string[] berths = { "Lower", "Middle", "Upper", "Side Lower", "Side Upper" };
            int berthIndex = 0;

            foreach (var p in reservation.Passengers)
            {
                if (availableSeats > 0)
                {
                    while (bookedSeats.Contains(nextSeat.ToString()))
                        nextSeat++;

                    p.SeatNo = nextSeat.ToString();
                    p.CoachNo = reservation.ClasssType[0] + "1";
                    p.BerthType = berths[berthIndex];

                    p.Status = "Confirmed";

                    bookedSeats.Add(nextSeat.ToString());

                    berthIndex = (berthIndex + 1) % berths.Length;
                    nextSeat++;
                    availableSeats--;
                }
                else
                {
                    p.SeatNo = null;
                    p.CoachNo = null;
                    p.BerthType = null;

                    p.Status = "Waiting";
                }
            }

            reservation.Status =
                reservation.Passengers.Any(x => x.Status == "Waiting")
                    ? "Waiting"
                    : "Confirmed";
            
                var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(uidStr, out var uidVal)) reservation.UserId = uidVal; else reservation.UserId = null;
                reservation.PNR = Guid.NewGuid().ToString("N")[..10].ToUpper();
                reservation.CreatedAt = DateTime.Now;

                _context.Reservations.Add(reservation);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Payment), new { id = reservation.ReservationId });
            }
            public async Task<IActionResult> Result(string pnr)
            {
                var reservation = await _context.Reservations
                    .Include(r => r.Train)
                    .Include(r => r.Passengers)
                    .FirstOrDefaultAsync(r => r.PNR == pnr);

                return View(reservation);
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
    reservation.Status != "Waiting"))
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
                .FirstOrDefaultAsync(r => r.ReservationId == reservationId);

            if (reservation == null)
                return NotFound();

            bool paymentExists = await _context.PaymentTransactions
                .AnyAsync(t =>
                    t.ReservationId == reservation.ReservationId &&
                    t.TransactionType == "Payment");

            if (!paymentExists)
            {
                _context.PaymentTransactions.Add(new PaymentTransaction
                {
                    ReservationId = reservation.ReservationId,
                    TransactionType = "Payment",
                    Amount = reservation.TotalFare,
                    RefundAmount = 0,
                    Deduction = 0,
                    PaymentMethod = paymentMethod,
                    Status = "Success",
                    TransactionDate = DateTime.Now,
                    Notes = reservation.Status == "Confirmed"
                        ? "Booking Confirmed"
                        : "Waiting List Booking"
                });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = reservation.Status == "Confirmed"
                ? "Booking Confirmed Successfully."
                : "Seats are full. Your booking is in Waiting List.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
            [ValidateAntiForgeryToken]
            public async Task<IActionResult> Cancel(int reservationId, string? source = null)
            {
                var reservation = await _context.Reservations
        .Include(r => r.Passengers)
        .Include(r => r.Train)
        .FirstOrDefaultAsync(r => r.ReservationId == reservationId);

                if (reservation == null)
                    return NotFound();

            DateTime departureDateTime =
                reservation.JourneyDate.Date + reservation.Train.DepartureTime;

            if (DateTime.Now >= departureDateTime)
            {
                TempData["Error"] = "Completed journey cannot be cancelled.";

                if (string.Equals(source, "Clerk", StringComparison.OrdinalIgnoreCase))
                {
                    return RedirectToAction("Dashboard", "Clerk");
                }

                if (string.Equals(source, "Admin", StringComparison.OrdinalIgnoreCase))
                {
                    return RedirectToAction("Dashboard", "Admin");
                }

                return RedirectToAction(nameof(Index));
            }
            reservation.Status = "Cancelled";
                int freedSeats = 0;
                foreach (var p in reservation.Passengers)
                {
                    if (!string.IsNullOrEmpty(p.SeatNo) && p.Status != "Cancelled") freedSeats++;
                    p.Status = "Cancelled";
                }

                await _context.SaveChangesAsync();

                if (freedSeats <= 0)
                {
                    TempData["Success"] = "Reservation cancelled.";
                    if (string.Equals(source, "Clerk", StringComparison.OrdinalIgnoreCase))
                    {
                        return RedirectToAction("Dashboard", "Clerk", new { date = reservation.JourneyDate.Date.ToString("yyyy-MM-dd") });
                    }
                    if (string.Equals(source, "Admin", StringComparison.OrdinalIgnoreCase))
                    {
                        return RedirectToAction("Dashboard", "Admin");
                    }
                    return RedirectToAction(nameof(Index));
                }

               var waitingPassengers = await _context.Passengers
                    .Include(p => p.Reservation)
                    .Where(p => p.Reservation.TrainId == reservation.TrainId &&
                                p.Reservation.JourneyDate == reservation.JourneyDate &&
                                p.Reservation.ClasssType == reservation.ClasssType &&
                                p.Status == "Waiting")
                    .OrderBy(p => p.Reservation.CreatedAt)
                    .ToListAsync();

                var bookedSeatStrings = await _context.Passengers
                    .Where(p => p.Reservation.TrainId == reservation.TrainId &&
                                p.Reservation.JourneyDate == reservation.JourneyDate &&
                                p.Reservation.ClasssType == reservation.ClasssType &&
                                p.Status == "Confirmed")
                    .Select(p => p.SeatNo)
                    .ToListAsync();

                var bookedSeatNumbers = new HashSet<int>(bookedSeatStrings.Where(s => int.TryParse(s, out _)).Select(s => int.Parse(s)));
            int nextSeat = 1;
            while (bookedSeatNumbers.Contains(nextSeat))
            {
                nextSeat++;
            }
            int allocated = 0;
                var updatedReservations = new HashSet<int>();
                var allocatedInfos = new List<string>();

                foreach (var wp in waitingPassengers)
                {
                    if (allocated >= freedSeats) break;

                    while (bookedSeatNumbers.Contains(nextSeat)) nextSeat++;
                    wp.SeatNo = nextSeat.ToString();
                    wp.CoachNo = reservation.ClasssType?[0] + "1";
                    wp.Status = "Confirmed";
                    bookedSeatNumbers.Add(nextSeat);
                    nextSeat++;
                    allocated++;

                    try
                    {
                        var parentPnr = wp.Reservation?.PNR ?? "";
                        var pname = string.IsNullOrEmpty(wp.Name) ? "Passenger" : wp.Name;
                        allocatedInfos.Add($"PNR: {parentPnr} - {pname} assigned Seat {wp.SeatNo}");
                    }
                    catch { }

                    var parent = wp.Reservation;
                    if (parent != null)
                    {
                        updatedReservations.Add(parent.ReservationId);
                    }
                }

                foreach (var resId in updatedReservations)
                {
                    var r = await _context.Reservations
                        .Include(x => x.Passengers)
                        .FirstOrDefaultAsync(x => x.ReservationId == resId);
                    if (r == null) continue;

                    if (r.Passengers.All(p => p.Status == "Confirmed"))
                    {
                        r.Status = "Confirmed";

                        var existsTx = await _context.PaymentTransactions.AnyAsync(t => t.ReservationId == r.ReservationId);
                        if (!existsTx)
                        {
                            var tx = new PaymentTransaction
                            {
                                ReservationId = r.ReservationId,
                                Amount = r.TotalFare,
                                PaymentMethod = "AutoCharge",
                                Status = "Success",
                                TransactionDate = DateTime.Now
                            };
                            _context.PaymentTransactions.Add(tx);
                        }
                    }
                    else
                    {
                        r.Status = "Waiting";
                    }
                }

                await _context.SaveChangesAsync();

                if (allocated > 0)
                {
                    TempData["Success"] = $"Cancelled and allocated {allocated} waiting passenger(s).";
                    TempData["AllocatedList"] = string.Join("<br>", allocatedInfos);
                }
                else
                {
                    TempData["Success"] = "Reservation cancelled.";
                }
                if (string.Equals(source, "Clerk", StringComparison.OrdinalIgnoreCase))
                {
                    return RedirectToAction("Dashboard", "Clerk", new { date = reservation.JourneyDate.Date.ToString("yyyy-MM-dd") });
                }
                if (string.Equals(source, "Admin", StringComparison.OrdinalIgnoreCase))
                {
                    return RedirectToAction("Dashboard", "Admin");
                }
                return RedirectToAction(nameof(Index));
            }
      
        }
    }
