using System.IO;
using System.Text.Json;

namespace AnotherGamepadPlus.Helpers
{
    /// <summary>
    /// Single source of truth for persistent settings.
    /// Stored as %APPDATA%\AnotherGamepadPlus\settings.json.
    /// </summary>
    public class SettingService
    {
        public static SettingService Instance { get; } = new SettingService();

        private readonly string _configPath;
        private readonly Settings _settings;

        private SettingService()
        {
            string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string settingsFolder = Path.Combine(appDataPath, "AnotherGamepadPlus", "Settings");
            Directory.CreateDirectory(settingsFolder);

            _configPath = Path.Combine(settingsFolder, "settings.json");
            _settings = LoadFromDisk();
        }

        public Settings Current => _settings;

        /// <summary>Folder that contains settings.json.</summary>
        public string SettingsDirectory => Path.GetDirectoryName(_configPath)!;

        public Settings LoadSettings() => _settings;

        public void SaveSettings(Settings settings)
        {
            // Callers may pass their own instance; keep the shared one in sync
            if (!ReferenceEquals(settings, _settings))
            {
                _settings.DeadZone = settings.DeadZone;
                _settings.Sensitivity = settings.Sensitivity;
                _settings.Theme = settings.Theme;
                _settings.Language = settings.Language;
                _settings.ProfileName = settings.ProfileName;
            }

            Save();
        }

        public void Save()
        {
            try
            {
                _settings.DeadZone = Math.Clamp(_settings.DeadZone, 0.0f, 0.5f);
                _settings.Sensitivity = Math.Clamp(_settings.Sensitivity, 1.0f, 30.0f);

                string json = JsonSerializer.Serialize(_settings, new JsonSerializerOptions
                {
                    WriteIndented = true
                });

                File.WriteAllText(_configPath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Save Settings Failed: {ex.Message}");
            }
        }

        private Settings LoadFromDisk()
        {
            try
            {
                if (File.Exists(_configPath))
                {
                    string json = File.ReadAllText(_configPath);
                    Settings loaded = JsonSerializer.Deserialize<Settings>(json);
                    if (loaded != null) return loaded;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Load Settings Failed: {ex.Message}");
            }

            return new Settings();
        }
    }

    public class Settings
    {
        public float DeadZone { get; set; } = 0.1f;
        public float Sensitivity { get; set; } = 10.0f;

        // "system" / "light" / "dark"
        public string Theme { get; set; } = "system";

        // Empty means "follow the system UI language"
        public string Language { get; set; } = "";

        // "Default" or a .lua file name inside the Profiles folder
        public string ProfileName { get; set; } = "Default";
    }
}
