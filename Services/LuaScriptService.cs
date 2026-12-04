using NLua;
using System.IO;

namespace AnotherGamepadPlus.Services
{
    public class LuaScriptService
    {
        private Lua _lua;
        private readonly string[] _scriptPaths;
        private int scriptIndex;
        private MouseService _mouseService;
        private KeyboardService _keyboardService;
        private ControllerService _controllerService;

        public string LayoutName
        {
            get
            {
                if (scriptIndex == _scriptPaths.Length) return "Default";
                return _scriptPaths[scriptIndex];
            }
        }

        public LuaScriptService(MouseService mouseService, KeyboardService keyboardService, ControllerService controllerService, string scriptPath = ".")
        {
            _mouseService = mouseService;
            _keyboardService = keyboardService;
            _controllerService = controllerService;

            // 扫描scriptPath目录下的所有.lua文件
            var directory = Path.Combine(AppContext.BaseDirectory, scriptPath);
            _scriptPaths = Directory.GetFiles(directory, "*.lua");

            scriptIndex = _scriptPaths.Length - 1;
            ApplyNextLayout();
        }

        private void InitState()
        {
            _lua = new Lua();

            // 注册C#服务到Lua环境
            _lua["Mouse"] = _mouseService;
            _lua["Keyboard"] = _keyboardService;
            _lua["Controller"] = _controllerService;
        }

        public void ApplyNextLayout()
        {
            InitState();
            scriptIndex += 1;
            if (scriptIndex > _scriptPaths.Length)
            {
                scriptIndex = 0;
            }

            if (scriptIndex < _scriptPaths.Length && scriptIndex >= 0)
            {
                LoadScript(_scriptPaths[scriptIndex]);
            }
        }


        public bool ReloadScript()
        {
            return LoadScript(_scriptPaths[scriptIndex]);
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
