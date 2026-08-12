using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RailwaysProject.Models
{
    public class PaymentTransaction
    {
        [Key]
        public int PaymentTransactionId { get; set; }

        public int ReservationId { get; set; }
        public Reservation Reservation { get; set; }

        public DateTime TransactionDate { get; set; } = DateTime.Now;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        public string PaymentMethod { get; set; }

        public string Status { get; set; }

        public string TransactionType { get; set; }

        public decimal Deduction { get; set; }

        public decimal RefundAmount { get; set; }

        public string? Notes { get; set; }
    }
}
