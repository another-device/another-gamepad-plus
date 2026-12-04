using System.Windows;
using AnotherGamepadPlus.Helpers;
using Wpf.Ui.Appearance;

namespace AnotherGamepadPlus
{
    public partial class App : System.Windows.Application
    {
        // system / light / dark
        public static string ThemeSetting => SettingService.Instance.Current.Theme;

        protected override void OnStartup(StartupEventArgs e)
        {
            // Load the language before StartupUri creates the main window
            LocalizationManager.Instance.Initialize();

            base.OnStartup(e);

            ApplyTheme(ThemeSetting);
        }

        public static void ApplyTheme(string setting)
        {
            switch (setting)
            {
                case "light":
                    ApplicationThemeManager.Apply(ApplicationTheme.Light);
                    break;
                case "dark":
                    ApplicationThemeManager.Apply(ApplicationTheme.Dark);
                    break;
                default:
                    setting = "system";
                    ApplicationThemeManager.ApplySystemTheme();
                    break;
            }

            SettingService.Instance.Current.Theme = setting;
            SettingService.Instance.Save();
        }
    }
}
