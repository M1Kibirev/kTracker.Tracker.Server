using kTracker.Tracker.Server.Data;
using kTracker.Tracker.Server.Interfaces;
using kTracker.Tracker.Server.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading.Tasks;

namespace kTracker.Tracker.Server.Services
{
    public class StorageService(IConfiguration configuration, IDataProtectionProvider dataProtectionProvider,
        IDbContextFactory<AppDbContext> dbContextFactory) : IStorageService
    {
        private const string CLASS_NAME = "StorageService";

        private readonly IConfiguration _configuration = configuration;
        private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector("kTracker.StorageProtector");

        private const string USERNAME_KEY = "username_key";
        private const string PASSWORD_KEY = "password_key";

        public async Task LoadCredentials()
        {
            var username = _configuration["CredentialData:Username"];
            var password = _configuration["CredentialData:Password"];

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                throw new InvalidOperationException("Учётные данные не найдены в appsettings.json.");

            var storageUsername = await GetAsync(USERNAME_KEY) ?? string.Empty;
            if (storageUsername != username)
                await SetAsync(USERNAME_KEY, username);

            var storagePassword = await GetAsync(PASSWORD_KEY) ?? string.Empty;
            if (storagePassword != password)
                await SetAsync(PASSWORD_KEY, password);
        }

        public async Task<string?> GetAsync(string key)
        {
            var METHOD_NAME = "GetAsync";
            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Попытка возврата по ключу {key}");

                await using var db = await dbContextFactory.CreateDbContextAsync();
                var entry = await db.Credentials.FirstOrDefaultAsync(c => c.Key == key);

                if (entry == null)
                {
                    LoggerManager.Error(CLASS_NAME, METHOD_NAME, $"Ключ {key} не найден");
                    return null;
                }

                var decrypted = _protector.Unprotect(entry.Value);
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Успешный возврат по ключу {key}");
                return decrypted;
            }
            catch
            {
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, $"Ошибка возврата по ключу {key}");
                return null;
            }
        }

        public async Task<bool> SetAsync(string key, string value)
        {
            var METHOD_NAME = "SetAsync";
            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Попытка сохранения {value}");

                await using var db = await dbContextFactory.CreateDbContextAsync();
                var encrypted = _protector.Protect(value);

                var existing = await db.Credentials.FirstOrDefaultAsync(c => c.Key == key);
                if (existing != null)
                {
                    existing.Value = encrypted;
                    db.Credentials.Update(existing);
                }
                else
                {
                    db.Credentials.Add(new CredentialModel
                    {
                        Key = key,
                        Value = encrypted
                    });
                }

                await db.SaveChangesAsync();
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Значение сохранено");
                return true;
            }
            catch
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Ошибка сохранения значения {value}");
                return false;
            }
        }

        public async Task<bool> RemoveAsync(string key)
        {
            var METHOD_NAME = "RemoveAsync";
            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Попытка удаления по ключу {key}");

                await using var db = await dbContextFactory.CreateDbContextAsync();
                var entry = await db.Credentials.FirstOrDefaultAsync(c => c.Key == key);

                if (entry != null)
                {
                    db.Credentials.Remove(entry);
                    await db.SaveChangesAsync();
                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Значение удалено");
                    return true;
                }

                return false;
            }
            catch
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Ошибка удаления по ключу {key}");
                return false;
            }
        }
    }

}
