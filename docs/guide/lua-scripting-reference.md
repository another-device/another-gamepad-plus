# Lua Scripting Reference

Another Gamepad Plus lets you replace its built-in input mapping with your own Lua scripts.

> 中文入门教程见 [Lua 脚本入门](lua-scripting.md)

## 1. Where scripts live

- Put your `.lua` files in the **`Profiles` folder** at `%APPDATA%\AnotherGamepadPlus\Profiles\`. The app creates the folder automatically on first start; use **Open profiles folder** in the tray menu to jump there.
- Only `.lua` files directly inside that folder are loaded (no sub-folders).
- At startup the app runs with **Default** behavior (no script).
- Open the tray icon menu and use the **Profiles** submenu to pick a profile. It lists every `.lua` file (by file name) plus **Default** (no script), and the active one is checked. The folder is re-scanned every time the menu opens, so new files appear without restarting.
- **Open profiles folder** is the last entry of the same submenu and opens the folder in Explorer.
- Every profile switch creates a fresh Lua state: all global variables are reset, so scripts do not share state.

To test changes, edit your file and select it again from **Profiles** (it is reloaded from disk each time), or pick **Default** and then your file.

## 2. How callbacks work

Define a **global function** with one of the names below to take over that input:

```lua
function OnAButton(pressed)   -- global, not "local function"
    -- your code
end
```

- If the function exists, the **default action is skipped**. If you define an empty function, the input does nothing.
- If the function does not exist, the default action is used.
- Button callbacks fire only when the state changes (press / release).
- Stick callbacks fire on every poll cycle (~100 times per second), including when the stick is at rest.
- Trigger callbacks fire only while the trigger value is greater than 0.
- With several controllers connected, **all of them** feed the same callbacks (inputs are merged).

### Callback reference

| Callback | Arguments | Default action when not defined |
| --- | --- | --- |
| `OnLStickMoved(x, y)` | `x`, `y` in `[-1, 1]` | Move mouse |
| `OnRStickMoved(x, y)` | `x`, `y` in `[-1, 1]` | Move mouse |
| `OnLeftTrigger(value)` | `0..255` | Scroll wheel up |
| `OnRightTrigger(value)` | `0..255` | Scroll wheel down |
| `OnAButton(pressed)` | `true` / `false` | Left mouse click |
| `OnBButton(pressed)` | `true` / `false` | Right mouse click |
| `OnXButton(pressed)` | `true` / `false` | Middle mouse click |
| `OnYButton(pressed)` | `true` / `false` | No action (reserved) |
| `OnLButton(pressed)` | left stick click | Left mouse click |
| `OnRButton(pressed)` | right stick click | Left mouse click |
| `OnLBButton(pressed)` | `true` / `false` | Precision mode (sensitivity × 1/3) |
| `OnRBButton(pressed)` | `true` / `false` | Fast mode (sensitivity × 3) |
| `OnDPadUpButton(pressed)` | `true` / `false` | Arrow Up |
| `OnDPadDownButton(pressed)` | `true` / `false` | Arrow Down |
| `OnDPadLeftButton(pressed)` | `true` / `false` | Arrow Left |
| `OnDPadRightButton(pressed)` | `true` / `false` | Arrow Right |

Notes:

- **Back + Start** is always reserved for Pause / Resume and cannot be remapped.
- While paused, no callback is invoked **except** `OnLBButton` and `OnRBButton`.

## 3. Services available in Lua

Three objects are injected into the Lua state: `Mouse`, `Keyboard`, `Controller`.
Methods can be called with either `.` or `:` (for example `Mouse.MoveMouse(x, y)` and `Mouse:MoveMouse(x, y)` are equivalent). The examples below use `:`.

### Mouse

| Member | Description |
| --- | --- |
| `Mouse:MoveMouse(x, y)` | Relative mouse movement; `x`, `y` in `[-1, 1]`. Dead zone, sensitivity and sensitivity factor are applied automatically. |
| `Mouse:LeftButtonDown()` / `Mouse:LeftButtonUp()` | Left mouse button |
| `Mouse:RightButtonDown()` / `Mouse:RightButtonUp()` | Right mouse button |
| `Mouse:MiddleButtonDown()` / `Mouse:MiddleButtonUp()` | Middle mouse button |
| `Mouse:ScrollWheel(delta)` | Wheel scroll. `120` = one notch, negative = down. Values accumulate internally. |
| `Mouse:GetCurrentPosition()` | Returns a point with `.X` and `.Y` properties. |
| `Mouse.Sensitivity` | Number, clamped to `3..30` |
| `Mouse.DeadZone` | Number, clamped to `0.1..0.5` |
| `Mouse.SensitivityFactor` | Number, clamped to `0.1..5` |

### Keyboard

| Member | Description |
| --- | --- |
| `Keyboard:PressKey(vk)` / `Keyboard:ReleaseKey(vk)` | Press / release a key by **Windows virtual-key code** |
| `Keyboard:PressUp()` / `ReleaseUp()` | Arrow keys |
| `Keyboard:PressDown()` / `ReleaseDown()` | |
| `Keyboard:PressLeft()` / `ReleaseLeft()` | |
| `Keyboard:PressRight()` / `ReleaseRight()` | |

Common virtual-key codes:

| Key | Code | Key | Code |
| --- | --- | --- | --- |
| W | 87 | A | 65 |
| S | 83 | D | 68 |
| Space | 32 | Enter | 13 |
| Esc | 27 | Shift | 16 |
| Ctrl | 17 | Alt | 18 |
| 1 | 49 | 2 | 50 |

Full list: Windows "Virtual-Key Codes" documentation.

### Controller

| Member | Description |
| --- | --- |
| `Controller:Vibrate(left, right, durationMs)` | One-shot vibration on all connected controllers, then stops. `left` / `right` are `0..65535`. |
| `Controller:SetVibration(left, right)` | Start vibration and keep it until changed (send `0, 0` to stop). |

Tip: there is no script console, so use `Controller:Vibrate(...)` as a quick "this line ran" debug signal.

## 4. Complete example

Save this as `my_profile.lua` inside the `Profiles` folder, then select it from the **Profiles** submenu.

```lua
-- ============================================================
-- Example profile: WASD on the left stick, custom mouse buttons,
-- mouse look on the right stick, trigger scrolling.
-- Any callback you do NOT define keeps its default behavior.
-- ============================================================

