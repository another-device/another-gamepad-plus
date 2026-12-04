using System.Windows.Threading;
using AnotherGamepadPlus.Helpers;

namespace AnotherGamepadPlus.Services
{
    public class ControllerService : IDisposable
    {
        private const uint MaxControllers = 4; // XInput 最多支持 4 个手柄
        private readonly bool[] _controllerConnected = new bool[MaxControllers];
        private bool _isRunning;
        private CancellationTokenSource _cts;
        private Task _pollingTask;

        // 事件定义
        public event Action<bool> ConnectionStatusChanged;
        public event Action<float, float> LStickMoved;
        public event Action<float, float> RStickMoved;
        public event Action<byte> LeftTriggerChanged;
        public event Action<byte> RightTriggerChanged;
        public event Action<bool> StartButtonStateChanged;
        public event Action<bool> BackButtonStateChanged;
        public event Action<bool> AButtonStateChanged;
        public event Action<bool> BButtonStateChanged;
        public event Action<bool> XButtonStateChanged;
        public event Action<bool> YButtonStateChanged;
        public event Action<bool> LBStateChanged;
        public event Action<bool> RBStateChanged;
        public event Action<bool> LButtonStateChanged;
        public event Action<bool> RButtonStateChanged;
        public event Action<bool> DPadUpStateChanged;
        public event Action<bool> DPadDownStateChanged;
        public event Action<bool> DPadLeftStateChanged;
        public event Action<bool> DPadRightStateChanged;

        // 合并后的实时按键状态（按键名, 是否按下），用于界面输入监视
        public event Action<string, bool> ButtonStateChanged;

        // 状态跟踪
        private bool _isConnected;
        private bool _startButtonPressed;
        private bool _backButtonPressed;
        private bool _aButtonPressed;
        private bool _bButtonPressed;
        private bool _xButtonPressed;
        private bool _yButtonPressed;
        private bool _lbPressed;
        private bool _rbPressed;
        private bool _lButtonPressed;
        private bool _rButtonPressed;
        private bool _dPadUpPressed;
        private bool _dPadDownPressed;
        private bool _dPadLeftPressed;
        private bool _dPadRightPressed;
        private bool _ltPressed;
        private bool _rtPressed;

        public void StartMonitoring()
        {
            _isRunning = true;
            _cts = new CancellationTokenSource();
            _pollingTask = Task.Run(PollControllerState, _cts.Token);
        }

        public void StopMonitoring()
        {
            _isRunning = false;
            _cts?.Cancel();
            _pollingTask?.Wait();
        }

        public void SetVibration(ushort leftMotor, ushort rightMotor)
        {
            var vibration = new XInputVibration
            {
                wLeftMotorSpeed = leftMotor,
                wRightMotorSpeed = rightMotor
            };

            // 向所有已连接的手柄发送震动
            for (uint i = 0; i < MaxControllers; i++)
            {
                if (_controllerConnected[i])
                {
                    NativeMethods.XInputSetState(i, ref vibration);
                }
            }
        }

        // 震动
        public void Vibrate(ushort leftMotor, ushort rightMotor, int duration)
        {
            if (!_isConnected) return;
            SetVibration(leftMotor, rightMotor);
            DispatcherTimer vibrateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(duration) };
            vibrateTimer.Tick += (s, e) =>
            {
                SetVibration(0, 0);
                vibrateTimer.Stop();
            };
            vibrateTimer.Start();
        }

        private void PollControllerState()
        {
            while (_isRunning)
            {
                var combinedButtons = (ushort)0;
                float lx = 0, ly = 0, rx = 0, ry = 0;
                byte leftTrigger = 0, rightTrigger = 0;
                var anyConnected = false;

                // 轮询所有手柄并合并输入，任意一个手柄都能控制设备
                for (uint i = 0; i < MaxControllers; i++)
                {
                    var connected = NativeMethods.XInputGetState(i, out var state) == 0;
                    _controllerConnected[i] = connected;

                    if (!connected) continue;

                    anyConnected = true;
                    combinedButtons |= state.Gamepad.wButtons;

                    lx = MaxAbs(lx, NormalizeThumbValue(state.Gamepad.sThumbLX));
                    ly = MaxAbs(ly, NormalizeThumbValue(state.Gamepad.sThumbLY));
                    rx = MaxAbs(rx, NormalizeThumbValue(state.Gamepad.sThumbRX));
                    ry = MaxAbs(ry, NormalizeThumbValue(state.Gamepad.sThumbRY));

                    if (state.Gamepad.bLeftTrigger > leftTrigger)
                        leftTrigger = state.Gamepad.bLeftTrigger;
                    if (state.Gamepad.bRightTrigger > rightTrigger)
                        rightTrigger = state.Gamepad.bRightTrigger;
                }

                // 连接状态变化（任意一个手柄连接即视为已连接）
                if (anyConnected != _isConnected)
                {
                    _isConnected = anyConnected;
                    ConnectionStatusChanged?.Invoke(anyConnected);

                    // 全部断开时释放已按下的按键，避免鼠标按键卡住
                    if (!anyConnected)
                    {
                        UpdateButtonStates(0);
                        UpdateButtonState(false, ref _ltPressed, "LT");
                        UpdateButtonState(false, ref _rtPressed, "RT");
                    }
                }

                if (anyConnected)
                {
                    // 处理摇杆（多个手柄时取绝对值最大的分量）
                    LStickMoved?.Invoke(lx, ly);
                    RStickMoved?.Invoke(rx, ry);

                    // 处理扳机键
                    LeftTriggerChanged?.Invoke(leftTrigger);
                    RightTriggerChanged?.Invoke(rightTrigger);
                    UpdateButtonState(leftTrigger > 0, ref _ltPressed, "LT");
                    UpdateButtonState(rightTrigger > 0, ref _rtPressed, "RT");

                    // 处理按键
                    UpdateButtonStates(combinedButtons);
                }

                // 控制 polling 频率 (约100Hz)
                Thread.Sleep(10);
            }
        }

