using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public class RoundedProgressBar : Control
{
    // Private fields
    private int _value = 50;
    private int _minimum = 0;
    private int _maximum = 100;
    private int _borderRadius = 10;
    private int _animationSpeed = 50;
    private Timer animationTimer;
    private float animatedValue;
    private bool _showGlow = true;
    private bool _showStripes = false;
    private bool _isMarquee = false;
    private int _marqueePosition = 0;
    private Color _progressColor1 = Color.FromArgb(0, 120, 215); // Modern blue
    private Color _progressColor2 = Color.FromArgb(0, 170, 255); // Lighter blue
    private Color _backgroundColor = Color.FromArgb(240, 240, 240);
    private Color _borderColor = Color.FromArgb(200, 200, 200);
    private ProgressBarStyle _style = ProgressBarStyle.Continuous;
    private float _gradientAngle = 45f;
    private bool _showShadow = true;
    private int _shadowDepth = 3;

    // New property for external label
    private Label _percentageLabel;

    // Events
    public event EventHandler ValueChanged;

    public RoundedProgressBar()
    {
        this.DoubleBuffered = true;
        this.ResizeRedraw = true;
        this.MinimumSize = new Size(100, 20);
        this.Height = 30;
        this.Width = 300;

        // Setup animation timer for smooth transitions
        animationTimer = new Timer();
        animationTimer.Interval = _animationSpeed;
        animationTimer.Tick += AnimationTimer_Tick;

        animatedValue = _value;
    }

    // Properties
    [Category("Behavior")]
    [Description("The current value of the progress bar")]
    public int Value
    {
        get { return _value; }
        set
        {
            if (value < _minimum) value = _minimum;
            if (value > _maximum) value = _maximum;

            if (_value != value)
            {
                _value = value;
                StartAnimation();
                OnValueChanged(EventArgs.Empty);

                // Update external label if attached
                if (_percentageLabel != null)
                {
                    UpdateExternalLabel();
                }
            }
        }
    }

    [Category("Behavior")]
    [Description("The minimum value of the progress bar")]
    public int Minimum
    {
        get { return _minimum; }
        set
        {
            _minimum = value;
            if (_value < _minimum) _value = _minimum;
            if (_maximum < _minimum) _maximum = _minimum;
            Invalidate();

            // Update external label if attached
            if (_percentageLabel != null)
            {
                UpdateExternalLabel();
            }
        }
    }

    [Category("Behavior")]
    [Description("The maximum value of the progress bar")]
    public int Maximum
    {
        get { return _maximum; }
        set
        {
            _maximum = value;
            if (_value > _maximum) _value = _maximum;
            if (_maximum < _minimum) _minimum = _maximum;
            Invalidate();

            // Update external label if attached
            if (_percentageLabel != null)
            {
                UpdateExternalLabel();
            }
        }
    }

    [Category("Appearance")]
    [Description("The border radius of the progress bar")]
    public int BorderRadius
    {
        get { return _borderRadius; }
        set { _borderRadius = Math.Max(0, value); Invalidate(); }
    }

    [Category("Appearance")]
    [Description("The first color of the progress gradient")]
    public Color ProgressColor1
    {
        get { return _progressColor1; }
        set { _progressColor1 = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("The second color of the progress gradient")]
    public Color ProgressColor2
    {
        get { return _progressColor2; }
        set { _progressColor2 = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("The background color of the progress bar")]
    public Color BackgroundColor
    {
        get { return _backgroundColor; }
        set { _backgroundColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("The border color of the progress bar")]
    public Color BorderColor
    {
        get { return _borderColor; }
        set { _borderColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Show glow effect on the progress")]
    public bool ShowGlow
    {
        get { return _showGlow; }
        set { _showGlow = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Show striped pattern on the progress")]
    public bool ShowStripes
    {
        get { return _showStripes; }
        set { _showStripes = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Show shadow effect")]
    public bool ShowShadow
    {
        get { return _showShadow; }
        set { _showShadow = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("The depth of the shadow effect")]
    public int ShadowDepth
    {
        get { return _shadowDepth; }
        set { _shadowDepth = Math.Max(0, Math.Min(10, value)); Invalidate(); }
    }

    [Category("Behavior")]
    [Description("The style of the progress bar")]
    public ProgressBarStyle Style
    {
        get { return _style; }
        set
        {
            _style = value;
            _isMarquee = (value == ProgressBarStyle.Marquee);
            if (_isMarquee)
            {
                animationTimer.Interval = 30;
                animationTimer.Start();
            }
            Invalidate();
        }
    }

    [Category("Behavior")]
    [Description("The speed of animations in milliseconds")]
    public int AnimationSpeed
    {
        get { return _animationSpeed; }
        set
        {
            _animationSpeed = Math.Max(10, Math.Min(500, value));
            animationTimer.Interval = _animationSpeed;
        }
    }

    [Category("Appearance")]
    [Description("The angle of the gradient fill")]
    public float GradientAngle
    {
        get { return _gradientAngle; }
        set { _gradientAngle = value; Invalidate(); }
    }

    [Category("Behavior")]
    [Description("External label to display percentage")]
    public Label PercentageLabel
    {
        get { return _percentageLabel; }
        set
        {
            _percentageLabel = value;
            if (_percentageLabel != null)
            {
                UpdateExternalLabel();
            }
        }
    }

    // Public method to get current percentage
    public float GetPercentage()
    {
        return ((_value - _minimum) * 100f) / (_maximum - _minimum);
    }

    // Protected methods
    protected virtual void OnValueChanged(EventArgs e)
    {
        ValueChanged?.Invoke(this, e);
    }

    private void UpdateExternalLabel()
    {
        if (_percentageLabel != null && !_isMarquee)
        {
            float percentage = GetPercentage();
            _percentageLabel.Text = $"{percentage:F0}%";
        }
        else if (_percentageLabel != null && _isMarquee)
        {
            _percentageLabel.Text = "Waiting...";
        }
    }

    private void StartAnimation()
    {
        if (!animationTimer.Enabled)
        {
            animationTimer.Start();
        }
    }

    private void AnimationTimer_Tick(object sender, EventArgs e)
    {
        if (_isMarquee)
        {
            // Marquee animation
            _marqueePosition = (_marqueePosition + 5) % (Width * 2);
            Invalidate();
            return;
        }

        // Smooth value transition
        float targetValue = _value;
        float diff = targetValue - animatedValue;

        if (Math.Abs(diff) < 0.5f)
        {
            animatedValue = targetValue;
            animationTimer.Stop();
        }
        else
        {
            animatedValue += diff * 0.3f;
        }

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;

        if (_showShadow)
        {
            DrawShadow(e.Graphics);
        }

        DrawBackground(e.Graphics);
        DrawProgress(e.Graphics);

        if (_showGlow && !_isMarquee)
        {
            DrawGlow(e.Graphics);
        }

        DrawBorder(e.Graphics);
    }

    private void DrawShadow(Graphics g)
    {
        if (_shadowDepth <= 0) return;

        Rectangle shadowRect = new Rectangle(
            _shadowDepth,
            _shadowDepth,
            this.Width - _shadowDepth * 2,
            this.Height - _shadowDepth
        );

        using (GraphicsPath path = GetRoundedRect(shadowRect, _borderRadius))
        using (PathGradientBrush brush = new PathGradientBrush(path))
        {
            brush.CenterColor = Color.FromArgb(60, 0, 0, 0);
            brush.SurroundColors = new Color[] { Color.Transparent };
            brush.FocusScales = new PointF(0.1f, 0.1f);

            g.FillPath(brush, path);
        }
    }

    private void DrawBackground(Graphics g)
    {
        Rectangle backgroundRect = new Rectangle(0, 0, this.Width, this.Height);

        using (GraphicsPath path = GetRoundedRect(backgroundRect, _borderRadius))
        using (SolidBrush brush = new SolidBrush(_backgroundColor))
        {
            g.FillPath(brush, path);
        }

        // Add subtle inner shadow for depth
        using (GraphicsPath path = GetRoundedRect(backgroundRect, _borderRadius))
        using (Pen innerShadowPen = new Pen(Color.FromArgb(30, 0, 0, 0), 1))
        {
            g.DrawPath(innerShadowPen, path);
        }
    }

    private void DrawProgress(Graphics g)
    {
        if (_isMarquee)
        {
            DrawMarquee(g);
            return;
        }

        float progressPercent = (animatedValue - _minimum) / (_maximum - _minimum);
        int progressWidth = (int)(this.Width * progressPercent);

        if (progressWidth <= 0) return;

        Rectangle progressRect = new Rectangle(0, 0, progressWidth, this.Height);

        using (GraphicsPath path = GetRoundedRect(progressRect, _borderRadius))
        {
            // Draw gradient fill
            using (LinearGradientBrush brush = new LinearGradientBrush(
                progressRect, _progressColor1, _progressColor2, _gradientAngle))
            {
                g.FillPath(brush, path);
            }

            // Draw stripes if enabled
            if (_showStripes)
            {
                DrawStripes(g, progressRect);
            }

            // Add highlight at the top
            Rectangle highlightRect = new Rectangle(0, 0, progressWidth, this.Height / 3);
            using (LinearGradientBrush highlightBrush = new LinearGradientBrush(
                highlightRect,
                Color.FromArgb(80, 255, 255, 255),
                Color.FromArgb(0, 255, 255, 255),
                90))
            {
                g.FillRectangle(highlightBrush, highlightRect);
            }
        }
    }

    private void DrawMarquee(Graphics g)
    {
        int marqueeWidth = this.Width / 3;
        int startX = _marqueePosition - marqueeWidth;

        Rectangle marqueeRect = new Rectangle(startX, 0, marqueeWidth, this.Height);

        using (GraphicsPath path = GetRoundedRect(marqueeRect, _borderRadius))
        {
            using (LinearGradientBrush brush = new LinearGradientBrush(
                marqueeRect, _progressColor1, _progressColor2, _gradientAngle))
            {
                brush.SetSigmaBellShape(0.5f);
                g.FillPath(brush, path);
            }

            // Add highlight
            Rectangle highlightRect = new Rectangle(startX, 0, marqueeWidth, this.Height / 3);
            using (LinearGradientBrush highlightBrush = new LinearGradientBrush(
                highlightRect,
                Color.FromArgb(100, 255, 255, 255),
                Color.FromArgb(0, 255, 255, 255),
                90))
            {
                g.FillRectangle(highlightBrush, highlightRect);
            }
        }
    }

    private void DrawStripes(Graphics g, Rectangle progressRect)
    {
        int stripeWidth = 8;
        int stripeSpacing = 4;
        Color stripeColor = Color.FromArgb(40, 255, 255, 255);

        using (SolidBrush stripeBrush = new SolidBrush(stripeColor))
        {
            for (int x = -stripeWidth; x < progressRect.Width + stripeWidth; x += stripeWidth + stripeSpacing)
            {
                Point[] stripePoints = new Point[]
                {
                    new Point(x, 0),
                    new Point(x + stripeWidth, 0),
                    new Point(x, progressRect.Height),
                    new Point(x - stripeWidth, progressRect.Height)
                };

                g.FillPolygon(stripeBrush, stripePoints);
            }
        }
    }

    private void DrawGlow(Graphics g)
    {
        float progressPercent = (animatedValue - _minimum) / (_maximum - _minimum);
        int progressWidth = (int)(this.Width * progressPercent);

        if (progressWidth <= 0) return;

        Rectangle glowRect = new Rectangle(
            progressWidth - 20,
            0,
            40,
            this.Height
        );

        using (GraphicsPath path = GetRoundedRect(glowRect, _borderRadius))
        using (PathGradientBrush brush = new PathGradientBrush(path))
        {
            brush.CenterColor = Color.FromArgb(100, 255, 255, 255);
            brush.SurroundColors = new Color[] { Color.Transparent };
            brush.FocusScales = new PointF(0.2f, 0.5f);

            g.FillPath(brush, path);
        }
    }

    private void DrawBorder(Graphics g)
    {
        using (GraphicsPath path = GetRoundedRect(this.ClientRectangle, _borderRadius))
        using (Pen borderPen = new Pen(_borderColor, 1))
        {
            g.DrawPath(borderPen, path);
        }
    }

    private GraphicsPath GetRoundedRect(Rectangle rect, int radius)
    {
        GraphicsPath path = new GraphicsPath();

        if (radius <= 0)
        {
            path.AddRectangle(rect);
            return path;
        }

        int diameter = radius * 2;
        Rectangle arcRect = new Rectangle(rect.Location, new Size(diameter, diameter));

        // Top left arc
        path.AddArc(arcRect, 180, 90);

        // Top right arc
        arcRect.X = rect.Right - diameter;
        path.AddArc(arcRect, 270, 90);

        // Bottom right arc
        arcRect.Y = rect.Bottom - diameter;
        path.AddArc(arcRect, 0, 90);

        // Bottom left arc
        arcRect.X = rect.Left;
        path.AddArc(arcRect, 90, 90);

        path.CloseFigure();
        return path;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (this.Height < 20) this.Height = 20;
    }

    // Public methods
    public void Increment(int value)
    {
        Value += value;
    }

    public void Decrement(int value)
    {
        Value -= value;
    }

    public void PerformStep()
    {
        Value += 1;
    }

    public void Reset()
    {
        Value = _minimum;
        animatedValue = _minimum;
        Invalidate();
    }

    public void SetProgressSmooth(int targetValue)
    {
        Value = targetValue;
    }
}

// Progress bar style enum
public enum ProgressBarStyle
{
    Continuous,
    Marquee
}