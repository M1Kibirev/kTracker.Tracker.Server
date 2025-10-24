namespace kTracker.Tracker.Server.DTOs
{
    public class ExtendedLocationDto : InternalLocationDto
    {
        public int EmployeeId { get; set; }
        public string EmployeeFullname { get; set; } = null!;
    }
}
