static class SmackDetector
{
    public static double Threshold  = 0.1;  // default = Medium
    public static int    CooldownMs = 800;
    public static bool   Paused     = false;

    private static DateTime _lastSmack = DateTime.MinValue;

    public static void OnReading(double x)
    {
        if (Paused) return;
        if (Math.Abs(x) < Threshold) return;
        if ((DateTime.UtcNow - _lastSmack).TotalMilliseconds < CooldownMs) return;

        _lastSmack = DateTime.UtcNow;
        NativeMethods.SwitchDesktop(toRight: x > 0);
    }
}
