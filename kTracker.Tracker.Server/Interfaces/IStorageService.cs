using System.Text;
using kTracker.Tracker.Server.Services;
using Xamarin.Essentials;

namespace kTracker.Tracker.Server.Interfaces
{
    public interface IStorageService
    {
        public Task LoadCredentials();
        public Task<string?> GetAsync(string key);
        public Task<bool> SetAsync(string key, string value);
        public Task<bool> RemoveAsync(string key);
    }
}
