using kTracker.Tracker.Server.DTOs;
using kTracker.Tracker.Server.Requests.External;
using kTracker.Tracker.Server.Responses;

namespace kTracker.Tracker.Server.Interfaces
{
    public interface IApiService
    {
        Task<MessageResponse> LoginAsync();

        Task<DataResponse<List<ExternalEmployeeDto>>> GetAllEmployeesAsync();
        Task<DataResponse<SearchResponse<ExternalEmployeeDto>>> SearchEmployeesAsync(ExternalSearchRequest options);
    }
}
