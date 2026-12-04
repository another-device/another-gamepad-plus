using System.Windows;
using Wpf.Ui.Appearance;

namespace AnotherGamepadPlus
{
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Follow the Windows light / dark theme
            ApplicationThemeManager.ApplySystemTheme();
        }
    }
}
