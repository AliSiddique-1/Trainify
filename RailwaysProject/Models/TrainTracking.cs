using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RailwaysProject.Models
{
    public class TrainTracking
    {
        public int Id { get; set; }

        public int TrainId { get; set; }

        [ForeignKey("TrainId")]
        public Train Train { get; set; }

        // Train abhi kis schedule par hai
        public int TrainScheduleId { get; set; }

        [ForeignKey("TrainScheduleId")]
        public TrainSchedule TrainSchedule { get; set; }

        public int EtaMinutes { get; set; }

        public string Status { get; set; } = "Running";

        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}