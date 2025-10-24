using kTracker.Tracker.Server.Requests.External;
using kTracker.Tracker.Server.Responses;
using kTracker.Tracker.Server.Interfaces;
using System.Text.Json;
using System.Net;
using kTracker.Tracker.Server.DTOs;

namespace kTracker.Tracker.Server.Services
{
    public class ApiService(IStorageService storageService, HttpClient httpClient) : IApiService
    {
        private readonly HttpClient _client = httpClient;

        private readonly IStorageService _storageService = storageService;

        private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

        private const string CLASS_NAME = "ApiService.cs";
        private const string UNKNOWN_ERROR = "Неизвестная ошибка сервера";

        private const string USERNAME_KEY = "username_key";
        private const string PASSWORD_KEY = "password_key";

        public async Task<MessageResponse> LoginAsync()
        {
            var METHOD_NAME = "LoginAsync";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Попытка входа пользователя");

                var username = await _storageService.GetAsync(USERNAME_KEY);
                var password = await _storageService.GetAsync(PASSWORD_KEY);

                if (username == null || password == null)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Отсутствуют учётные данные");
                    return new MessageResponse(false, "Отсутствуют учётные данные в хранилище");
                }

                var request = new ExternalLoginRequest(username, password);

                var response = await _client.PostAsJsonAsync("auth/login/user", request);
                var body = await response.Content.ReadAsStringAsync();
                var doc = JsonDocument.Parse(body);

                if (!response.IsSuccessStatusCode)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Ошибка входа");
                    return new MessageResponse(false, doc.RootElement.GetProperty("message").GetString() ?? UNKNOWN_ERROR);
                }

                var accessToken = doc.RootElement.GetProperty("accessToken").GetString();

                if (accessToken == null)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Ошибка входа");
                    return new MessageResponse(false, doc.RootElement.GetProperty("message").GetString() ?? UNKNOWN_ERROR);
                }

                _client.DefaultRequestHeaders.Authorization = new("Bearer", accessToken);

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Успешный вход");
                return new MessageResponse(true, "Вы успешно авторизовались");
            }
            catch (JsonException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка парсинга JSON", ex.Message);
                return new MessageResponse(false, "Ошибка парсинга JSON");
            }
            catch (HttpRequestException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка сети", ex.Message);
                return new MessageResponse(false, "Ошибка сети");
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Необработанное исключение", ex.Message);
                return new MessageResponse(false, "Внутренняя ошибка сервера");
            }
        }

        public async Task<DataResponse<List<ExternalEmployeeDto>>> GetAllEmployeesAsync()
        {
            var METHOD_NAME = "GetAllEmployeesAsync";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Запрос всех сотрудников");

                var response = await _client.GetAsync("manager/employees");
                var retryCount = 0;

                while (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Ошибка авторизации. Повторная авторизация...");
                    await LoginAsync();
                    retryCount++;
                    response = await _client.GetAsync("manager/employees");

                    if (retryCount > 1)
                        throw new Exception("Ошибка обновления токена при поиске сотрудников");
                }

                var body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Ошибка получения списка сотрудников");
                    var doc = JsonDocument.Parse(body);
                    return new DataResponse<List<ExternalEmployeeDto>>(false, doc.RootElement.GetProperty("message").GetString() ?? UNKNOWN_ERROR);
                }

                var employees = JsonSerializer.Deserialize<List<ExternalEmployeeDto>>(body, _jsonOptions);
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Список сотрудников успешно получен");
                return new DataResponse<List<ExternalEmployeeDto>>(true, "Список сотрудников получен", data: employees);
            }
            catch (JsonException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка парсинга JSON", ex.Message);
                return new DataResponse<List<ExternalEmployeeDto>>(false, "Ошибка парсинга JSON");
            }
            catch (HttpRequestException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка сети", ex.Message);
                return new DataResponse<List<ExternalEmployeeDto>>(false, "Ошибка сети");
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Необработанное исключение", ex.Message);
                return new DataResponse<List<ExternalEmployeeDto>>(false, "Внутренняя ошибка сервера");
            }
        }

        public async Task<DataResponse<SearchResponse<ExternalEmployeeDto>>> SearchEmployeesAsync(ExternalSearchRequest options)
        {
            var METHOD_NAME = "SearchEmployeesAsync";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Поиск сотрудников");

                var response = await _client.PostAsJsonAsync("manager/employees/search", options);
                var retryCount = 0;

                while (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    await LoginAsync();
                    retryCount++;
                    response = await _client.PostAsJsonAsync("manager/employees/search", options);

                    if (retryCount > 1)
                        throw new Exception("Ошибка обновления токена при поиске сотрудников");
                }

                var body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Ошибка поиска сотрудников");
                    var doc = JsonDocument.Parse(body);
                    return new DataResponse<SearchResponse<ExternalEmployeeDto>>(false, doc.RootElement.GetProperty("message").GetString() ?? UNKNOWN_ERROR);
                }

                var result = JsonSerializer.Deserialize<SearchResponse<ExternalEmployeeDto>>(body, _jsonOptions);
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Поиск сотрудников выполнен успешно");
                return new DataResponse<SearchResponse<ExternalEmployeeDto>>(true, "Поиск сотрудников выполнен успешно", data: result);
            }
            catch (JsonException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка парсинга JSON", ex.Message);
                return new DataResponse<SearchResponse<ExternalEmployeeDto>>(false, "Ошибка парсинга JSON");
            }
            catch (HttpRequestException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка сети", ex.Message);
                return new DataResponse<SearchResponse<ExternalEmployeeDto>>(false, "Ошибка сети");
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Необработанное исключение", ex.Message);
                return new DataResponse<SearchResponse<ExternalEmployeeDto>>(false, "Внутренняя ошибка сервера");
            }
        }
    }
}
