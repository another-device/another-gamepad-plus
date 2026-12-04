# Lua 脚本入门

Another Gamepad Plus 的默认映射已经能完成大部分鼠标操作。Lua 脚本用来做两件事：**改写某个输入的行为**，或者**把多个输入组合成新的操作**。

这份教程从零开始，不需要 Lua 基础。读完后你会做出一个完整方案：

- 左摇杆控制 WASD
- 右摇杆控制鼠标视角
- 扳机滚动滚轮
- Y 右键、A 左键，并带振动反馈

完整的 API 列表见 [Lua 脚本参考](lua-scripting-reference.md)（英文）。

## 1. 先理解三个概念

| 概念 | 含义 |
| --- | --- |
| 方案 | 一个 `.lua` 文件，放在 Profiles 文件夹里 |
| 回调 | 固定名字的全局函数，应用在对应输入发生时调用它 |
| 接管 | 定义了回调，这个输入的默认行为就不再执行 |

最重要的规则：**不定义回调，就用默认行为；定义了，就完全由你的脚本负责**。

## 2. 找到方案文件夹

路径：

```text
%APPDATA%\AnotherGamepadPlus\Profiles
```

打开方式：右键托盘图标 → **Profiles** → **Open profiles folder**（中文界面为 **方案** → **打开方案文件夹**）。应用第一次启动时会自动创建这个文件夹。

几个限制：

- 只加载文件夹**第一层**的 `.lua` 文件，子文件夹里的不会加载
- 文件建议用 UTF-8 保存
- 切换方案会创建一个全新的 Lua 状态，全局变量不会保留
- 每次从菜单选择方案都会重新从磁盘读取，改完脚本不用重启应用

## 3. 第一个脚本：把 Y 变成右键

在 Profiles 文件夹里新建 `my_first.lua`，写入：

```lua
function OnYButton(pressed)
    if pressed then
        Mouse:RightButtonDown()
    else
        Mouse:RightButtonUp()
    end
end
```

保存后，从托盘菜单的 **Profiles（方案）** 里选择 `my_first`，然后按 Y 测试。

逐行解释：

- `OnYButton` 是固定名字，必须写成**全局函数**，前面不能加 `local`
- `pressed` 是布尔值：按下时是 `true`，松开时是 `false`
- `Mouse:RightButtonDown()` 和 `Mouse:RightButtonUp()` 分别按下和松开右键
- 只处理 `true` 而不处理 `false`，右键会一直处于按下状态，这是新手最常犯的错误

为什么选 Y？因为 Y 默认没有动作，改它不会影响鼠标。A、B、X 默认分别是左键、右键、中键，一旦接管，默认行为就会被替换。

## 4. 回调的两种节奏

### 按钮回调

```lua
function OnAButton(pressed)
end
```

只在**按下和松开**时各触发一次。`pressed` 为 `true` 或 `false`。

### 连续回调

```lua
function OnLStickMoved(x, y) end
function OnRStickMoved(x, y) end
function OnLeftTrigger(value) end
function OnRightTrigger(value) end
```

- 摇杆：每次轮询都会触发，大约每秒 100 次，摇杆回中也会触发；`x`、`y` 的范围是 `-1..1`
- 扳机：只在 `value > 0` 时触发，范围是 `0..255`

连续回调里不要做耗时操作。如果你想要“按住一次只执行一次”的效果，需要自己用变量记录状态，第 7 节的 `binder` 就是做这件事的。

### 按钮回调名单

| 回调 | 对应输入 |
| --- | --- |
| `OnAButton(pressed)` | A |
| `OnBButton(pressed)` | B |
| `OnXButton(pressed)` | X |
| `OnYButton(pressed)` | Y |
| `OnLButton(pressed)` | 左摇杆按下（L3） |
| `OnRButton(pressed)` | 右摇杆按下（R3） |
| `OnLBButton(pressed)` | LB |
| `OnRBButton(pressed)` | RB |
| `OnDPadUpButton(pressed)` | 十字键上 |
| `OnDPadDownButton(pressed)` | 十字键下 |
| `OnDPadLeftButton(pressed)` | 十字键左 |
| `OnDPadRightButton(pressed)` | 十字键右 |