        // 根据合并后的按键状态触发变化事件
        private void UpdateButtonStates(ushort buttons)
        {
            UpdateButtonState(buttons, Constants.XINPUT_GAMEPAD_START, ref _startButtonPressed, StartButtonStateChanged, "Start");
            UpdateButtonState(buttons, Constants.XINPUT_GAMEPAD_BACK, ref _backButtonPressed, BackButtonStateChanged, "Back");
            UpdateButtonState(buttons, Constants.XINPUT_GAMEPAD_A, ref _aButtonPressed, AButtonStateChanged, "A");
            UpdateButtonState(buttons, Constants.XINPUT_GAMEPAD_B, ref _bButtonPressed, BButtonStateChanged, "B");
            UpdateButtonState(buttons, Constants.XINPUT_GAMEPAD_X, ref _xButtonPressed, XButtonStateChanged, "X");
            UpdateButtonState(buttons, Constants.XINPUT_GAMEPAD_Y, ref _yButtonPressed, YButtonStateChanged, "Y");
            UpdateButtonState(buttons, Constants.XINPUT_GAMEPAD_LEFT_SHOULDER, ref _lbPressed, LBStateChanged, "LB");
            UpdateButtonState(buttons, Constants.XINPUT_GAMEPAD_RIGHT_SHOULDER, ref _rbPressed, RBStateChanged, "RB");
            UpdateButtonState(buttons, Constants.XINPUT_GAMEPAD_LEFT_THUMB, ref _lButtonPressed, LButtonStateChanged, "L3");
            UpdateButtonState(buttons, Constants.XINPUT_GAMEPAD_RIGHT_THUMB, ref _rButtonPressed, RButtonStateChanged, "R3");
            UpdateButtonState(buttons, Constants.XINPUT_GAMEPAD_DPAD_UP, ref _dPadUpPressed, DPadUpStateChanged, "↑");
            UpdateButtonState(buttons, Constants.XINPUT_GAMEPAD_DPAD_DOWN, ref _dPadDownPressed, DPadDownStateChanged, "↓");
            UpdateButtonState(buttons, Constants.XINPUT_GAMEPAD_DPAD_LEFT, ref _dPadLeftPressed, DPadLeftStateChanged, "←");
            UpdateButtonState(buttons, Constants.XINPUT_GAMEPAD_DPAD_RIGHT, ref _dPadRightPressed, DPadRightStateChanged, "→");
        }

        private void UpdateButtonState(ushort buttons, ushort mask, ref bool previous, Action<bool> handler, string name)
        {
            var pressed = (buttons & mask) != 0;
            if (pressed == previous) return;

            previous = pressed;
            handler?.Invoke(pressed);
            ButtonStateChanged?.Invoke(name, pressed);
        }

        private void UpdateButtonState(bool pressed, ref bool previous, string name)
        {
            if (pressed == previous) return;

            previous = pressed;
            ButtonStateChanged?.Invoke(name, pressed);
        }

        // 取两个值中绝对值更大的一个
        private static float MaxAbs(float current, float value)
        {
            return Math.Abs(value) > Math.Abs(current) ? value : current;
        }

        // 将摇杆值标准化到 [-1.0, 1.0] 范围
        private float NormalizeThumbValue(short value)
        {
            if (value == 0) return 0;
            return (float)value / (value > 0 ? Constants.MAX_THUMB_VALUE : -Constants.MIN_THUMB_VALUE);
        }

        public void Dispose()
        {
            StopMonitoring();
            _cts?.Dispose();
        }
    }
}
