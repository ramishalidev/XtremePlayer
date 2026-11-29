using System.Diagnostics;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using XtremePlayer.Models;

namespace XtremePlayer.Services
{
    public class SettingsService
    {
        private static readonly string AppDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "XtremePlayer");

        private static readonly string SettingsFile = Path.Combine(AppDataFolder, "settings.json");
        private static readonly string LogFile = Path.Combine(AppDataFolder, "app.log");

        private AppSettings _settings = new();

        public AppSettings Settings => _settings;

        public SettingsService()
        {
            Load();
        }

        public static void LogError(string context, Exception ex)
        {
            try
            {
                if (!Directory.Exists(AppDataFolder))
                    Directory.CreateDirectory(AppDataFolder);

                var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {context}: {ex}\n";
                File.AppendAllText(LogFile, line);
            }
            catch
            {
                Debug.WriteLine($"{context}: {ex}");
            }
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
                    foreach (var account in _settings.Accounts)
                    {
                        account.Credentials.Password = DpapiHelper.Unprotect(account.Credentials.Password);
                    }
                }
            }
            catch (Exception ex)
            {
                LogError("SettingsService.Load", ex);
                _settings = new AppSettings();
            }
        }

        public void Save()
        {
            try
            {
                if (!Directory.Exists(AppDataFolder))
                    Directory.CreateDirectory(AppDataFolder);

                var root = JObject.FromObject(_settings);
                if (root["Accounts"] is JArray accounts)
                {
                    foreach (var acc in accounts.OfType<JObject>())
                    {
                        if (acc["Credentials"] is JObject creds && creds["Password"] is JValue pwdVal)
                        {
                            var plain = pwdVal.Value<string>() ?? string.Empty;
                            creds["Password"] = DpapiHelper.Protect(plain);
                        }
                    }
                }

                var tempFile = SettingsFile + ".tmp";
                File.WriteAllText(tempFile, root.ToString(Formatting.Indented));
                File.Move(tempFile, SettingsFile, overwrite: true);
            }
            catch (Exception ex)
            {
                LogError("SettingsService.Save", ex);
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
