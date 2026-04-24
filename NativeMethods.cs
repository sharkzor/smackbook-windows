using System.Runtime.InteropServices;

static class NativeMethods
{
    [DllImport("user32.dll")] public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, nint dwExtraInfo);

    public const byte VK_LWIN    = 0x5B;
    public const byte VK_CONTROL = 0x11;
    public const byte VK_LEFT    = 0x25;
    public const byte VK_RIGHT   = 0x27;
    public const uint KEYEVENTF_KEYUP = 0x0002;

    public static void SwitchDesktop(bool toRight)
    {
        byte arrow = toRight ? VK_RIGHT : VK_LEFT;
        keybd_event(VK_LWIN,    0, 0, 0);
        keybd_event(VK_CONTROL, 0, 0, 0);
        keybd_event(arrow,      0, 0, 0);
        keybd_event(arrow,      0, KEYEVENTF_KEYUP, 0);
        keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYUP, 0);
        keybd_event(VK_LWIN,    0, KEYEVENTF_KEYUP, 0);
    }
}
