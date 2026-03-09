using System.IO;
using Newtonsoft.Json;
using XtremePlayer.Models;

namespace XtremePlayer.Services
{
    public class SettingsService
    {
        private static readonly string AppDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "XtremePlayer");

        private static readonly string SettingsFile = Path.Combine(AppDataFolder, "settings.json");

        private AppSettings _settings = new();

        public AppSettings Settings => _settings;

        public SettingsService()
        {
            Load();
        }

        public void Load()
        {
            try
            {
                if (!Directory.Exists(AppDataFolder))
                    Directory.CreateDirectory(AppDataFolder);

                if (File.Exists(SettingsFile))
                {
                    var json = File.ReadAllText(SettingsFile);
                    _settings = JsonConvert.DeserializeObject<AppSettings>(json) ?? new AppSettings();
                }
            }
            catch
            {
                _settings = new AppSettings();
            }
        }

        public void Save()
        {
            try
            {
                if (!Directory.Exists(AppDataFolder))
                    Directory.CreateDirectory(AppDataFolder);

                var json = JsonConvert.SerializeObject(_settings, Formatting.Indented);
                File.WriteAllText(SettingsFile, json);
            }
            catch
            {
                // Silently fail - settings are not critical
            }
        }

        public void AddAccount(UserAccount account)
        {
            _settings.Accounts.Add(account);
            Save();
        }

        public void RemoveAccount(string accountId)
        {
            _settings.Accounts.RemoveAll(a => a.Id == accountId);
            _settings.Favorites.RemoveAll(f => f.AccountId == accountId);
            if (_settings.SelectedAccountId == accountId)
                _settings.SelectedAccountId = string.Empty;
            Save();
        }

        public UserAccount? GetSelectedAccount()
        {
            return _settings.Accounts.Find(a => a.Id == _settings.SelectedAccountId);
        }

        public void SelectAccount(string accountId)
        {
            _settings.SelectedAccountId = accountId;
            Save();
        }

        // Favorites
        public void AddFavorite(string accountId, int streamId, string name, string icon, string type)
        {
            if (_settings.Favorites.Any(f => f.AccountId == accountId && f.StreamId == streamId && f.Type == type))
                return;

            _settings.Favorites.Add(new FavoriteItem
            {
                AccountId = accountId,
                StreamId = streamId,
                Name = name,
                StreamIcon = icon,
                Type = type
            });
            Save();
        }

        public void RemoveFavorite(string accountId, int streamId, string type)
        {
            _settings.Favorites.RemoveAll(f => f.AccountId == accountId && f.StreamId == streamId && f.Type == type);
            Save();
        }

        public bool IsFavorite(string accountId, int streamId, string type)
        {
            return _settings.Favorites.Any(f => f.AccountId == accountId && f.StreamId == streamId && f.Type == type);
        }

        public List<FavoriteItem> GetFavorites(string accountId, string? type = null)
        {
            var favs = _settings.Favorites.Where(f => f.AccountId == accountId);
            if (type != null)
                favs = favs.Where(f => f.Type == type);
            return favs.OrderByDescending(f => f.AddedAt).ToList();
        }
    }
}
