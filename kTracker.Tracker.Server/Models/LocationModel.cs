using System.ComponentModel.DataAnnotations;
using NetTopologySuite.Geometries;

namespace kTracker.Tracker.Server.Models
{
    public class LocationModel
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }

        [Required]
        public double Latitude { get; set; }

        [Required]
        public double Longitude { get; set; }

        public DateTimeOffset? UpdateTime { get; set; }


        public EmployeeModel Employee { get; set; } = null!;
        public Point GeoPoint { get; set; } = null!;
    }
}
