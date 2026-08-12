using System.ComponentModel.DataAnnotations;
using RailwaysProject.Models;

namespace RailwaysProject.Models
{
    public class BookingInputModel
    {
        public int TrainId { get; set; }
        public DateTime JourneyDate { get; set; }
        public string ClasssType { get; set; }
        public int TotalPassengers { get; set; }
        public List<Passenger> Passengers { get; set; } = new List<Passenger>();
        // When availability is less than requested, user can accept partial allocation
        public bool AcceptPartialAllocation { get; set; } = false;
    }
}
