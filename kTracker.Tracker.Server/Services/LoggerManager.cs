using Serilog;
using Serilog.Events;

namespace kTracker.Tracker.Server.Services
{
    /// <summary>
    /// Предоставляет статические методы для логирования.
    /// </summary>
    public static class LoggerManager
    {
        public static void ConfigureLogger()
        {
            var loggerConfiguration = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                .MinimumLevel.Override("System.Net.Http.HttpClient", LogEventLevel.Warning) // Добавьте эту строку
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", "kTracker");

            loggerConfiguration
                .WriteTo.Async(a => a.File(
                    path: "Logs/log-.txt",
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
                ))
                .WriteTo.Async(a => a.Console());

            Log.Logger = loggerConfiguration.CreateLogger();
        }

        public static void Information(string className, string methodName, string message)
        {
            Log.Information("| {0,-25} | {1,-40} | {2}", className, methodName, message);
        }

        public static void Warning(string className, string methodName, string message)
        {
            Log.Warning("| {0,-25} | {1,-40} | {2}", className, methodName, message);
        }

        public static void Error(string className, string methodName, string message)
        {
            Log.Error("| {0,-25} | {1,-40} | {2}", className, methodName, message);
        }

        public static void Information(string className, string message)
        {
            Log.Information("| {0,-25} | {1,-40} |", className, message);
        }

        public static void Warning(string className, string message)
        {
            Log.Warning("| {0,-25} | {1,-40} |", className, message);
        }

        public static void Error(string className, string message)
        {
            Log.Error("| {0,-25} | {1,-40} |", className, message);
        }

        public static void ExtendedError(string className, string methodName, string message, string errorMessage)
        {
            Log.Error("| {0,-25} | {1,-40} | {2}", className, methodName, message);
            Log.Error("| {0,-25} | {1,-40} | {2}", className, methodName, errorMessage);
        }

        public static void CloseAndFlush()
        {
            Log.CloseAndFlush();
        }
    }
}