两点补充：

- **Back + Start** 始终保留给暂停和继续，不能重映射
- 连接多个手柄时，所有手柄的输入会合并到同一组回调

## 5. 可以调用的对象

Lua 环境里有三个全局对象：`Mouse`、`Keyboard`、`Controller`。方法用 `.` 或 `:` 调用都可以，教程统一用 `:`。

### Mouse

| 方法或属性 | 作用 |
| --- | --- |
| `Mouse:MoveMouse(x, y)` | 相对移动鼠标，`x`、`y` 范围 `-1..1`，会自动应用死区、灵敏度和速度倍率 |
| `Mouse:LeftButtonDown()` / `LeftButtonUp()` | 左键按下 / 松开 |
| `Mouse:RightButtonDown()` / `RightButtonUp()` | 右键按下 / 松开 |
| `Mouse:MiddleButtonDown()` / `MiddleButtonUp()` | 中键按下 / 松开 |
| `Mouse:ScrollWheel(delta)` | 滚轮，`120` 等于一格，负值向下 |
| `Mouse:GetCurrentPosition()` | 当前鼠标位置，返回带 `.X` 和 `.Y` 的对象 |
| `Mouse.Sensitivity` | 灵敏度，范围 `3..30` |
| `Mouse.DeadZone` | 死区，范围 `0.1..0.5` |
| `Mouse.SensitivityFactor` | 速度倍率，范围 `0.1..5` |

### Keyboard

| 方法 | 作用 |
| --- | --- |
| `Keyboard:PressKey(vk)` / `ReleaseKey(vk)` | 按下 / 松开一个键，参数是 Windows 虚拟键码 |
| `Keyboard:PressUp()` / `ReleaseUp()` | 方向键上 |
| `Keyboard:PressDown()` / `ReleaseDown()` | 方向键下 |
| `Keyboard:PressLeft()` / `ReleaseLeft()` | 方向键左 |
| `Keyboard:PressRight()` / `ReleaseRight()` | 方向键右 |

常用虚拟键码：

| 按键 | 键码 | 按键 | 键码 |
| --- | --- | --- | --- |
| W | 87 | A | 65 |
| S | 83 | D | 68 |
| 空格 | 32 | 回车 | 13 |
| Esc | 27 | Shift | 16 |
| Ctrl | 17 | Alt | 18 |

完整的键码表见 Windows 的 Virtual-Key Codes 文档。

### Controller

| 方法 | 作用 |
| --- | --- |
| `Controller:Vibrate(left, right, durationMs)` | 振动一次，然后停止 |
| `Controller:SetVibration(left, right)` | 持续振动，直到再次设置；传 `0, 0` 停止 |

`left`、`right` 的范围是 `0..65535`。

## 6. 三个常用小例子

### 6.1 把 Y 变成空格

```lua
function OnYButton(pressed)
    if pressed then
        Keyboard:PressKey(32)
    else
        Keyboard:ReleaseKey(32)
    end
end
```

`32` 是空格的虚拟键码。

### 6.2 用右摇杆控制鼠标

```lua
function OnRStickMoved(x, y)
    Mouse:MoveMouse(x, y)
end
```

`Mouse:MoveMouse` 会自动应用死区、灵敏度和速度倍率。定义这个回调之后，右摇杆的默认移动会被替换，所以这里要自己调回去。

### 6.3 用扳机滚动

```lua
function OnLeftTrigger(value)
    Mouse:ScrollWheel(value / 3)
end

function OnRightTrigger(value)
    Mouse:ScrollWheel(-value / 3)
end
```

`120` 是一格滚轮，`value / 3` 只是手感系数，可以按自己的习惯调大或调小。

## 7. 完整方案：WASD + 鼠标视角 + 滚动

把下面内容保存成 `my_profile.lua`，然后从托盘菜单选择它。

