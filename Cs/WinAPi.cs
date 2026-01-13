using System.Runtime.InteropServices;

public static class WinAPI
{
    public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    public const uint MOUSEEVENTF_LEFTUP = 0x0004;

    [DllImport("user32.dll")]
    public static extern void mouse_event(
        uint dwFlags,
        uint dx,
        uint dy,
        uint dwData,
        int dwExtraInfo
    );

    [DllImport("user32.dll")]
    public static extern short GetAsyncKeyState(int vKey);
}
