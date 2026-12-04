using System.Runtime.InteropServices;
using AnotherGamepadPlus.Helpers;

namespace AnotherGamepadPlus.Services
{
    public class MouseService
    {
        private readonly ScreenService _screenService;
        private readonly SettingService _settingService;
        private Settings _settings;
        private float _sensitivity_factor = 1.0f;
        private Tuple<float, float> _mouse_move_buffer = new(0f, 0f);
        private float _mouse_wheel_buffer = 0f;

        public float Sensitivity
        {
            get => _settings.Sensitivity;
            set => _settings.Sensitivity = Math.Max(3.0f, Math.Min(30.0f, value));
        }

        public float DeadZone
        {
            get => _settings.DeadZone;
            set => _settings.DeadZone = Math.Max(0.1f, Math.Min(0.5f, value));
        }

        public float SensitivityFactor
        {
            get => _sensitivity_factor;
            set => _sensitivity_factor = Math.Max(0.1f, Math.Min(5f, value));
        }

        public MouseService(ScreenService screenService)
        {
            _screenService = screenService;
            _settingService = SettingService.Instance;
            LoadSettings();
        }

        public void LoadSettings()
        {
            _settings = _settingService.LoadSettings();
        }

        public void SaveCurrentSettings()
        {
            _settingService.SaveSettings(_settings);
        }

        public void MoveMouse(float xDelta, float yDelta)
        {
            // 原有移动逻辑保持不变
            float magnitude = MathF.Sqrt(xDelta * xDelta + yDelta * yDelta);
            if (magnitude < DeadZone) return;

            float scale = (magnitude - DeadZone) / (1.0f - DeadZone);
            xDelta = xDelta / magnitude * scale;
            yDelta = yDelta / magnitude * scale;

            _mouse_move_buffer = new Tuple<float, float>(
                _mouse_move_buffer.Item1 + (xDelta * Sensitivity * SensitivityFactor),
                _mouse_move_buffer.Item2 + (yDelta * Sensitivity * SensitivityFactor)
            );

            var currentPos = Cursor.Position;
            int newX = currentPos.X + (int)_mouse_move_buffer.Item1;
            int newY = currentPos.Y - (int)_mouse_move_buffer.Item2;

            _mouse_move_buffer = new Tuple<float, float>(
                _mouse_move_buffer.Item1 - (int)_mouse_move_buffer.Item1,
                _mouse_move_buffer.Item2 - (int)_mouse_move_buffer.Item2
            );

            var adjustedPos = _screenService.AdjustPositionToScreens(new Point(newX, newY));
            NativeMethods.SetCursorPos(adjustedPos.X, adjustedPos.Y);
        }

        // 构造鼠标输入事件
        private static void SendMouseInput(MouseEventFlags flags, uint data = 0)
        {
            var input = new INPUT[]
            {
                new INPUT
                {
                    type = InputType.INPUT_MOUSE,
                    mi = new InputUnion
                    {
                        mi = new MOUSEINPUT
                        {
                            dx = 0,
                            dy = 0,
                            mouseData = data,
                            dwFlags = flags,
                            time = 0,
                            dwExtraInfo = UIntPtr.Zero
                        }
                    }
                }
            };

            NativeMethods.SendInput((uint)input.Length, input, Marshal.SizeOf(typeof(INPUT)));
        }

        public void LeftButtonDown()
        {
            SendMouseInput(MouseEventFlags.MOUSEEVENTF_LEFTDOWN);
        }

        public void LeftButtonUp()
        {
            SendMouseInput(MouseEventFlags.MOUSEEVENTF_LEFTUP);
        }

        public void RightButtonDown()
        {
            SendMouseInput(MouseEventFlags.MOUSEEVENTF_RIGHTDOWN);
        }

        public void RightButtonUp()
        {
            SendMouseInput(MouseEventFlags.MOUSEEVENTF_RIGHTUP);
        }

        public void MiddleButtonDown()
        {
            SendMouseInput(MouseEventFlags.MOUSEEVENTF_MIDDLEDOWN);
        }

        public void MiddleButtonUp()
        {
            SendMouseInput(MouseEventFlags.MOUSEEVENTF_MIDDLEUP);
        }

        public void ScrollWheel(float delta)
        {
            _mouse_wheel_buffer += delta;
            // 滚轮值以120为单位
            while (Math.Abs(_mouse_wheel_buffer) > 120)
            {
                int val = 120 * Math.Sign(_mouse_wheel_buffer);
                SendMouseInput(MouseEventFlags.MOUSEEVENTF_WHEEL, (uint)val);
                _mouse_wheel_buffer -= val;
            }
        }

        public Point GetCurrentPosition()
        {
            return Cursor.Position;
        }
    }
}
