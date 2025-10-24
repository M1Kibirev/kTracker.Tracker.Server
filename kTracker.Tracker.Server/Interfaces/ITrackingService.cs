namespace kTracker.Tracker.Server.Interfaces
{
    public interface ITrackingService
    {
        Task StartAsync(CancellationToken cancellationToken);
        Task StopAsync(CancellationToken cancellationToken);
    }
}
