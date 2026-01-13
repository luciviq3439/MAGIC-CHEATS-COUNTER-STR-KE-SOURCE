using System;
using System.Runtime.InteropServices;
using System.Text;

public static class KeyHelper
{
    [DllImport("user32.dll")]
    private static extern int ToUnicodeEx(uint wVirtKey, uint wScanCode,
        byte[] lpKeyState, [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pwszBuff,
        int cchBuff, uint wFlags, IntPtr dwhkl);

    [DllImport("user32.dll")]
    private static extern bool GetKeyboardState(byte[] lpKeyState);

    [DllImport("user32.dll")]
    private static extern IntPtr GetKeyboardLayout(uint idThread);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    public static string GetKeyName(int vkCode)
    {
        byte[] keyboardState = new byte[256];
        if (!GetKeyboardState(keyboardState))
            return $"Unknown ({vkCode})";

        uint scanCode = MapVirtualKey((uint)vkCode, 0);
        StringBuilder stringBuilder = new StringBuilder(16);
        IntPtr layout = GetKeyboardLayout(0);

        int result = ToUnicodeEx((uint)vkCode, scanCode, keyboardState, stringBuilder,
            stringBuilder.Capacity, 0, layout);

        if (result > 0)
        {
            return stringBuilder.ToString().ToUpper();
        }

        // F tuşları ve özel tuşlar için fallback
        switch (vkCode)
        {
            case 0x01: return "LMB";
            case 0x02: return "RMB";
            case 0x04: return "MMB";
            case 0x20: return "SPACE";
            case 0x08: return "BACKSPACE";
            case 0x09: return "TAB";
            case 0x0D: return "ENTER";
            case 0x10: return "SHIFT";
            case 0x11: return "CTRL";
            case 0x12: return "ALT";
            case 0x1B: return "ESC";
        }

        if (vkCode >= 0x70 && vkCode <= 0x7B)
            return $"F{vkCode - 0x6F}";

        return $"Unknown ({vkCode})";
    }
}
