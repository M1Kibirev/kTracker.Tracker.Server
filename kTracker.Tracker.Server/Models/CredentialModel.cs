namespace kTracker.Tracker.Server.Models
{
    public class CredentialModel
    {
        public int Id { get; set; }
        public string Key { get; set; } = null!;
        public string Value { get; set; } = null!;
    }
}
