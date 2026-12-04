using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using AnotherGamepadPlus.Helpers;
using AnotherGamepadPlus.Services;

namespace AnotherGamepadPlus.Views
{
    public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
    {
        private bool isPaused = false;
        private bool isConnected = false;
        private bool backPressedTime = false;
        private bool startPressedTime = false;

        // 输入监视：按固定顺序展示当前按下的按键
        private static readonly string[] ButtonDisplayOrder =
        {
            "A", "B", "X", "Y", "LB", "RB", "L3", "R3", "Back", "Start", "↑", "↓", "←", "→", "LT", "RT"
        };
        private readonly HashSet<string> _pressedButtons = new HashSet<string>();
        private readonly ObservableCollection<string> _pressedButtonList = new ObservableCollection<string>();

        private readonly ControllerService _controllerService;
        private readonly MouseService _mouseService;
        private readonly KeyboardService _keyboardService;
        private readonly ScreenService _screenService;
        private readonly DispatcherTimer _mousePositionTimer;
        private readonly LuaScriptService _luaService;

        private readonly NotifyIcon _notifyIcon;

        // 避免程序化刷新设置页时触发 SelectionChanged 逻辑
        private bool _isRefreshingSettings;

        // 窗口是否通过托盘菜单隐藏（区别于普通最小化）
        private bool _isHiddenToTray;

        private static string GetAppVersion()
        {
            var assembly = System.Reflection.Assembly.GetExecutingAssembly();
            var informational = assembly
                .GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>()?
                .InformationalVersion;

            if (string.IsNullOrWhiteSpace(informational))
            {
                return assembly.GetName().Version?.ToString(3) ?? "0.0.0";
            }

            // 去掉 +commit 之类的构建元数据
            int metadataIndex = informational.IndexOf('+');
            return metadataIndex >= 0 ? informational[..metadataIndex] : informational;
        }

        public MainWindow()
        {
            InitializeComponent();

            // 标题栏版本徽章（来源于 csproj 的 <Version>）
            VersionLabel.Text = $"v{GetAppVersion()}";
            AboutVersionLabel.Text = $"v{GetAppVersion()}";

            // 初始化托盘图标
            _notifyIcon = new NotifyIcon
            {
                // 设置图标（需要添加一个图标文件到项目中，并设置为"资源"）
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location),

                // 设置托盘图标显示的文本
                Text = "AGP",

                // 允许显示托盘图标
                Visible = true
            };

            // 初始化服务
            _screenService = new ScreenService();
            _mouseService = new MouseService(_screenService);
            _keyboardService = new KeyboardService();
            _controllerService = new ControllerService();
            _luaService = new LuaScriptService(_mouseService, _keyboardService, _controllerService);

            // 托盘菜单依赖 _luaService，因此放在服务初始化之后
            InitializeNotifyIcon();

            // 初始化定时器用于更新鼠标位置显示
            _mousePositionTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(100)
            };
            _mousePositionTimer.Tick += MousePositionTimer_Tick;
            _mousePositionTimer.Start();

            // 注册事件处理
            RegisterEventHandlers();
            CenterStickDots();
            PressedButtonsControl.ItemsSource = _pressedButtonList;

            // 开始监控手柄
            _controllerService.StartMonitoring();

