using System.ComponentModel.DataAnnotations.Schema;
using kTracker.Tracker.Server.Controllers;
using kTracker.Tracker.Server.DTOs;

namespace kTracker.Tracker.Server.Requests.Internal
{
    public class SearchPolygonRequest
    {
        [NotMapped]
        private DateTimeOffset _from;
        public DateTimeOffset From { get => _from; set => _from = value.ToUniversalTime(); }
        [NotMapped]
        private DateTimeOffset _to;
        public DateTimeOffset To { get => _to; set => _to = value.ToUniversalTime(); }
        public int EmployeeId { get; set; }
        public InternalPointDto[] Points { get; set; } = [];
    }
}
