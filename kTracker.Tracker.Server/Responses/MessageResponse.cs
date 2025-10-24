namespace kTracker.Tracker.Server.Responses
{
    public class MessageResponse(bool succes, string message)
    {
        public bool Success { get; set; } = succes;
        public string Message { get; set; } = message;
    }
}
