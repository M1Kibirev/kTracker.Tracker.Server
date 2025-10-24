namespace kTracker.Tracker.Server.DTOs
{
    public class InternalLocationDto
    {
        public int Id { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public DateTimeOffset? UpdateTime { get; set; }
    }
}
