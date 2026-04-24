using System.Drawing;
using System.Drawing.Drawing2D;
using Windows.Devices.Sensors;

class CalibrationForm : Form
{
    // Envelope follower: a reading must exceed this to start tracking a peak
    const double MIN_PEAK_G = 0.03;
    // Scale of the live bar (±G)
    const double BAR_SCALE  = 1.5;

    private readonly Accelerometer? _accel;
    private bool   _recording;
    private double _currentX;
    private double _eventMax;
    private bool   _inEvent;
    private readonly List<double> _peaks = new();
    private double _suggestedThreshold   = double.NaN;
    private DateTime _lastPeakTime       = DateTime.MinValue;

    /// Set after the user clicks "Apply & Close". Null means calibration was cancelled.
    public double? CalibrationResult { get; private set; }

    // Controls
    private Panel  _barPanel  = null!;
    private Label  _xLabel    = null!;
    private Button _recordBtn = null!;
    private Label  _statusLabel = null!;
    private Button _applyBtn  = null!;

    public CalibrationForm()
    {
        Text            = "SmackBook – Calibration";
        Size            = new Size(420, 320);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox     = false;
        MinimizeBox     = false;
        StartPosition   = FormStartPosition.CenterScreen;
        BackColor       = Color.White;

        BuildUI();

        _accel = Accelerometer.GetDefault();
        if (_accel is not null)
        {
            _accel.ReportInterval  = Math.Max(_accel.MinimumReportInterval, 16u);
            _accel.ReadingChanged += OnReading;
        }

        // Pause desktop-switching while calibrating
        SmackDetector.Paused = true;
        FormClosed += (_, _) =>
        {
            if (_accel is not null) _accel.ReadingChanged -= OnReading;
            SmackDetector.Paused = false;
        };
    }

