using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace IndigoEcho.Core
{
    /// <summary>
    /// Менеджер ввода: клавиатура и геймпад (XInput).
    /// Различает удержание клавиши и одиночное нажатие.
    /// </summary>
    public static class InputManager
    {
        private static readonly HashSet<Keys> _held    = new();
        private static readonly HashSet<Keys> _pressed = new();

        /// <summary>Событие виртуального нажатия (геймпад) — используется для навигации по меню.</summary>
        public static Action<Keys>? OnVirtualKeyDown;

        public static void OnKeyDown(Keys key)
        {
            if (!_held.Contains(key)) _pressed.Add(key);
            _held.Add(key);
        }

        public static void OnKeyUp(Keys key) => _held.Remove(key);

        /// <summary>Полный сброс состояния ввода (например, при потере фокуса окна).</summary>
        public static void Clear()
        {
            _held.Clear();
            _pressed.Clear();
        }

        public static void EndFrame() => _pressed.Clear();

        public static bool IsHeld(Keys key)    => _held.Contains(key);
        public static bool IsPressed(Keys key) => _pressed.Contains(key);

        // ------------------------------------------------------------------
        // Геймпад (XInput): левый стик / D-Pad — движение, A — прыжок,
        // Start — пауза/подтверждение, Back или B — назад.
        // ------------------------------------------------------------------

        [StructLayout(LayoutKind.Sequential)]
        private struct XInputGamepad
        {
            public ushort wButtons;
            public byte   bLeftTrigger;
            public byte   bRightTrigger;
            public short  sThumbLX;
            public short  sThumbLY;
            public short  sThumbRX;
            public short  sThumbRY;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct XInputState
        {
            public uint          dwPacketNumber;
            public XInputGamepad Gamepad;
        }

        [DllImport("xinput1_4.dll")]
        private static extern int XInputGetState(int dwUserIndex, out XInputState pState);

        private const ushort PadUp    = 0x0001;
        private const ushort PadDown  = 0x0002;
        private const ushort PadLeft  = 0x0004;
        private const ushort PadRight = 0x0008;
        private const ushort PadStart = 0x0010;
        private const ushort PadBack  = 0x0020;
        private const ushort PadA     = 0x1000;
        private const ushort PadB     = 0x2000;

        private static readonly Keys[] PadKeys =
        {
            Keys.Left, Keys.Right, Keys.Up, Keys.Down, Keys.Space, Keys.Enter, Keys.Escape
        };
        private static readonly bool[] _padHeld = new bool[7];
        private static bool _padAvailable = true;

        /// <summary>Опрашивает геймпад и транслирует нажатия в виртуальные клавиши.</summary>
        public static void PollGamepad()
        {
            if (!_padAvailable) return;
            try
            {
                bool connected = false;
                XInputState st = default;
                for (int i = 0; i < 4; i++)
                {
                    if (XInputGetState(i, out st) == 0) { connected = true; break; }
                }

                var now = new bool[PadKeys.Length];
                if (connected)
                {
                    var g = st.Gamepad;
                    const short dead = 14000;
                    now[0] = (g.wButtons & PadLeft)  != 0 || g.sThumbLX < -dead;
                    now[1] = (g.wButtons & PadRight) != 0 || g.sThumbLX >  dead;
                    now[2] = (g.wButtons & PadUp)    != 0 || g.sThumbLY >  dead;
                    now[3] = (g.wButtons & PadDown)  != 0 || g.sThumbLY < -dead;
                    now[4] = (g.wButtons & PadA)     != 0;
                    now[5] = (g.wButtons & PadStart) != 0;
                    now[6] = (g.wButtons & PadBack)  != 0 || (g.wButtons & PadB) != 0;
                }

                for (int i = 0; i < PadKeys.Length; i++)
                {
                    if (now[i] && !_padHeld[i])
                    {
                        OnKeyDown(PadKeys[i]);
                        OnVirtualKeyDown?.Invoke(PadKeys[i]);
                    }
                    else if (!now[i] && _padHeld[i])
                    {
                        OnKeyUp(PadKeys[i]);
                    }
                    _padHeld[i] = now[i];
                }
            }
            catch (DllNotFoundException)       { _padAvailable = false; }
            catch (EntryPointNotFoundException) { _padAvailable = false; }
        }
    }
}
