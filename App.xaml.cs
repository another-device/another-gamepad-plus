using System.Windows;
using AnotherGamepadPlus.Helpers;
using Wpf.Ui.Appearance;

namespace AnotherGamepadPlus
{
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // Load the language before StartupUri creates the main window
            LocalizationManager.Instance.Initialize();

            base.OnStartup(e);

            // Follow the Windows light / dark theme
            ApplicationThemeManager.ApplySystemTheme();
        }
    }
}
