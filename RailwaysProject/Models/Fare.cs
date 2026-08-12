using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RailwaysProject.Models
{
    public class Fare
    {
        public int FareId { get; set; }

        public string  ClasssType {get; set;}

        [Required]
        public decimal RatePerKm { get; set; }

        public decimal ReservationFee { get; set; }

        public decimal SuperFastCharge { get; set; }
        public bool IsActive { get; set; } = true;
        public string Remarks { get; set; }
    }
}
