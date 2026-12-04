using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows.Data;
using System.Windows.Markup;
using Binding = System.Windows.Data.Binding;

namespace AnotherGamepadPlus.Helpers
{
    /// <summary>
    /// Lightweight JSON based localization shared by XAML and WinForms code.
    /// Language files live in the "Localization" folder next to the executable.
    /// </summary>
    public sealed class LocalizationManager : INotifyPropertyChanged
    {
        private const string FallbackCulture = "en";

        public static LocalizationManager Instance { get; } = new LocalizationManager();

        private readonly string _localizationDir;
        private readonly string _preferencePath;

        private Dictionary<string, string> _strings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> _fallback = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private List<LanguageInfo> _languages = new List<LanguageInfo>();

        private LocalizationManager()
        {
            _localizationDir = Path.Combine(AppContext.BaseDirectory, "Localization");

            string appFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AnotherGamepadPlus");
            Directory.CreateDirectory(appFolder);
            _preferencePath = Path.Combine(appFolder, "language.json");
        }

        /// <summary>Raised with "Item[]" so WPF indexer bindings refresh.</summary>
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>Raised after the language actually changed (menus, status labels, ...).</summary>
        public event EventHandler LanguageChanged;

        public string Culture { get; private set; } = FallbackCulture;

        public IReadOnlyList<LanguageInfo> Languages => _languages;

        public string this[string key]
        {
            get
            {
                if (_strings.TryGetValue(key, out string value)) return value;
                if (_fallback.TryGetValue(key, out string fallback)) return fallback;
                return key;
            }
        }

        public string Get(string key) => this[key];

        public string Format(string key, params object[] args) => string.Format(this[key], args);

        /// <summary>Call once at startup, before any window is created.</summary>
        public void Initialize()
        {
            LoadLanguageList();
            _fallback = LoadStrings(FallbackCulture);

            string desired = LoadPreference();
            if (string.IsNullOrEmpty(desired))
            {
                desired = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh"
                    ? "zh-CN"
                    : FallbackCulture;
            }

            if (!File.Exists(GetFilePath(desired)))
            {
                desired = FallbackCulture;
            }

            Apply(desired, persist: false);
        }

        public void SetLanguage(string cultureName)
        {
            if (string.Equals(cultureName, Culture, StringComparison.OrdinalIgnoreCase)) return;
            Apply(cultureName, persist: true);
        }

        private void Apply(string cultureName, bool persist)
        {
            _strings = LoadStrings(cultureName);
            Culture = cultureName;

            if (persist)
            {
                SavePreference(cultureName);
            }

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(Binding.IndexerName));
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }

        private void LoadLanguageList()
        {
            _languages = new List<LanguageInfo>();
            if (!Directory.Exists(_localizationDir)) return;

            foreach (string file in Directory.GetFiles(_localizationDir, "*.json"))
            {
                string culture = Path.GetFileNameWithoutExtension(file);
                string displayName = culture;

                try
                {
                    using JsonDocument document = JsonDocument.Parse(File.ReadAllText(file));
                    if (document.RootElement.TryGetProperty("_name", out JsonElement name))
                    {
                        displayName = name.GetString() ?? culture;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Read locale name '{culture}' failed: {ex.Message}");
                }

                _languages.Add(new LanguageInfo(culture, displayName));
            }

            _languages.Sort((a, b) =>
            {
                bool aFallback = a.Culture.Equals(FallbackCulture, StringComparison.OrdinalIgnoreCase);
                bool bFallback = b.Culture.Equals(FallbackCulture, StringComparison.OrdinalIgnoreCase);
                if (aFallback != bFallback) return aFallback ? -1 : 1;
                return string.Compare(a.Culture, b.Culture, StringComparison.OrdinalIgnoreCase);
            });
        }

        private Dictionary<string, string> LoadStrings(string culture)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string path = GetFilePath(culture);
            if (!File.Exists(path)) return result;

            try
            {
                var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path));
                if (parsed != null)
                {
                    foreach (var pair in parsed)
                    {
                        // Keys starting with "_" are metadata (for example "_name")
                        if (!pair.Key.StartsWith("_")) result[pair.Key] = pair.Value;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Load locale '{culture}' failed: {ex.Message}");
            }

            return result;
        }

        private string GetFilePath(string culture) => Path.Combine(_localizationDir, culture + ".json");

        private string LoadPreference()
        {
            try
            {
                if (!File.Exists(_preferencePath)) return null;

                using JsonDocument document = JsonDocument.Parse(File.ReadAllText(_preferencePath));
                return document.RootElement.TryGetProperty("language", out JsonElement language)
                    ? language.GetString()
                    : null;
            }
            catch
            {
                return null;
            }
        }

        private void SavePreference(string culture)
        {
            try
            {
                File.WriteAllText(_preferencePath, JsonSerializer.Serialize(new { language = culture }));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Save language preference failed: {ex.Message}");
            }
        }

        public sealed class LanguageInfo
        {
            public LanguageInfo(string culture, string displayName)
            {
                Culture = culture;
                DisplayName = displayName;
            }

            public string Culture { get; }
            public string DisplayName { get; }
        }
    }

    /// <summary>
    /// XAML markup extension: {loc:Loc key}. Returns a binding so text refreshes
    /// automatically when the language changes.
    /// </summary>
    [MarkupExtensionReturnType(typeof(object))]
    public sealed class LocExtension : MarkupExtension
    {
        public LocExtension()
        {
        }

        public LocExtension(string key)
        {
            Key = key;
        }

        public string Key { get; set; } = string.Empty;

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var binding = new Binding($"[{Key}]")
            {
                Source = LocalizationManager.Instance,
                Mode = BindingMode.OneWay
            };

            return binding.ProvideValue(serviceProvider);
        }
    }
}
