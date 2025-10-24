using System.ComponentModel.DataAnnotations;
using NetTopologySuite.Geometries;

namespace kTracker.Tracker.Server.Models
{
    public class EmployeeModel
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string Surname { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string Patronymic { get; set; } = null!;

        public string GetFullName() => $"{Surname} {Name[..1]}.{Patronymic[..1]}.";


        public List<LocationModel> Locations { get; set; } = [];
    }
}
