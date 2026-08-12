using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RailwaysProject.Models
{
    public class CancellationRule
    {
        public int Id { get; set; }
        public int FareId { get; set; }
        public Fare Fare { get; set; }
        [Required]  
        public int HoursBeforeJourney { get; set; }
        [Required]
        public string FeeType {get; set;}
        [Column(TypeName = "decimal(10,2)")]
        public decimal Amount { get; set; }  
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}
