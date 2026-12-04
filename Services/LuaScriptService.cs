using AnotherGamepadPlus.Helpers;
using NLua;
using System.IO;

namespace AnotherGamepadPlus.Services
{
    public class LuaScriptService
    {
        private const string DefaultProfileName = "Default";

        private readonly string _profilesDirectory;
        private readonly MouseService _mouseService;
        private readonly KeyboardService _keyboardService;
        private readonly ControllerService _controllerService;

        private Lua _lua;
        private string[] _profileFiles = Array.Empty<string>();
        private string _currentProfilePath;

        /// <summary>Folder scanned for *.lua profile files.</summary>
        public string ProfilesDirectory => _profilesDirectory;

        /// <summary>Full paths of the currently known profile files.</summary>
        public IReadOnlyList<string> ProfileFiles => _profileFiles;

        /// <summary>File name without extension, or "Default" when no script is active.</summary>
        public string ProfileName => _currentProfilePath == null
            ? DefaultProfileName
            : Path.GetFileNameWithoutExtension(_currentProfilePath);

        public LuaScriptService(MouseService mouseService, KeyboardService keyboardService, ControllerService controllerService)
        {
            _mouseService = mouseService;
            _keyboardService = keyboardService;
            _controllerService = controllerService;

            _profilesDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AnotherGamepadPlus",
                "Profiles");
            Directory.CreateDirectory(_profilesDirectory);

            RefreshProfiles();

            // Restore the profile from the previous session, falling back to the built-in behavior
            string initialProfile = SettingService.Instance.Current.ProfileName;
            if (!SelectProfile(initialProfile))
            {
                SelectProfile(DefaultProfileName);
            }
        }

        /// <summary>Re-scans the profiles folder so newly added files appear without restarting.</summary>
        public void RefreshProfiles()
        {
            if (!Directory.Exists(_profilesDirectory))
            {
                _profileFiles = Array.Empty<string>();
                return;
            }

            _profileFiles = Directory.GetFiles(_profilesDirectory, "*.lua")
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        /// <summary>
        /// Switches to the given profile (file name without extension, or "Default").
        /// Always creates a fresh Lua state, so scripts do not share state.
        /// </summary>
        public bool SelectProfile(string profileName)
        {
            InitState();
            _currentProfilePath = null;

            if (string.IsNullOrEmpty(profileName) ||
                string.Equals(profileName, DefaultProfileName, StringComparison.OrdinalIgnoreCase))
            {
                PersistProfile(DefaultProfileName);
                return true;
            }

            string profilePath = _profileFiles.FirstOrDefault(path =>
                string.Equals(Path.GetFileNameWithoutExtension(path), profileName, StringComparison.OrdinalIgnoreCase));

            if (profilePath == null) return false;
            if (!LoadScript(profilePath)) return false;

            _currentProfilePath = profilePath;
            PersistProfile(ProfileName);
            return true;
        }

        private static void PersistProfile(string profileName)
        {
            SettingService.Instance.Current.ProfileName = profileName;
            SettingService.Instance.Save();
        }

        private void InitState()
        {
            _lua = new Lua();

            // 注册C#服务到Lua环境
            _lua["Mouse"] = _mouseService;
            _lua["Keyboard"] = _keyboardService;
            _lua["Controller"] = _controllerService;
        }

        public bool ReloadScript()
        {
            if (_currentProfilePath == null) return true;

            InitState();
            return LoadScript(_currentProfilePath);
        }

        // 加载/重新加载Lua脚本
        public bool LoadScript(string scriptPath)
        {
            if (File.Exists(scriptPath))
            {
                try
                {
                    var results = _lua.DoFile(scriptPath);
                    return true;
                }
                catch (NLua.Exceptions.LuaException ex)
                {
                    Console.WriteLine($"Lua Exception: {ex.Message}");
                }
            }
            return false;
        }

        // 执行按键事件的Lua回调（不存在则返回false，使用默认行为）
        public bool InvokeButtonCallback(string buttonName, bool pressed)
        {
            if (_lua[buttonName] is LuaFunction func)
            {
                func.Call(pressed);
                return true;
            }
            return false;
        }

        // 执行摇杆事件的Lua回调
        public bool InvokeLStickCallback(float x, float y)
        {
            if (_lua["OnLStickMoved"] is LuaFunction func)
            {
                func.Call(x, y);
                return true;
            }
            return false;
        }

        public bool InvokeRStickCallback(float x, float y)
        {
            if (_lua["OnRStickMoved"] is LuaFunction func)
            {
                func.Call(x, y);
                return true;
            }
            return false;
        }

        // 执行扳机键事件的Lua回调
        public bool InvokeTriggerCallback(string triggerName, byte value)
        {
            if (_lua[triggerName] is LuaFunction func)
            {
                func.Call(value);
                return true;
            }
            return false;
        }
    }
}
