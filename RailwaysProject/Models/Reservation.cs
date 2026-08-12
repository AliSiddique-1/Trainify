using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RailwaysProject.Models
{
    public class Reservation
    {
        [Key]
        public int ReservationId { get; set; }

        [Required]
        [StringLength(10)]
        public string PNR { get; set; }


        public int TrainId { get; set; }
        public virtual Train Train { get; set; }

        public int FareId { get; set; }
        public virtual Fare Fare { get; set; }

        public string FromStationId { get; set; }
        public string ToStationId { get; set; }


        [Required]
        public DateTime JourneyDate { get; set; }

        public string ClasssType { get; set; }

        public int TotalPassengers { get; set; }


        [Column(TypeName = "decimal(18,2)")]
        public decimal BaseFare { get; set; } 

        [Column(TypeName = "decimal(18,2)")]
        public decimal ReservationFee { get; set; } 

        [Column(TypeName = "decimal(18,2)")]
        public decimal SuperFastCharge { get; set; } 

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalFare { get; set; } 

        public string Status { get; set; } = "Confirmed"; 

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public List<Passenger> Passengers { get; set; } = new List<Passenger>();
        public int? UserId { get; set; }
        public User? User { get; set; }

        public bool IsRefunded { get; set; }

        public DateTime? RefundDate { get; set; }
        [NotMapped]
        public bool AcceptWaitingList { get; set; }

    }
}