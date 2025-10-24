using kTracker.Tracker.Server.Data;
using kTracker.Tracker.Server.Interfaces;
using kTracker.Tracker.Server.Models;
using kTracker.Tracker.Server.Requests;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;

namespace kTracker.Tracker.Server.Services
{
    public class TrackingService(IApiService apiService, IStorageService storageService,
        IDbContextFactory<AppDbContext> dbContext) : ITrackingService, IHostedService, IDisposable
    {
        private const string CLASS_NAME = "TrackingService.cs";

        private readonly IApiService _apiService = apiService;
        private readonly IStorageService _storageService = storageService;

        private readonly IDbContextFactory<AppDbContext> _dbContext = dbContext;

        private Timer? _timer;

        private const int UPDATE_INTERVAL = 5;

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            LoggerManager.Information(CLASS_NAME, "Сервис отслеживания запущен");

            await _storageService.LoadCredentials();
            await _apiService.LoginAsync();

            _timer = new Timer(DoWork, null, TimeSpan.Zero, TimeSpan.FromMinutes(UPDATE_INTERVAL));
            await Task.CompletedTask;
        }

        private async void DoWork(object? state)
        {
            var METHOD_NAME = "DoWork";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Запуск обновления данных местоположения");

                using var dbContext = _dbContext.CreateDbContext();

                var response = await _apiService.GetAllEmployeesAsync();

                if (!response.Success || response.Data == null)
                    throw new Exception("Ошибка возврата данных");

                foreach (var employeeDto in response.Data)
                {
                    var existingEmployee = await dbContext.Employees
                        .Include(e => e.Locations)
                        .FirstOrDefaultAsync(e => e.Id == employeeDto.Id);

                    if (existingEmployee == null)
                    {
                        var newEmployee = new EmployeeModel
                        {
                            Id = employeeDto.Id,
                            Name = employeeDto.Name,
                            Surname = employeeDto.Surname,
                            Patronymic = employeeDto.Patronymic
                        };

                        dbContext.Employees.Add(newEmployee);
                        await dbContext.SaveChangesAsync();

                        existingEmployee = newEmployee;
                    }

                    // ----- ----- ----- ----- -----

                    if (employeeDto.UpdateTime == null)
                        continue;

                    var lastLocation = existingEmployee.Locations
                        .OrderByDescending(l => l.UpdateTime)
                        .FirstOrDefault();

                    bool shouldAddNewLocation = lastLocation == null ||
                        IsLocationSignificantlyChanged(
                            lastLocation.Latitude,
                            lastLocation.Longitude,
                            employeeDto.Latitude,
                            employeeDto.Longitude
                        ) ||
                        (lastLocation.UpdateTime < employeeDto.UpdateTime &&
                         IsLocationSignificantlyChanged(
                             lastLocation.Latitude,
                             lastLocation.Longitude,
                             employeeDto.Latitude,
                             employeeDto.Longitude
                         ));

                    if (shouldAddNewLocation)
                    {
                        var newLocation = new LocationModel
                        {
                            EmployeeId = employeeDto.Id,
                            Latitude = employeeDto.Latitude,
                            Longitude = employeeDto.Longitude,
                            UpdateTime = employeeDto.UpdateTime
                        };

                        dbContext.Locations.Add(newLocation);
                        await dbContext.SaveChangesAsync();
                    }
                }

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Обновление данных успешно");
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка обновления", ex.Message);
            }
        }

        private static bool IsLocationSignificantlyChanged(double lat1, double lon1, double lat2, double lon2, double maxDistanceMeters = 50)
        {
            if (Math.Abs(lat1 - lat2) < 0.00001 && Math.Abs(lon1 - lon2) < 0.00001)
                return false;

            const double EarthRadiusMeters = 6371000;
            double dLat = (lat2 - lat1) * Math.PI / 180;
            double dLon = (lon2 - lon1) * Math.PI / 180;
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            double distance = EarthRadiusMeters * c;

            return distance > maxDistanceMeters;
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            LoggerManager.Information(CLASS_NAME, "Сервис отслеживания остановлен");
            _timer?.Change(Timeout.Infinite, 0);
            await Task.CompletedTask;
        }

        public void Dispose()
        {
            GC.SuppressFinalize(this);
        }
    }
}
