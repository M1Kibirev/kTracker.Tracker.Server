using Serilog;
using kTracker.Tracker.Server.Services;
using kTracker.Tracker.Server.Data;
using Microsoft.EntityFrameworkCore;
using kTracker.Tracker.Server.Interfaces;

namespace kTracker.Tracker.Server
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Настройка логирования
            LoggerManager.ConfigureLogger();
            builder.Host.UseSerilog();

            LoggerManager.Information("Program.cs", "Инициализация: LoggerService");

            // Настройка базы данных
            builder.Services.AddDbContextFactory<AppDbContext>(options =>
                options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
                    npgslOptions =>
                    {
                        npgslOptions.EnableRetryOnFailure();
                        npgslOptions.UseNetTopologySuite();
                    }));

            LoggerManager.Information("Program.cs", "Инициализация: PostgreSql");


            // Настройки сервисов
            builder.Services.AddDataProtection();
            builder.Services.AddSingleton<IStorageService, StorageService>();

            LoggerManager.Information("Program.cs", "Инициализация: StorageService");

            builder.Services.AddHttpClient<IApiService, ApiService>(client =>
            {
                client.BaseAddress = new Uri("https://localhost:7294/api/");
            })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback
                    = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            });

            LoggerManager.Information("Program.cs", "Инициализация: ApiService");

            builder.Services.AddHostedService<TrackingService>();
            builder.Services.AddScoped<ITrackingService, TrackingService>();

            LoggerManager.Information("Program.cs", "Инициализация: TrackingService");

            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();

            app.Run();
        }
    }
}
