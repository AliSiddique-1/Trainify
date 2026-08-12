using RailwaysProject.Models;
using System.Collections.Generic;
namespace RailwaysProject.Models
{
    public class DashboardViewModel
    {
        public decimal TotalRevenue { get; set; }
        public int TotalBookings { get; set; }
        public int TotalTrains { get; set; }
        public int TotalUsers { get; set; }
        public int CancelledTickets { get; set; }
        public int WaitingListCount { get; set; }

        public DateTime SelectedDate { get; set; } = DateTime.Today;
        public DateTime Date { get; set; } = DateTime.Today;

        public decimal OpeningBalance { get; set; }
        public decimal TotalCollection { get; set; }
        public decimal WaitingCollection { get; set; }
        public decimal TotalRefunds { get; set; }
        public decimal NetCash { get; set; }
        public List<DailyCash> Transactions { get; set; } = new List<DailyCash>();

        public List<User> UsersList { get; set; }
        public List<Reservation> RecentReservations { get; set; } = new List<Reservation>();
    }
    public class PaymentViewModel
    {
        public int ReservationId { get; set; }
        public string PNR { get; set; }
        public decimal Amount { get; set; }
        public string TrainName { get; set; }
        public string PaymentMethod { get; set; } // e.g., Cash, Card, EasyPaisa
    }
}