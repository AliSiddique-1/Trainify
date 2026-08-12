namespace RailwaysProject.Models
{
    public class DailyCash
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public decimal TotalReceived { get; set; }
        public decimal TotalRefuned { get; set; }
        public decimal NetAmount => TotalReceived - TotalRefuned;
    }
}
