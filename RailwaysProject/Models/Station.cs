using System.ComponentModel.DataAnnotations;

namespace RailwaysProject.Models
{
    public class Station
    {
        [Key]
        public int StationId { get; set; }

        public string StationCode { get; set; }
        public string StationName { get; set; }
        public string DivisionName { get; set; }
    }
}
