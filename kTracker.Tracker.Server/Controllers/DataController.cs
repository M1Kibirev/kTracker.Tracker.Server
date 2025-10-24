using kTracker.Tracker.Server.Data;
using kTracker.Tracker.Server.DTOs;
using kTracker.Tracker.Server.Models;
using kTracker.Tracker.Server.Requests.Internal;
using kTracker.Tracker.Server.Responses;
using kTracker.Tracker.Server.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using System.Globalization;
using Npgsql;
using System.Diagnostics;

namespace kTracker.Tracker.Server.Controllers
{
    [Route("data")]
    [ApiController]
    public class DataController(AppDbContext db) : ControllerBase
    {
        private const string CLASS_NAME = "DataController.cs";
        private readonly AppDbContext _db = db;

        [HttpGet("employees/{id}")]
        public async Task<IActionResult> GetEmployeeByIdAsync(int id)
        {
            var METHOD_NAME = $"GET data/employees/{id}";

            try
            {
                var employee = await _db.Employees
                    .Where(e => e.Id == id)
                    .Select(e => new InternalEmployeeDto
                    {
                        Id = e.Id,
                        Name = e.Name,
                        Surname = e.Surname,
                        Patronymic = e.Patronymic,
                        LastLocation = e.Locations
                            .OrderByDescending(l => l.UpdateTime)
                            .Select(l => new ExtendedLocationDto
                            {
                                Id = l.Id,
                                EmployeeId = l.EmployeeId,
                                EmployeeFullname = l.Employee.GetFullName(),
                                Latitude = l.Latitude,
                                Longitude = l.Longitude,
                                UpdateTime = l.UpdateTime
                            })
                            .FirstOrDefault()
                    })
                    .FirstOrDefaultAsync();

                if (employee == null)
                    return NotFound(new MessageResponse(false, "Сотрудник не найден"));

                return Ok(employee);
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка при возврате сотрудника", ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }

        [HttpGet("employees")]
        public async Task<IActionResult> GetAllEmployeesAsync()
        {
            var METHOD_NAME = "GET data/employees";

            try
            {
                var employees = await _db.Employees
                    .Select(e => new InternalEmployeeDto
                    {
                        Id = e.Id,
                        Name = e.Name,
                        Surname = e.Surname,
                        Patronymic = e.Patronymic,
                        LastLocation = _db.Locations
                            .Where(l => l.EmployeeId == e.Id)
                            .OrderByDescending(l => l.UpdateTime)
                            .Select(l => new ExtendedLocationDto
                            {
                                Id = l.Id,
                                EmployeeId = l.EmployeeId,
                                EmployeeFullname = l.Employee.GetFullName(),
                                Latitude = l.Latitude,
                                Longitude = l.Longitude,
                                UpdateTime = l.UpdateTime
                            })
                            .FirstOrDefault()
                    })
                    .ToListAsync();

                return Ok(employees);
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка при возврате всех сотрудников", ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }

        [HttpGet("employees/{id}/current-location")]
        public async Task<IActionResult> GetCurrentLocationAsync(int id)
        {
            var METHOD_NAME = $"GET data/employees/{id}/current-location";

            try
            {
                var location = await _db.Locations
                    .Where(l => l.EmployeeId == id)
                    .OrderByDescending(l => l.UpdateTime)
                    .Select(l => new ExtendedLocationDto
                    {
                        Id = l.Id,
                        EmployeeId = l.EmployeeId,
                        EmployeeFullname = l.Employee.GetFullName(),
                        Latitude = l.Latitude,
                        Longitude = l.Longitude,
                        UpdateTime = l.UpdateTime
                    })
                    .FirstOrDefaultAsync();

                if (location == null)
                    return NotFound(new MessageResponse(false, "Местоположение не найдено"));
                return Ok(location);
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка при возврате последнего местоположения сотрудника", ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }

        [HttpPost("employees/{id}/history")]
        public async Task<IActionResult> SearchLocationsAsync(int id, [FromBody] SearchLocationRequest request)
        {
            var METHOD_NAME = $"GET data/employees/{id}/history";

            try
            {
                var page = request.Page < 1 ? 1 : request.Page;
                var pageSize = request.PageSize < 1 ? 10 : request.PageSize;

                var query = _db.Locations
                    .Where(l => l.EmployeeId == id);

                if (!string.IsNullOrEmpty(request.TimeZoneId))
                {
                    try
                    {
                        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(request.TimeZoneId);

                        if (request.FromTime.HasValue)
                        {
                            var fromUtc = TimeZoneInfo.ConvertTimeToUtc(request.FromTime.Value.DateTime, timeZone);
                            query = query.Where(l => l.UpdateTime >= fromUtc);
                        }

                        if (request.ToTime.HasValue)
                        {
                            var toUtc = TimeZoneInfo.ConvertTimeToUtc(request.ToTime.Value.DateTime, timeZone);
                            query = query.Where(l => l.UpdateTime <= toUtc);
                        }
                    }
                    catch (TimeZoneNotFoundException)
                    {
                        return BadRequest(new MessageResponse(false, "Указанный часовой пояс не найден"));
                    }
                }

                query = request.SortBy.ToLower() switch
                {
                    _ => request.SortOrder.Equals("desc", StringComparison.CurrentCultureIgnoreCase)
                        ? query.OrderByDescending(l => l.UpdateTime)
                        : query.OrderBy(l => l.UpdateTime)
                };

                var totalItems = await query.CountAsync();

                var locations = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(l => new ExtendedLocationDto
                    {
                        Id = l.Id,
                        EmployeeId = l.EmployeeId,
                        EmployeeFullname = l.Employee.GetFullName(),
                        Latitude = l.Latitude,
                        Longitude = l.Longitude,
                        UpdateTime = l.UpdateTime
                    })
                    .ToListAsync();

                return Ok(new SearchResponse<ExtendedLocationDto>(true, "История местоположений успешно получена")
                {
                    TotalItems = totalItems,
                    Page = page,
                    PageSize = pageSize,
                    Items = locations
                });
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка при возврате истории местоположения сотрудника", ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }

        [HttpGet("locations/last-in-circle")]
        public async Task<IActionResult> GetLastInCircleAsync(
            [FromQuery] double latitude,
            [FromQuery] double longitude,
            [FromQuery] double radius,
            [FromQuery] DateTimeOffset? start,
            [FromQuery] DateTimeOffset? end)
        {
            var METHOD_NAME = "POST data/locations/last-in-circle";

            try
            {
                var endTime = end != null ? end.Value.ToUniversalTime() : DateTimeOffset.UtcNow;
                var startTime = start != null ? start.Value.ToUniversalTime() : DateTimeOffset.MinValue;

                var locations = await _db.Locations
                    .FromSqlInterpolated($@"
                        SELECT DISTINCT ON (""EmployeeId"") *
                        FROM public.""Locations""
                        WHERE ST_DWithin(
                            ST_Transform(""GeoPoint"", 3857),
                            ST_Transform(ST_SetSRID(ST_MakePoint({longitude}, {latitude}), 4326), 3857),
                            {radius}
                        )
                        AND ""UpdateTime"" BETWEEN {startTime} AND {endTime}
                        ORDER BY ""EmployeeId"", ""UpdateTime"" DESC
                    ")
                    .Select(l => new ExtendedLocationDto
                    {
                        Id = l.Id,
                        EmployeeId = l.EmployeeId,
                        EmployeeFullname = l.Employee.GetFullName(),
                        Latitude = l.Latitude,
                        Longitude = l.Longitude,
                        UpdateTime = l.UpdateTime
                    })
                    .ToListAsync();

                return Ok(locations);
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка при возврате сотрудников в области", ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }

        [HttpPost("locations/last-in-polygon")]
        public async Task<IActionResult> GetLastInPolygonAsync(
    [FromBody] InternalPointDto[] points,
    [FromQuery] DateTimeOffset? start = null,
    [FromQuery] DateTimeOffset? end = null)
        {
            var METHOD_NAME = "POST data/locations/last-in-polygon";

            try
            {
                var endTime = end != null ? end.Value.ToUniversalTime() : DateTimeOffset.UtcNow;
                var startTime = start != null ? start.Value.ToUniversalTime() : DateTimeOffset.MinValue;

                var culture = CultureInfo.InvariantCulture;

                var coords = points
                    .Select(p => $"{p.Longitude.ToString(culture)} {p.Latitude.ToString(culture)}")
                    .ToList();

                if (coords.First() != coords.Last())
                    coords.Add(coords.First());

                var polygonWkt = $"POLYGON(({string.Join(", ", coords)}))";

                // Создаем все параметры
                var parameters = new[]
                {
                    new NpgsqlParameter("wkt", polygonWkt),
                    new NpgsqlParameter("startTime", startTime),
                    new NpgsqlParameter("endTime", endTime)
                };

                var locations = await _db.Locations
                    .FromSqlRaw(@"
                        WITH LocationsInPolygon AS (
                            SELECT *
                            FROM public.""Locations""
                            WHERE ST_Within(
                                ST_Transform(""GeoPoint"", 3857),
                                ST_Transform(ST_GeomFromText(@wkt, 4326), 3857)
                            )
                            AND ""UpdateTime"" BETWEEN @startTime AND @endTime
                        ),
                        LastLocations AS (
                            SELECT DISTINCT ON (""EmployeeId"") *
                            FROM LocationsInPolygon
                            ORDER BY ""EmployeeId"", ""UpdateTime"" DESC
                        )
                        SELECT * FROM LastLocations", parameters)
                    .Select(l => new ExtendedLocationDto
                    {
                        Id = l.Id,
                        EmployeeId = l.EmployeeId,
                        EmployeeFullname = l.Employee.GetFullName(),
                        Latitude = l.Latitude,
                        Longitude = l.Longitude,
                        UpdateTime = l.UpdateTime
                    })
                    .ToListAsync();

                return Ok(locations);
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка при возврате сотрудников в полигоне", ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }

        [HttpPost("locations/all-in-circle")]
        public async Task<IActionResult> GetAllInCircleForEmployeeAsync([FromBody] SearchCircleRequest request)
        {
            var METHOD_NAME = "POST data/locations/all-in-circle";

            try
            {
                request.From = request.From.ToUniversalTime();
                request.To = request.To.ToUniversalTime();

                var locations = await _db.Locations
                    .FromSqlInterpolated($@"
                        SELECT *
                        FROM public.""Locations""
                        WHERE ""EmployeeId"" = {request.EmployeeId}
                          AND ""UpdateTime"" BETWEEN {request.From} AND {request.To}
                          AND ST_DWithin(
                              ST_Transform(""GeoPoint"", 3857),
                              ST_Transform(ST_SetSRID(ST_MakePoint({request.Longitude}, {request.Latitude}), 4326), 3857),
                              {request.Radius}
                          )
                    ")
                    .Select(l => new ExtendedLocationDto
                    {
                        Id = l.Id,
                        EmployeeId = l.EmployeeId,
                        EmployeeFullname = l.Employee.GetFullName(),
                        Latitude = l.Latitude,
                        Longitude = l.Longitude,
                        UpdateTime = l.UpdateTime
                    })
                    .ToListAsync();

                return Ok(locations);
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка при поиске всех локаций сотрудника в окружности", ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }

        [HttpPost("locations/all-in-polygon")]
        public async Task<IActionResult> GetAllInPolygonForEmployeeAsync([FromBody] SearchPolygonRequest request)
        {
            var METHOD_NAME = "POST data/locations/all-in-polygon";

            try
            {
                request.From = request.From.ToUniversalTime();
                request.To = request.To.ToUniversalTime();

                var culture = CultureInfo.InvariantCulture;

                var coords = request.Points
                    .Select(p => $"{p.Longitude.ToString(culture)} {p.Latitude.ToString(culture)}")
                    .ToList();

                if (coords.First() != coords.Last())
                    coords.Add(coords.First());

                var polygonWkt = $"POLYGON(({string.Join(", ", coords)}))";

                var wktParam = new NpgsqlParameter("wkt", polygonWkt);
                var employeeParam = new NpgsqlParameter("empId", request.EmployeeId);
                var fromParam = new NpgsqlParameter("from", request.From);
                var toParam = new NpgsqlParameter("to", request.To);

                var locations = await _db.Locations
                    .FromSqlRaw(@"
                        SELECT *
                        FROM public.""Locations""
                        WHERE ""EmployeeId"" = @empId
                          AND ""UpdateTime"" BETWEEN @from AND @to
                          AND ST_Within(
                              ST_Transform(""GeoPoint"", 3857),
                              ST_Transform(ST_GeomFromText(@wkt, 4326), 3857)
                          )
                    ", employeeParam, fromParam, toParam, wktParam)
                    .Select(l => new ExtendedLocationDto
                    {
                        Id = l.Id,
                        EmployeeId = l.EmployeeId,
                        EmployeeFullname = l.Employee.GetFullName(),
                        Latitude = l.Latitude,
                        Longitude = l.Longitude,
                        UpdateTime = l.UpdateTime
                    })
                    .ToListAsync();

                return Ok(locations);
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка при поиске всех локаций сотрудника в полигоне", ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }



        [HttpPost("employees/search")]
        public async Task<IActionResult> SearchEmployeesAsync([FromBody] SearchEmployeeRequest options)
        {
            var METHOD_NAME = "POST data/employees/search";

            try
            {
                var query = _db.Employees.AsQueryable();

                if (!string.IsNullOrEmpty(options.SearchTerm))
                {
                    query = query.Where(e =>
                        EF.Functions.ILike(e.Surname, $"%{options.SearchTerm}%") ||
                        EF.Functions.ILike(e.Name, $"%{options.SearchTerm}%") ||
                        EF.Functions.ILike(e.Patronymic, $"%{options.SearchTerm}%"));
                }

                query = options.SortBy switch
                {
                    "name" => options.SortOrder == "desc" ? query.OrderByDescending(e => e.Name) : query.OrderBy(e => e.Name),
                    _ => options.SortOrder == "desc" ? query.OrderByDescending(e => e.Surname) : query.OrderBy(e => e.Surname)
                };

                var totalItems = await query.CountAsync();

                var employees = await query
                    .Skip((options.Page - 1) * options.PageSize)
                    .Take(options.PageSize)
                    .Select(e => new InternalEmployeeDto
                    {
                        Id = e.Id,
                        Name = e.Name,
                        Surname = e.Surname,
                        Patronymic = e.Patronymic,
                        LastLocation = _db.Locations
                            .Where(l => l.EmployeeId == e.Id)
                            .OrderByDescending(l => l.UpdateTime)
                            .Select(l => new ExtendedLocationDto
                            {
                                Id = l.Id,
                                EmployeeId = l.EmployeeId,
                                EmployeeFullname = l.Employee.GetFullName(),
                                Latitude = l.Latitude,
                                Longitude = l.Longitude,
                                UpdateTime = l.UpdateTime
                            })
                            .FirstOrDefault()
                    })
                    .ToListAsync();

                return Ok(new SearchResponse<InternalEmployeeDto>(true, "Успешный поиск")
                {
                    TotalItems = totalItems,
                    Page = options.Page,
                    PageSize = options.PageSize,
                    Items = employees
                });
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка при поиске сотрудников", ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }
    }
}
