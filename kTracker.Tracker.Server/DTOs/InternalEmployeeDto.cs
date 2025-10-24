namespace kTracker.Tracker.Server.DTOs
{
    public class InternalEmployeeDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Surname { get; set; } = null!;
        public string Patronymic { get; set; } = null!;
        public InternalLocationDto? LastLocation { get; set; }
    }
}
