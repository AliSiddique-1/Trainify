using System.ComponentModel.DataAnnotations.Schema;

namespace RailwaysProject.Models
{
    public class TrainSchedule
    {
        public int Id { get; set; }

        public int TrainId { get; set; }
        public Train Train { get; set; }

        public int StationId { get; set; }
        [ForeignKey("StationId")]
        public Station Station { get; set; }
        public TimeSpan ArrivalTime { get; set; }
        public TimeSpan DepartureTime { get; set; }

        public int Distance { get; set; }
        public int StopOrder { get; set; }
    }
}