    private void BuildUI()
    {
        var layout = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            Padding     = new Padding(16),
            RowCount    = 6,
            ColumnCount = 1,
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // instructions
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));  // live bar
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // x value label
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // record button
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // results
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // bottom buttons

        var instructions = new Label
        {
            Text      = "Click Start, then smack the left and right sides of your\nlaptop several times, then click Stop.",
            AutoSize  = true,
            ForeColor = Color.FromArgb(60, 60, 60),
            Margin    = new Padding(0, 0, 0, 10),
        };
        layout.Controls.Add(instructions, 0, 0);

        _barPanel = new Panel { Dock = DockStyle.Fill };
        _barPanel.Paint += DrawBar;
        layout.Controls.Add(_barPanel, 0, 1);

        _xLabel = new Label
        {
            Text      = "X:  0.000 G",
            AutoSize  = true,
            ForeColor = Color.FromArgb(80, 80, 80),
            Margin    = new Padding(0, 4, 0, 8),
            Font      = new Font("Consolas", 9f),
        };
        layout.Controls.Add(_xLabel, 0, 2);

        _recordBtn = new Button
        {
            Text      = "▶  Start Recording",
            AutoSize  = true,
            BackColor = Color.FromArgb(25, 105, 210),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Padding   = new Padding(6, 3, 6, 3),
        };
        _recordBtn.FlatAppearance.BorderSize = 0;
        _recordBtn.Click += ToggleRecording;
        layout.Controls.Add(_recordBtn, 0, 3);

        _statusLabel = new Label
        {
            Text      = "Ready — click Start and smack away!",
            AutoSize  = false,
            Dock      = DockStyle.Fill,
            ForeColor = Color.FromArgb(60, 60, 60),
            Margin    = new Padding(0, 8, 0, 4),
        };
        layout.Controls.Add(_statusLabel, 0, 4);

        var btnPanel = new FlowLayoutPanel
        {
            Dock          = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize      = true,
            Margin        = new Padding(0),
        };
        var cancelBtn = new Button
        {
            Text      = "Cancel",
            FlatStyle = FlatStyle.Flat,
            AutoSize  = true,
            Padding   = new Padding(6, 3, 6, 3),
        };
        cancelBtn.Click += (_, _) => Close();

        _applyBtn = new Button
        {
            Text      = "Apply & Close",
            Enabled   = false,
            FlatStyle = FlatStyle.Flat,
            AutoSize  = true,
            Padding   = new Padding(6, 3, 6, 3),
            BackColor = Color.FromArgb(25, 140, 80),
            ForeColor = Color.White,
        };
        _applyBtn.FlatAppearance.BorderSize = 0;
        _applyBtn.Click += ApplyAndClose;

        btnPanel.Controls.AddRange(new Control[] { cancelBtn, _applyBtn });
        layout.Controls.Add(btnPanel, 0, 5);

        Controls.Add(layout);
    }

    private void ToggleRecording(object? s, EventArgs e)
    {
        if (!_recording)
        {
            _peaks.Clear();
            _inEvent  = false;
            _eventMax = 0;
            _recording = true;
            _recordBtn.Text      = "■  Stop Recording";
            _recordBtn.BackColor = Color.FromArgb(200, 60, 40);
            _statusLabel.Text    = "Recording…  smack left and right several times!";
            _applyBtn.Enabled    = false;
        }
        else
        {
            _recording = false;
            _recordBtn.Text      = "▶  Start Recording";
            _recordBtn.BackColor = Color.FromArgb(25, 105, 210);
            FinishCalibration();
        }
    }

    private void OnReading(Accelerometer sender, AccelerometerReadingChangedEventArgs e)
    {
        double x    = e.Reading.AccelerationX;
        double absX = Math.Abs(x);
        _currentX   = x;

        if (_recording)
        {
            if (absX >= MIN_PEAK_G)
            {
                _inEvent = true;
                if (absX > _eventMax) _eventMax = absX;
            }
            else if (_inEvent)
            {
                // Signal returned to baseline — record peak if enough time has passed
                // (prevents counting oscillation bounces as separate smacks)
                if ((DateTime.UtcNow - _lastPeakTime).TotalMilliseconds > 300)
                {
                    _peaks.Add(_eventMax);
                    _lastPeakTime = DateTime.UtcNow;
                }
                _eventMax = 0;
                _inEvent  = false;
            }
        }

        if (!IsHandleCreated || IsDisposed) return;
        BeginInvoke(() =>
        {
            _xLabel.Text = $"X:  {x:+0.000;-0.000} G";
            _barPanel.Invalidate();
            if (_recording)
                _statusLabel.Text = $"Recording…  {_peaks.Count} smack(s) detected so far";
        });
    }

    private void DrawBar(object? s, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = _barPanel.ClientRectangle;

        // Background
        using var bgBrush = new SolidBrush(Color.FromArgb(235, 235, 235));
        g.FillRectangle(bgBrush, r);

        int cx = r.Width / 2;
        int h  = r.Height;

        // Bar
        double clamped  = Math.Max(-BAR_SCALE, Math.Min(BAR_SCALE, _currentX));
        int    barWidth = (int)(Math.Abs(clamped) / BAR_SCALE * cx);
        bool   pos      = clamped >= 0;

        var barColor = _recording
            ? Color.FromArgb(25, 105, 210)
            : Color.FromArgb(160, 160, 200);
        using var barBrush = new SolidBrush(barColor);
        g.FillRectangle(barBrush, pos ? cx : cx - barWidth, 6, barWidth, h - 12);

        // Threshold line (show current or suggested)
        double thr = double.IsNaN(_suggestedThreshold) ? SmackDetector.Threshold : _suggestedThreshold;
        int    tx  = (int)(thr / BAR_SCALE * cx);
        using var thrPen = new Pen(Color.FromArgb(200, 220, 80, 20), 2) { DashStyle = DashStyle.Dash };
        g.DrawLine(thrPen, cx + tx, 2, cx + tx, h - 2);
        g.DrawLine(thrPen, cx - tx, 2, cx - tx, h - 2);

        // Centre line
        using var cPen = new Pen(Color.FromArgb(180, 180, 180), 1);
        g.DrawLine(cPen, cx, 0, cx, h);

        // Edge labels
        using var font      = new Font("Segoe UI", 7.5f);
        using var labelBrush = new SolidBrush(Color.DimGray);
        g.DrawString("◀ LEFT", font, labelBrush, 4, h / 2 - 7);
        var rightLabel = "RIGHT ▶";
        var sz = g.MeasureString(rightLabel, font);
        g.DrawString(rightLabel, font, labelBrush, r.Width - sz.Width - 4, h / 2 - 7);
    }

    private void FinishCalibration()
    {
        if (_peaks.Count == 0)
        {
            _statusLabel.Text = "No smacks detected. Try again — tap the side of your laptop.";
            return;
        }

        double minPeak = _peaks.Min();
        _suggestedThreshold = Math.Round(minPeak * 0.7, 4);

        _statusLabel.Text =
            $"✔  Detected {_peaks.Count} smack(s)\n" +
            $"    Weakest peak:  {minPeak:0.0000} G\n" +
            $"    Suggested threshold:  {_suggestedThreshold:0.0000} G\n\n" +
            $"Click \"Apply & Close\" to use this threshold.";
        _applyBtn.Enabled = true;
        _barPanel.Invalidate();
    }

    private void ApplyAndClose(object? s, EventArgs e)
    {
        CalibrationResult = _suggestedThreshold;
        Close();
    }
}