            // 绑定设置到UI控件
            BindSettingsToControls();
            RefreshSettingsPage();
        }

        private void UpdateStickDot(System.Windows.Shapes.Ellipse dot, float x, float y)
        {
            const double center = 10; // (26 - 6) / 2
            const double travel = 10;

            x = Math.Clamp(x, -1f, 1f);
            y = Math.Clamp(y, -1f, 1f);

            System.Windows.Controls.Canvas.SetLeft(dot, center + x * travel);
            System.Windows.Controls.Canvas.SetTop(dot, center - y * travel);
        }

        private void CenterStickDots()
        {
            UpdateStickDot(LeftStickDot, 0f, 0f);
            UpdateStickDot(RightStickDot, 0f, 0f);
        }

        private void RefreshPressedButtons()
        {
            _pressedButtonList.Clear();
            foreach (string name in ButtonDisplayOrder.Where(_pressedButtons.Contains))
            {
                _pressedButtonList.Add(name);
            }

            bool hasInput = _pressedButtonList.Count > 0;
            PressedButtonsControl.Visibility = hasInput ? Visibility.Visible : Visibility.Collapsed;
            NoInputLabel.Visibility = hasInput ? Visibility.Collapsed : Visibility.Visible;
        }

        private void BindSettingsToControls()
        {
            // 假设你有这些TrackBar控件
            DeadZoneSlider.Value = _mouseService.DeadZone;
            SensitivitySlider.Value = _mouseService.Sensitivity;

            // 显示当前值的标签
            DeadZoneValueLabel.Text = _mouseService.DeadZone.ToString("0.0");
            SensitivityValueLabel.Text = _mouseService.Sensitivity.ToString("0");
        }

        private System.Windows.Media.Brush GetThemeBrush(string resourceKey, System.Windows.Media.Brush fallback)
        {
            return TryFindResource(resourceKey) as System.Windows.Media.Brush ?? fallback;
        }

        private void ShowBalloonTip(string message)
        {
            _notifyIcon.ShowBalloonTip(0, "AGP", message, ToolTipIcon.None);
        }

        private void InitializeNotifyIcon()
        {
            // 关联右键菜单
            _notifyIcon.ContextMenuStrip = BuildContextMenu();

            // 双击托盘图标显示窗口
            _notifyIcon.DoubleClick += NotifyIcon_DoubleClick;

            // 设置窗口状态变化时的处理
            this.StateChanged += MainWindow_StateChanged;

            // 语言切换后重建菜单并刷新状态文本（延后执行，避免在菜单项点击过程中销毁菜单）
            LocalizationManager.Instance.LanguageChanged += (sender, e) =>
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    _notifyIcon.ContextMenuStrip?.Dispose();
                    _notifyIcon.ContextMenuStrip = BuildContextMenu();
                    RefreshLocalizedTexts();
                }));
            };
        }

        private ContextMenuStrip BuildContextMenu()
        {
            var loc = LocalizationManager.Instance;
            var contextMenu = new ContextMenuStrip();

            // 添加"显示/隐藏"菜单项
            var showItem = new ToolStripMenuItem();
            showItem.Click += ShowItem_Click;
            contextMenu.Items.Add(showItem);

            // 添加"暂停/继续"菜单项
            var pauseItem = new ToolStripMenuItem();
            pauseItem.Click += PauseItem_Click;
            contextMenu.Items.Add(pauseItem);

            // 方案子菜单（每次打开菜单时重新扫描脚本目录）
            var profilesMenu = new ToolStripMenuItem(loc.Get("menuProfiles"));
            contextMenu.Items.Add(profilesMenu);
            PopulateProfilesMenu(profilesMenu);

            // 每次打开菜单时刷新所有状态相关文案
            contextMenu.Opening += (sender, e) =>
            {
                PopulateProfilesMenu(profilesMenu);
                UpdateDynamicMenuText(showItem, pauseItem);
            };
            UpdateDynamicMenuText(showItem, pauseItem);

            // 添加语言子菜单
            var languageMenu = new ToolStripMenuItem(loc.Get("menuLanguage"));
            foreach (var language in loc.Languages)
            {
                string culture = language.Culture;
                var languageItem = new ToolStripMenuItem(language.DisplayName)
                {
                    Checked = string.Equals(culture, loc.Culture, StringComparison.OrdinalIgnoreCase)
                };
                languageItem.Click += (object sender, EventArgs e) => LocalizationManager.Instance.SetLanguage(culture);
                languageMenu.DropDownItems.Add(languageItem);
            }
            contextMenu.Items.Add(languageMenu);

            // 添加主题子菜单
            var themeMenu = new ToolStripMenuItem(loc.Get("menuTheme"));
            var themeOptions = new (string Value, string Key)[]
            {
                ("system", "themeSystem"),
                ("light", "themeLight"),
                ("dark", "themeDark")
            };
            foreach (var option in themeOptions)
            {
                string value = option.Value;
                var themeItem = new ToolStripMenuItem(loc.Get(option.Key))
                {
                    Checked = string.Equals(App.ThemeSetting, value, StringComparison.OrdinalIgnoreCase)
                };
                themeItem.Click += (object sender, EventArgs e) =>
                {
                    App.ApplyTheme(value);

                    // 延后重建菜单，避免在菜单项点击过程中销毁菜单
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _notifyIcon.ContextMenuStrip?.Dispose();
                        _notifyIcon.ContextMenuStrip = BuildContextMenu();
                    }));
                };
                themeMenu.DropDownItems.Add(themeItem);
            }
            contextMenu.Items.Add(themeMenu);

            // 添加"退出"菜单项
            var exitItem = new ToolStripMenuItem(loc.Get("menuExit"));
            exitItem.Click += ExitItem_Click;
            contextMenu.Items.Add(exitItem);

            return contextMenu;
        }

        private void UpdateDynamicMenuText(ToolStripMenuItem showItem, ToolStripMenuItem pauseItem)
        {
            var loc = LocalizationManager.Instance;

            showItem.Text = loc.Get(_isHiddenToTray ? "menuShowWindow" : "menuHideToTray");
            pauseItem.Text = loc.Get(isPaused ? "menuResume" : "menuPause");
        }

        private void PopulateProfilesMenu(ToolStripMenuItem profilesMenu)
        {
            var loc = LocalizationManager.Instance;

            // 重新扫描，支持运行中新增/删除 .lua 文件
            _luaService.RefreshProfiles();

            profilesMenu.DropDownItems.Clear();

            var defaultItem = new ToolStripMenuItem(loc.Get("profilesDefault"))
            {
                Checked = string.Equals(_luaService.ProfileName, "Default", StringComparison.OrdinalIgnoreCase)
            };
            defaultItem.Click += (object sender, EventArgs e) => SelectProfile("Default");
            profilesMenu.DropDownItems.Add(defaultItem);

            foreach (string profilePath in _luaService.ProfileFiles)
            {
                string profileName = Path.GetFileNameWithoutExtension(profilePath);
                var profileItem = new ToolStripMenuItem(profileName)
                {
                    Checked = string.Equals(_luaService.ProfileName, profileName, StringComparison.OrdinalIgnoreCase)
                };
                profileItem.Click += (object sender, EventArgs e) => SelectProfile(profileName);
                profilesMenu.DropDownItems.Add(profileItem);
            }

            profilesMenu.DropDownItems.Add(new ToolStripSeparator());

            var openFolderItem = new ToolStripMenuItem(loc.Get("profilesOpenFolder"));
            openFolderItem.Click += (object sender, EventArgs e) => OpenProfilesFolder();
            profilesMenu.DropDownItems.Add(openFolderItem);
        }

        private void SelectProfile(string profileName)
        {
            var loc = LocalizationManager.Instance;

            if (_luaService.SelectProfile(profileName))
            {
                ShowBalloonTip(loc.Format("balloonProfileLoaded", _luaService.ProfileName));
            }
            else
            {
                ShowBalloonTip(loc.Format("balloonProfileFailed", profileName));
            }
        }

        private void OpenProfilesFolder()
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = _luaService.ProfilesDirectory,
                UseShellExecute = true
            });
        }

        private void RefreshLocalizedTexts()
        {
            var loc = LocalizationManager.Instance;
            ControllerStatusLabel.Text = loc.Get(isConnected ? "statusConnected" : "statusUnconnected");
            PausedStatusLabel.Text = loc.Get(isPaused ? "statusPaused" : "statusRunning");

            // 方案下拉框里 "Defaults" 的显示名需要跟随语言刷新
            RefreshSettingsPage();
        }

        private enum AppPage
        {
            Home,
            Settings,
            About
        }

        private void NavHome_Click(object sender, RoutedEventArgs e)
        {
            ShowPage(AppPage.Home);
        }

        private void NavSettings_Click(object sender, RoutedEventArgs e)
        {
            ShowPage(AppPage.Settings);
        }

        private void NavAbout_Click(object sender, RoutedEventArgs e)
        {
            ShowPage(AppPage.About);
        }

        private void ShowPage(AppPage page)
        {
            if (page == AppPage.Settings)
            {
                RefreshSettingsPage();
            }

            MainPage.Visibility = page == AppPage.Home ? Visibility.Visible : Visibility.Collapsed;
            SettingsPage.Visibility = page == AppPage.Settings ? Visibility.Visible : Visibility.Collapsed;
            AboutPage.Visibility = page == AppPage.About ? Visibility.Visible : Visibility.Collapsed;

            NavHomeButton.Appearance = page == AppPage.Home
                ? Wpf.Ui.Controls.ControlAppearance.Secondary
                : Wpf.Ui.Controls.ControlAppearance.Transparent;
            NavSettingsButton.Appearance = page == AppPage.Settings
                ? Wpf.Ui.Controls.ControlAppearance.Secondary
                : Wpf.Ui.Controls.ControlAppearance.Transparent;
            NavAboutButton.Appearance = page == AppPage.About
                ? Wpf.Ui.Controls.ControlAppearance.Secondary
                : Wpf.Ui.Controls.ControlAppearance.Transparent;

            MainScrollViewer.ScrollToTop();
        }

        private void RefreshSettingsPage()
        {
            if (ThemeComboBox == null || LanguageComboBox == null || ProfileComboBox == null) return;

            _isRefreshingSettings = true;
            try
            {
                ThemeComboBox.SelectedIndex = App.ThemeSetting switch
                {
                    "light" => 1,
                    "dark" => 2,
                    _ => 0
                };

                LocalizationManager loc = LocalizationManager.Instance;
                _luaService.RefreshProfiles();

                LanguageComboBox.Items.Clear();
                ComboBoxItem selectedLanguage = null;
                foreach (var language in loc.Languages)
                {
                    var item = new ComboBoxItem
                    {
                        Tag = language.Culture,
                        Content = language.DisplayName
                    };
                    LanguageComboBox.Items.Add(item);

                    if (string.Equals(language.Culture, loc.Culture, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedLanguage = item;
                    }
                }
                LanguageComboBox.SelectedItem = selectedLanguage;

                ProfileComboBox.Items.Clear();

                var defaultItem = new ComboBoxItem
                {
                    Tag = "Default",
                    Content = loc.Get("profilesDefault")
                };
                ProfileComboBox.Items.Add(defaultItem);

                ComboBoxItem selected = defaultItem;

                foreach (string profilePath in _luaService.ProfileFiles)
                {
                    string profileName = Path.GetFileNameWithoutExtension(profilePath);
                    var item = new ComboBoxItem
                    {
                        Tag = profileName,
                        Content = profileName
                    };
                    ProfileComboBox.Items.Add(item);

                    if (string.Equals(profileName, _luaService.ProfileName, StringComparison.OrdinalIgnoreCase))
                    {
                        selected = item;
                    }
                }

                ProfileComboBox.SelectedItem = selected;
            }
            finally
            {
                _isRefreshingSettings = false;
            }
        }

        private void ThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isRefreshingSettings) return;
            if (ThemeComboBox.SelectedItem is not ComboBoxItem item || item.Tag is not string theme) return;

            App.ApplyTheme(theme);

            // 托盘菜单的勾选状态需要重建
            Dispatcher.BeginInvoke(new Action(() =>
            {
                _notifyIcon.ContextMenuStrip?.Dispose();
                _notifyIcon.ContextMenuStrip = BuildContextMenu();
            }));
        }

        private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isRefreshingSettings) return;
            if (LanguageComboBox.SelectedItem is not ComboBoxItem item || item.Tag is not string culture) return;

            LocalizationManager.Instance.SetLanguage(culture);
        }

        private void ProfileComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isRefreshingSettings) return;
            if (ProfileComboBox.SelectedItem is not ComboBoxItem item || item.Tag is not string profileName) return;

            SelectProfile(profileName);
        }

        private void OpenProfilesFolder_Click(object sender, RoutedEventArgs e)
        {
            OpenProfilesFolder();
        }

        private void OpenSettingsFolder_Click(object sender, RoutedEventArgs e)
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = SettingService.Instance.SettingsDirectory,
                UseShellExecute = true
            });
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // 启动时按当前语言与实际内容测量一次，再锁定窗口尺寸
            // 这样无需写死宽高，切换页面时也不会出现窗口跳动
            SizeToContent = SizeToContent.WidthAndHeight;
            UpdateLayout();

            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(LockWindowSize));
        }

        private void LockWindowSize()
        {
            double measuredWidth = ActualWidth;
            double measuredHeight = ActualHeight;

            SizeToContent = SizeToContent.Manual;

            Rect workArea = SystemParameters.WorkArea;
            double maxWidth = Math.Max(MinWidth, Math.Min(860d, workArea.Width * 0.9));
            double maxHeight = Math.Max(MinHeight, Math.Min(860d, workArea.Height * 0.9));

            double width = Math.Clamp(measuredWidth, MinWidth, maxWidth);
            double height = Math.Clamp(measuredHeight, MinHeight, maxHeight);

            Width = width;
            Height = height;
            MinWidth = MaxWidth = width;
            MinHeight = MaxHeight = height;

            // 尺寸变化后重新居中，避免窗口只向右下角扩张
            Left = workArea.Left + (workArea.Width - width) / 2;
            Top = workArea.Top + (workArea.Height - height) / 2;
        }

        private void MainWindow_StateChanged(object sender, EventArgs e)
        {
            // 不允许窗口最大化/全屏，任何触发方式都恢复为普通状态
            if (this.WindowState == WindowState.Maximized)
            {
                this.WindowState = WindowState.Normal;
            }
        }

        private void TitleBar_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // 固定窗口尺寸，双击标题栏不触发最大化
            if (e.ClickCount == 2)
            {
                e.Handled = true;
            }
        }

        private void NotifyIcon_DoubleClick(object sender, EventArgs e)
        {
            ShowItem_Click(sender, e);
        }

        private void ShowItem_Click(object sender, EventArgs e)
        {
            if (_isHiddenToTray || !IsVisible || WindowState == WindowState.Minimized)
            {
                ShowAndRestoreWindow();
            }
            else
            {
                HideToTray();
            }
        }

        private void HideToTray()
        {
            _isHiddenToTray = true;
            Hide();
        }

        private void PauseItem_Click(object sender, EventArgs e)
        {
            ChangePausedStatus();
        }

        private void ExitItem_Click(object sender, EventArgs e)
        {

            // 关闭应用程序
            System.Windows.Application.Current.Shutdown();
        }

        private void ShowAndRestoreWindow()
        {
            _isHiddenToTray = false;
            this.Show();
            this.ShowInTaskbar = true;

            if (this.WindowState == WindowState.Minimized)
            {
                this.WindowState = WindowState.Normal;
            }

            this.Activate();
        }

        // // 重写关闭窗口方法，改为最小化到托盘
        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            // 清理托盘图标
            _notifyIcon.Dispose();

            base.OnClosing(e);
        }

        void ChangePausedStatus()
        {
            isPaused = !isPaused;
            PausedStatusLabel.Text = LocalizationManager.Instance.Get(isPaused ? "statusPaused" : "statusRunning");
            PausedStatusLabel.Foreground = isPaused
                ? GetThemeBrush("SystemFillColorCautionBrush", System.Windows.Media.Brushes.Orange)
                : GetThemeBrush("SystemFillColorSuccessBrush", System.Windows.Media.Brushes.Blue);
            if (!isPaused)
            {
                _controllerService.Vibrate(30000, 30000, 200);
            }
        }

        private void RegisterEventHandlers()
        {
            // Back键状态
            _controllerService.BackButtonStateChanged += (pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (pressed)
                        backPressedTime = true;
                    else
                        backPressedTime = false;
                    CheckPauseCombo();
                });
            };

            // Start键状态
            _controllerService.StartButtonStateChanged += (pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (pressed)
                        startPressedTime = true;
                    else
                        startPressedTime = false;
                    CheckPauseCombo();
                });
            };

            void CheckPauseCombo()
            {
                if (backPressedTime && startPressedTime)
                {
                    backPressedTime = false;
                    startPressedTime = false;
                    ChangePausedStatus();
                }
            }

            // 手柄连接状态变化
            _controllerService.ConnectionStatusChanged += (connected) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    isConnected = connected;
                    ControllerStatusLabel.Text = LocalizationManager.Instance.Get(connected ? "statusConnected" : "statusUnconnected");
                    ControllerStatusLabel.Foreground = connected
                        ? GetThemeBrush("SystemFillColorSuccessBrush", System.Windows.Media.Brushes.Green)
                        : GetThemeBrush("SystemFillColorCriticalBrush", System.Windows.Media.Brushes.Red);

                    // 连接成功时震动提示
                    if (connected)
                    {
                        _controllerService.Vibrate(30000, 30000, 200);
                    }
                    else
                    {
                        // 断开后摇杆指示回到中心
                        CenterStickDots();
                    }
                });
            };

            // 实时按键状态（所有已连接手柄合并）
            _controllerService.ButtonStateChanged += (name, pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (pressed)
                        _pressedButtons.Add(name);
                    else
                        _pressedButtons.Remove(name);

                    RefreshPressedButtons();
                });
            };

            // 摇杆移动
            _controllerService.LStickMoved += (x, y) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    UpdateStickDot(LeftStickDot, x, y);

                    if (!isPaused)
                    {
                        if (_luaService.InvokeLStickCallback(x, y)) { return; }
                        _mouseService.MoveMouse(x, y);
                    }
                });
            };
            _controllerService.RStickMoved += (x, y) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    UpdateStickDot(RightStickDot, x, y);

                    if (!isPaused)
                    {
                        if (_luaService.InvokeRStickCallback(x, y)) { return; }
                        _mouseService.MoveMouse(x, y);
                    }
                });
            };

            int triggerThreshold = 0;

            // 左扳机键 (滚轮上)
            _controllerService.LeftTriggerChanged += (value) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (!isPaused && value > triggerThreshold)
                    {
                        if (_luaService.InvokeTriggerCallback("OnLeftTrigger", value)) return;
                        _mouseService.ScrollWheel(MathTool.MapValueClamped(value, triggerThreshold, 255f, 0f, 40f)); // 上滚
                    }
                });
            };

            // 右扳机键 (滚轮下)
            _controllerService.RightTriggerChanged += (value) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (!isPaused && value > triggerThreshold)
                    {
                        if (_luaService.InvokeTriggerCallback("OnRightTrigger", value)) return;
                        _mouseService.ScrollWheel(-MathTool.MapValueClamped(value, triggerThreshold, 255f, 0f, 40f)); // 下滚
                    }
                });
            };

            // A键 (左键)
            _controllerService.AButtonStateChanged += (pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (!isPaused)
                    {
                        if (_luaService.InvokeButtonCallback("OnAButton", pressed)) return;
                        if (pressed)
                            _mouseService.LeftButtonDown();
                        else
                            _mouseService.LeftButtonUp();
                    }
                });
            };

            // L键 (左键)
            _controllerService.LButtonStateChanged += (pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (!isPaused)
                    {
                        if (_luaService.InvokeButtonCallback("OnLButton", pressed)) return;
                        if (pressed)
                            _mouseService.LeftButtonDown();
                        else
                            _mouseService.LeftButtonUp();
                    }
                });
            };

            // R键 (左键)
            _controllerService.RButtonStateChanged += (pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (!isPaused)
                    {
                        if (_luaService.InvokeButtonCallback("OnRButton", pressed)) return;
                        if (pressed)
                            _mouseService.LeftButtonDown();
                        else
                            _mouseService.LeftButtonUp();
                    }
                });
            };

            // B键 (右键)
            _controllerService.BButtonStateChanged += (pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (!isPaused)
                    {
                        if (_luaService.InvokeButtonCallback("OnBButton", pressed)) return;
                        if (pressed)
                            _mouseService.RightButtonDown();
                        else
                            _mouseService.RightButtonUp();
                    }
                });
            };

            // X键 (中键)
            _controllerService.XButtonStateChanged += (pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (!isPaused)
                    {
                        if (_luaService.InvokeButtonCallback("OnXButton", pressed)) return;
                        if (pressed)
                            _mouseService.MiddleButtonDown();
                        else
                            _mouseService.MiddleButtonUp();
                    }
                });
            };

            // Y键 (保留)
            _controllerService.YButtonStateChanged += (pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (!isPaused)
                    {
                        if (_luaService.InvokeButtonCallback("OnYButton", pressed)) return;
                    }
                });
            };

            // LB键 (精确模式)
            _controllerService.LBStateChanged += (pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (_luaService.InvokeButtonCallback("OnLBButton", pressed)) return;
                    if (pressed)
                        _mouseService.SensitivityFactor = 1 / 3f;
                    else
                        _mouseService.SensitivityFactor = 1f;
                });
            };

            // RB键 (快速模式)
            _controllerService.RBStateChanged += (pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (_luaService.InvokeButtonCallback("OnRBButton", pressed)) return;
                    if (pressed)
                        _mouseService.SensitivityFactor = 3f;
                    else
                        _mouseService.SensitivityFactor = 1f;
                });
            };

            // DPad
            _controllerService.DPadLeftStateChanged += (pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (!isPaused)
                    {
                        if (_luaService.InvokeButtonCallback("OnDPadLeftButton", pressed)) return;
                        if (pressed)
                            _keyboardService.PressLeft();
                        else
                            _keyboardService.ReleaseLeft();
                    }
                });
            };
            _controllerService.DPadRightStateChanged += (pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (!isPaused)
                    {
                        if (_luaService.InvokeButtonCallback("OnDPadRightButton", pressed)) return;
                        if (pressed)
                            _keyboardService.PressRight();
                        else
                            _keyboardService.ReleaseRight();
                    }
                });
            };
            _controllerService.DPadUpStateChanged += (pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (!isPaused)
                    {
                        if (_luaService.InvokeButtonCallback("OnDPadUpButton", pressed)) return;
                        if (pressed)
                            _keyboardService.PressUp();
                        else
                            _keyboardService.ReleaseUp();
                    }
                });
            };
            _controllerService.DPadDownStateChanged += (pressed) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (!isPaused)
                    {
                        if (_luaService.InvokeButtonCallback("OnDPadDownButton", pressed)) return;
                        if (pressed)
                            _keyboardService.PressDown();
                        else
                            _keyboardService.ReleaseDown();
                    }
                });
            };

            // 屏幕变化（事件只在屏幕切换时触发，初始值需要单独设置）
            _screenService.CurrentScreenChanged += (screen) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    CurrentScreenLabel.Text = screen.DeviceName;
                });
            };
            CurrentScreenLabel.Text = _screenService.CurrentScreen.DeviceName;
        }

        private void MousePositionTimer_Tick(object sender, EventArgs e)
        {
            // 更新鼠标位置显示
            System.Drawing.Point pos = _mouseService.GetCurrentPosition();
            MousePositionLabel.Text = $"({pos.X}, {pos.Y})";
        }

        private void SensitivitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_mouseService != null && SensitivityValueLabel != null)
            {
                _mouseService.Sensitivity = MathF.Round((float)e.NewValue, 0);
                SensitivityValueLabel.Text = _mouseService.Sensitivity.ToString("0");
            }
        }

        private void DeadZoneSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_mouseService != null && DeadZoneValueLabel != null)
            {
                _mouseService.DeadZone = MathF.Round((float)e.NewValue, 1);
                DeadZoneValueLabel.Text = _mouseService.DeadZone.ToString("0.0");
            }
        }

        private void Hyperlink_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = e.Uri.ToString(),
                UseShellExecute = true
            });
            e.Handled = true;
        }

        private void AboutLink_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { Tag: string url } && !string.IsNullOrWhiteSpace(url))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _mouseService.SaveCurrentSettings();
            _controllerService.Dispose();
            _mousePositionTimer.Stop();
        }
    }
}