```lua
-- 只在“从未按下变成按下”时执行一次
local function binder(pressFn, releaseFn)
    local held = false
    return function(pressed)
        if pressed and not held then
            pressFn()
            held = true
        elseif not pressed and held then
            releaseFn()
            held = false
        end
    end
end

-- 把按键包装成按下 / 松开成对执行的回调
local function key(vk)
    return binder(
        function() Keyboard:PressKey(vk) end,
        function() Keyboard:ReleaseKey(vk) end
    )
end

-- 左摇杆 -> WASD
local pressW, pressA, pressS, pressD = key(87), key(65), key(83), key(68)

function OnLStickMoved(x, y)
    local threshold = 0.5
    pressD(x > threshold)
    pressA(x < -threshold)
    pressW(y > threshold)
    pressS(y < -threshold)
end

-- 右摇杆 -> 鼠标视角
function OnRStickMoved(x, y)
    Mouse:MoveMouse(x, y)
end

-- Y -> 右键
function OnYButton(pressed)
    if pressed then
        Mouse:RightButtonDown()
    else
        Mouse:RightButtonUp()
    end
end

-- A -> 左键，并给一点振动反馈
function OnAButton(pressed)
    if pressed then
        Mouse:LeftButtonDown()
        Controller:Vibrate(10000, 10000, 80)
    else
        Mouse:LeftButtonUp()
    end
end

-- 扳机 -> 滚轮
function OnLeftTrigger(value)
    Mouse:ScrollWheel(value / 3)
end

function OnRightTrigger(value)
    Mouse:ScrollWheel(-value / 3)
end

-- 可选：调整手感
-- Mouse.Sensitivity = 12   -- 3..30
-- Mouse.DeadZone = 0.2     -- 0.1..0.5
```

为什么要 `binder`？`OnLStickMoved` 每秒会调用大约 100 次，如果直接在里面调用 `Keyboard:PressKey`，同一个键会被反复按下。`binder` 用 `held` 记住当前状态，只在状态变化时执行一次。

为什么要 `threshold`？摇杆回中时会有轻微抖动。设置 `0.5` 的死区可以避免角色在松开摇杆后还在移动。

定义 `OnLStickMoved` 之后，左摇杆原本的鼠标移动会被替换，这正好符合“左摇杆走路、右摇杆看视角”的目标。

## 8. 调试脚本

应用没有脚本控制台，`print` 也不会显示在界面上。最简单的调试手段是振动：

```lua
function OnAButton(pressed)
    Controller:Vibrate(8000, 8000, 60)
end
```

如果按下 A 有振动，说明回调被调用了。确认入口没问题后，再往里面加逻辑。

另外几点：

- 一次只加一个回调，测试通过再加下一个
- 回调里的运行时错误不会被脚本层捕获，可能让当前输入处理中断；改脚本时保持回调短小，注意函数名和括号
- 改完脚本后，切换到 **Default（默认）** 再切回你的方案，或者重新选择一次方案
- 如果按键没有反应，先确认文件在 Profiles 第一层、扩展名是 `.lua`、文件编码正常

## 9. 常见坑

- **用 `local function` 定义回调**：应用找不到它，必须用全局函数
- **只处理按下，不处理松开**：鼠标键或键盘键会一直保持按下
- **接管后忘记默认行为**：定义了回调，默认动作就不会执行，需要的话自己补回来
- **在摇杆回调里做重活**：每秒大约 100 次，尽量只做轻量计算
- **依赖方案之间的全局变量**：切换方案会重置 Lua 状态
- **把文件放进子文件夹**：只加载 Profiles 第一层
- **把 Back + Start 写进脚本**：这个组合始终保留给暂停和继续

## 10. 下一步

- 查完整 API：[Lua 脚本参考](lua-scripting-reference.md)
- 想先禁用某个默认动作，可以定义一个空函数，例如 `function OnBButton(pressed) end`
- 每次只改一个输入，确认效果后再继续，排错会快很多
