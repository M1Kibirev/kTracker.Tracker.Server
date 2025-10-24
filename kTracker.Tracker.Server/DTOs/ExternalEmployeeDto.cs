namespace kTracker.Tracker.Server.DTOs
{
    public class ExternalEmployeeDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Surname { get; set; } = null!;
        public string Patronymic { get; set; } = null!;
        public string JobTitle { get; set; } = null!;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public DateTimeOffset? UpdateTime { get; set; }
    }
}