-- Helper: run pressFn once on press and releaseFn once on release,
-- so a held button does not repeat every poll cycle.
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

-- Helper: button callback that presses / releases a keyboard key.
local function key(vk)
    return binder(
        function() Keyboard:PressKey(vk) end,
        function() Keyboard:ReleaseKey(vk) end
    )
end

-- Helper: mouse button callback.
local function mouseButton(downFn, upFn)
    return binder(downFn, upFn)
end

-- ---------- Button overrides ----------

-- Y: right click (default: no action)
OnYButton = mouseButton(
    function() Mouse:RightButtonDown() end,
    function() Mouse:RightButtonUp() end
)

-- A: left click with a short vibration feedback
OnAButton = mouseButton(
    function()
        Mouse:LeftButtonDown()
        Controller:Vibrate(10000, 10000, 80)
    end,
    function() Mouse:LeftButtonUp() end
)

-- ---------- Left stick -> WASD ----------

local pressW, pressA, pressS, pressD = key(87), key(65), key(83), key(68)

function OnLStickMoved(x, y)
    local threshold = 0.5
    pressD(x > threshold)
    pressA(x < -threshold)
    pressW(y > threshold)
    pressS(y < -threshold)
end

-- ---------- Right stick -> mouse look ----------
-- Defining this callback replaces the default movement,
-- so move the mouse yourself here.
function OnRStickMoved(x, y)
    Mouse:MoveMouse(x, y)
end

-- ---------- Triggers -> scroll ----------
-- value is 0..255 and only fires while the trigger is held.
function OnLeftTrigger(value)
    Mouse:ScrollWheel(value / 3)
end

function OnRightTrigger(value)
    Mouse:ScrollWheel(-value / 3)
end

-- ---------- Optional fine tuning ----------
-- Mouse.Sensitivity = 12   -- 3..30
-- Mouse.DeadZone = 0.2     -- 0.1..0.5
```

## 5. Common pitfalls

- **Use global functions** for callbacks (`function OnAButton(...)`), not `local function`, or they will not be found.
- Defining a callback **disables the default** for that input; recreate the behavior yourself if you still want it.
- A runtime error inside a callback is not caught by the app. Keep callbacks small and test them one by one.
- Stick callbacks run at ~100 Hz. Store state in variables instead of doing heavy work; use a threshold (e.g. `0.5`) to avoid jitter.
- Profile switching reloads the Lua state, so variables do not carry over between scripts.
