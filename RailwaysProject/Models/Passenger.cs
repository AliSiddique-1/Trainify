using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace RailwaysProject.Models
{
    public class Passenger
    {
        public int PassengerId { get; set; }

        public int ReservationId { get; set; }
        [ValidateNever]
        public Reservation Reservation { get; set; }

        public string Name { get; set; }
        public int Age { get; set; }
        public string Gender { get; set; }

        public string? SeatNo { get; set; }


        public string? CoachNo { get; set; }
        public string? BerthType { get; set; }

        public string IDCardNo { get; set; }
        public string Status { get; set; } = "Confirmed";
    }
}
