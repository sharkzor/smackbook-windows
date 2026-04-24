using Windows.Devices.Sensors;

// ── Load persisted settings ───────────────────────────────────────────────────
var settings = Settings.Load();
SmackDetector.Threshold = settings.Threshold;

// ── Tray application ─────────────────────────────────────────────────────────
Application.EnableVisualStyles();
Application.SetCompatibleTextRenderingDefault(false);

var icon = TrayIconHelper.Create();
var trayIcon = new NotifyIcon
{
    Text    = "SmackBook – smack left/right to switch desktops",
    Visible = true,
    Icon    = icon,
};

var menu = new ContextMenuStrip();

// ── Enable / Disable toggle ───────────────────────────────────────────────────
var enabledItem = new ToolStripMenuItem("Enabled") { Checked = true, CheckOnClick = true };
enabledItem.CheckedChanged += (_, _) =>
{
    SmackDetector.Paused = !enabledItem.Checked;
    trayIcon.Text = enabledItem.Checked
        ? "SmackBook – smack left/right to switch desktops"
        : "SmackBook – PAUSED";
    trayIcon.ShowBalloonTip(1200, "SmackBook",
        enabledItem.Checked ? "Smack detection enabled." : "Smack detection paused.",
        ToolTipIcon.Info);
};
menu.Items.Add(enabledItem);
menu.Items.Add(new ToolStripSeparator());

// ── Sensitivity presets ───────────────────────────────────────────────────────
// Values:  Low = 0.05 G  |  Medium = 0.10 G (default)  |  High = 0.30 G
// "Medium" is also updated by Calibrate, so we keep a reference to it.
var sensitivityItems = new List<ToolStripMenuItem>();
ToolStripMenuItem? mediumItem = null;

void SetSensitivity(ToolStripMenuItem selected, double value)
{
    SmackDetector.Threshold = value;
    settings.Threshold = value;
    settings.Save();
    foreach (var s in sensitivityItems) s.Checked = false;
    selected.Checked = true;
}

ToolStripMenuItem AddSensitivity(string label, double value, bool isDefault = false)
{
    var item = new ToolStripMenuItem(label) { Checked = isDefault };
    item.Click += (_, _) =>
    {
        SetSensitivity(item, value);
        trayIcon.ShowBalloonTip(1500, "SmackBook", $"Sensitivity: {label.Trim()}", ToolTipIcon.Info);
    };
    sensitivityItems.Add(item);
    menu.Items.Add(item);
    return item;
}

menu.Items.Add(new ToolStripMenuItem("Sensitivity:") { Enabled = false });
var lowItem  = AddSensitivity("  Low",    0.05);
mediumItem   = AddSensitivity("  Medium (default)", 0.10);
var highItem = AddSensitivity("  High",   0.30);

// Restore checkmark to whichever preset matches the saved threshold,
// or mark Medium as active (it already holds the saved value).
var presetMatch = settings.Threshold switch {
    0.05 => lowItem,
    0.30 => highItem,
    _    => mediumItem,  // includes calibrated values stored in Medium
};
if (settings.Threshold != 0.10 && presetMatch == mediumItem)
    mediumItem.Text = $"  Medium (calibrated: {settings.Threshold:0.0000} G)";
presetMatch.Checked = true;

menu.Items.Add(new ToolStripSeparator());

// ── Calibrate ────────────────────────────────────────────────────────────────
var calibrateItem = new ToolStripMenuItem("Calibrate…");
calibrateItem.Click += (_, _) =>
{
    var form = new CalibrationForm();
    form.FormClosed += (_, _) =>
    {
        // If calibration produced a value, store it in the Medium slot
        if (form.CalibrationResult is double calibrated)
        {
            mediumItem!.Text = $"  Medium (calibrated: {calibrated:0.0000} G)";
            SetSensitivity(mediumItem, calibrated);
            trayIcon.ShowBalloonTip(2000, "SmackBook",
                $"Calibrated threshold {calibrated:0.0000} G applied as Medium.", ToolTipIcon.Info);
        }
    };
    form.ShowDialog();
};
menu.Items.Add(calibrateItem);
menu.Items.Add(new ToolStripSeparator());

var quitItem = new ToolStripMenuItem("Quit SmackBook");
quitItem.Click += (_, _) => Application.Exit();
menu.Items.Add(quitItem);

trayIcon.ContextMenuStrip = menu;

// ── Wire up the accelerometer ─────────────────────────────────────────────────
var accel = Accelerometer.GetDefault();
if (accel is null)
{
    MessageBox.Show(
        "No accelerometer found on this device.\nSmackBook cannot start.",
        "SmackBook", MessageBoxButtons.OK, MessageBoxIcon.Error);
    return;
}

accel.ReportInterval = Math.Max(accel.MinimumReportInterval, 16u); // ~60 Hz
accel.ReadingChanged += (_, e) => SmackDetector.OnReading(e.Reading.AccelerationX);

trayIcon.ShowBalloonTip(2000, "SmackBook running 🎉",
    "Smack left or right to switch virtual desktops. Right-click to adjust sensitivity.", ToolTipIcon.Info);

Application.Run();

trayIcon.Visible = false;
icon.Dispose();

