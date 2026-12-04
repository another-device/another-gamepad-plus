using System.IO;
using System.Windows;
using AnotherGamepadPlus.Helpers;
using Wpf.Ui.Appearance;

namespace AnotherGamepadPlus
{
    public partial class App : System.Windows.Application
    {
        // system / light / dark
        public static string ThemeSetting { get; private set; } = "system";

        protected override void OnStartup(StartupEventArgs e)
        {
            // Load the language before StartupUri creates the main window
            LocalizationManager.Instance.Initialize();

            base.OnStartup(e);

            // Apply the saved theme (follows the Windows theme by default)
            ApplyTheme(LoadThemeSetting());
        }

        public static void ApplyTheme(string setting)
        {
            switch (setting)
            {
                case "light":
                    ThemeSetting = "light";
                    ApplicationThemeManager.Apply(ApplicationTheme.Light);
                    break;
                case "dark":
                    ThemeSetting = "dark";
                    ApplicationThemeManager.Apply(ApplicationTheme.Dark);
                    break;
                default:
                    ThemeSetting = "system";
                    ApplicationThemeManager.ApplySystemTheme();
                    break;
            }

            try
            {
                string path = GetThemeFilePath();
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, ThemeSetting);
            }
            catch
            {
                // Ignore save failures, the theme still applies for this session
            }
        }

        private static string LoadThemeSetting()
        {
            try
            {
                string path = GetThemeFilePath();
                if (File.Exists(path))
                {
                    string value = File.ReadAllText(path).Trim().ToLowerInvariant();
                    if (value == "light" || value == "dark")
                    {
                        return value;
                    }
                }
            }
            catch
            {
                // Fall back to the system theme
            }

            return "system";
        }

        private static string GetThemeFilePath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AnotherGamepadPlus",
                "theme.txt");
        }
    }
}
