using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RailwaysProject.Models
{
    public class Train
    {
        [Key]
        public int TrainId { get; set; }
        public int TrainNo { get; set; }
        public string TrainName { get; set; } 
        public string RouteFrom { get; set; }
        public string RouteTo { get; set; }
        public string BetweenStation { get; set; }

        [DataType(DataType.Time)]
        public TimeSpan DepartureTime { get; set; }
        public int NoOfCompartments { get; set; }

        public int AC1 { get; set; }
        public int AC2 { get; set; }
        public int AC3 { get; set; }
        public int Sleeper { get; set; }
        public int General { get; set; }
        public double EstimatedDurationInHours { get; set; } 


    }
}
