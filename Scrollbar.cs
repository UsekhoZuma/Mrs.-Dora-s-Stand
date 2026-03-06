using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public class AestheticScrollBar : Control
{
    // Private fields
    private int _value = 0;
    private int _minimum = 0;
    private int _maximum = 100;
    private int _largeChange = 10;
    private int _smallChange = 1;
    private int _thumbSize = 30;
    private int _thumbMinSize = 20;
    private bool _autoThumbSize = true;
    private Orientation _orientation = Orientation.Vertical;

    // Animation fields
    private Timer animationTimer;
    private float hoverAnimation = 0;
    private float thumbAnimation = 0;
    private bool isThumbHovered = false;
    private bool isThumbDragging = false;
    private bool isUpArrowHovered = false;
    private bool isDownArrowHovered = false;
    private Point dragStartPoint;
    private int dragStartValue;

    // Colors - all editable
    private Color _backgroundColor = Color.Transparent;
    private Color _trackColor = Color.FromArgb(40, 0, 0, 0); // Semi-transparent black
    private Color _thumbColor = Color.FromArgb(180, 180, 180, 180);
    private Color _thumbHoverColor = Color.FromArgb(220, 160, 160, 160);
    private Color _thumbActiveColor = Color.FromArgb(255, 100, 149, 237); // Cornflower Blue
    private Color _arrowColor = Color.FromArgb(180, 100, 100, 100);
    private Color _arrowHoverColor = Color.FromArgb(255, 52, 152, 219);
    private Color _borderColor = Color.FromArgb(80, 100, 100, 100);
    private Color _arrowBackgroundColor = Color.Transparent;

    // Gradient options
    private bool _useGradient = true;
    private bool _showArrows = true;
    private bool _showBorder = true;

    // Events
    public event EventHandler Scroll;
    public event EventHandler ValueChanged;

    public AestheticScrollBar()
    {
        this.DoubleBuffered = true;
        this.ResizeRedraw = true;
        this.SetStyle(ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
        this.TabStop = true;
        this.Width = 20;
        this.Height = 200;
        this.BackColor = Color.Transparent; // Start with transparent background

        // Setup animation timer for smooth transitions
        animationTimer = new Timer();
        animationTimer.Interval = 16; // ~60 FPS
        animationTimer.Tick += AnimationTimer_Tick;
        animationTimer.Start();
    }

    // Properties
    [Category("Behavior")]
    [Description("The current value of the scrollbar")]
    public int Value
    {
        get { return _value; }
        set
        {
            value = Math.Max(_minimum, Math.Min(_maximum, value));
            if (_value != value)
            {
                _value = value;
                OnValueChanged(EventArgs.Empty);
                OnScroll(EventArgs.Empty);
                Invalidate();
            }
        }
    }

    [Category("Behavior")]
    [Description("The minimum value of the scrollbar")]
    public int Minimum
    {
        get { return _minimum; }
        set
        {
            _minimum = value;
            if (_value < _minimum) _value = _minimum;
            if (_maximum < _minimum) _maximum = _minimum;
            Invalidate();
        }
    }

    [Category("Behavior")]
    [Description("The maximum value of the scrollbar")]
    public int Maximum
    {
        get { return _maximum; }
        set
        {
            _maximum = value;
            if (_value > _maximum) _value = _maximum;
            if (_maximum < _minimum) _minimum = _maximum;
            Invalidate();
        }
    }

    [Category("Behavior")]
    [Description("The amount to change when scrolling large")]
    public int LargeChange
    {
        get { return _largeChange; }
        set { _largeChange = Math.Max(1, value); Invalidate(); }
    }

    [Category("Behavior")]
    [Description("The amount to change when scrolling small")]
    public int SmallChange
    {
        get { return _smallChange; }
        set { _smallChange = Math.Max(1, value); }
    }

    [Category("Appearance")]
    [Description("The orientation of the scrollbar")]
    public Orientation Orientation
    {
        get { return _orientation; }
        set
        {
            _orientation = value;
            if (_orientation == Orientation.Vertical)
            {
                this.Width = 20;
                this.Height = 200;
            }
            else
            {
                this.Width = 200;
                this.Height = 20;
            }
            Invalidate();
        }
    }

    [Category("Appearance")]
    [Description("Background color of the control")]
    public override Color BackColor
    {
        get { return base.BackColor; }
        set
        {
            base.BackColor = value;
            _backgroundColor = value;
            Invalidate();
        }
    }

    [Category("Appearance")]
    [Description("Track/background color")]
    public Color TrackColor
    {
        get { return _trackColor; }
        set { _trackColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Thumb color")]
    public Color ThumbColor
    {
        get { return _thumbColor; }
        set { _thumbColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Thumb hover color")]
    public Color ThumbHoverColor
    {
        get { return _thumbHoverColor; }
        set { _thumbHoverColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Thumb active/dragging color")]
    public Color ThumbActiveColor
    {
        get { return _thumbActiveColor; }
        set { _thumbActiveColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Arrow color")]
    public Color ArrowColor
    {
        get { return _arrowColor; }
        set { _arrowColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Arrow hover color")]
    public Color ArrowHoverColor
    {
        get { return _arrowHoverColor; }
        set { _arrowHoverColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Arrow background color")]
    public Color ArrowBackgroundColor
    {
        get { return _arrowBackgroundColor; }
        set { _arrowBackgroundColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Border color")]
    public Color BorderColor
    {
        get { return _borderColor; }
        set { _borderColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Use gradient on thumb")]
    public bool UseGradient
    {
        get { return _useGradient; }
        set { _useGradient = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Show arrow buttons")]
    public bool ShowArrows
    {
        get { return _showArrows; }
        set { _showArrows = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Show border")]
    public bool ShowBorder
    {
        get { return _showBorder; }
        set { _showBorder = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Automatically size thumb based on content")]
    public bool AutoThumbSize
    {
        get { return _autoThumbSize; }
        set { _autoThumbSize = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Fixed thumb size (when AutoThumbSize is false)")]
    public int ThumbSize
    {
        get { return _thumbSize; }
        set { _thumbSize = Math.Max(_thumbMinSize, value); Invalidate(); }
    }

    // Protected methods
    protected virtual void OnScroll(EventArgs e)
    {
        Scroll?.Invoke(this, e);
    }

    protected virtual void OnValueChanged(EventArgs e)
    {
        ValueChanged?.Invoke(this, e);
    }

    private void AnimationTimer_Tick(object sender, EventArgs e)
    {
        // Smooth hover animations
        float targetHover = isThumbHovered ? 1 : 0;
        hoverAnimation += (targetHover - hoverAnimation) * 0.2f;

        float targetThumb = isThumbDragging ? 1 : 0;
        thumbAnimation += (targetThumb - thumbAnimation) * 0.2f;

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;

        // Clear with transparent background
        e.Graphics.Clear(_backgroundColor);

        if (_orientation == Orientation.Vertical)
        {
            PaintVertical(e.Graphics);
        }
        else
        {
            PaintHorizontal(e.Graphics);
        }
    }

    private void PaintVertical(Graphics g)
    {
        // Calculate available track area (excluding arrows)
        int arrowSize = _showArrows ? this.Width : 0;
        int trackTop = _showArrows ? arrowSize : 0;
        int trackBottom = _showArrows ? this.Height - arrowSize : this.Height;
        int trackHeight = trackBottom - trackTop;

        // Draw track background
        if (_trackColor.A > 0)
        {
            Rectangle trackRect = new Rectangle(0, trackTop, this.Width, trackHeight);
            using (SolidBrush trackBrush = new SolidBrush(_trackColor))
            {
                g.FillRectangle(trackBrush, trackRect);
            }
        }

        // Draw top arrow if enabled
        if (_showArrows)
        {
            Rectangle topArrowRect = new Rectangle(0, 0, this.Width, this.Width);
            DrawArrow(g, topArrowRect, true, isUpArrowHovered);
        }

        // Draw bottom arrow if enabled
        if (_showArrows)
        {
            Rectangle bottomArrowRect = new Rectangle(0, this.Height - this.Width, this.Width, this.Width);
            DrawArrow(g, bottomArrowRect, false, isDownArrowHovered);
        }

        // Calculate thumb position
        int thumbTop = GetThumbPosition(arrowSize);
        int thumbHeight = GetThumbSize(arrowSize);

        if (thumbHeight > 0)
        {
            Rectangle thumbRect = new Rectangle(2, thumbTop, this.Width - 4, thumbHeight);

            // Draw thumb with effects
            DrawThumb(g, thumbRect);
        }

        // Draw border if enabled
        if (_showBorder && _borderColor.A > 0)
        {
            using (Pen borderPen = new Pen(_borderColor, 1))
            {
                g.DrawRectangle(borderPen, 0, 0, this.Width - 1, this.Height - 1);
            }
        }
    }

    private void PaintHorizontal(Graphics g)
    {
        // Calculate available track area (excluding arrows)
        int arrowSize = _showArrows ? this.Height : 0;
        int trackLeft = _showArrows ? arrowSize : 0;
        int trackRight = _showArrows ? this.Width - arrowSize : this.Width;
        int trackWidth = trackRight - trackLeft;

        // Draw track background
        if (_trackColor.A > 0)
        {
            Rectangle trackRect = new Rectangle(trackLeft, 0, trackWidth, this.Height);
            using (SolidBrush trackBrush = new SolidBrush(_trackColor))
            {
                g.FillRectangle(trackBrush, trackRect);
            }
        }

        // Draw left arrow if enabled
        if (_showArrows)
        {
            Rectangle leftArrowRect = new Rectangle(0, 0, this.Height, this.Height);
            DrawHorizontalArrow(g, leftArrowRect, true, isUpArrowHovered);
        }

        // Draw right arrow if enabled
        if (_showArrows)
        {
            Rectangle rightArrowRect = new Rectangle(this.Width - this.Height, 0, this.Height, this.Height);
            DrawHorizontalArrow(g, rightArrowRect, false, isDownArrowHovered);
        }

        // Calculate thumb position
        int thumbLeft = GetHorizontalThumbPosition(arrowSize);
        int thumbWidth = GetHorizontalThumbSize(arrowSize);

        if (thumbWidth > 0)
        {
            Rectangle thumbRect = new Rectangle(thumbLeft, 2, thumbWidth, this.Height - 4);

            // Draw thumb with effects
            DrawHorizontalThumb(g, thumbRect);
        }

        // Draw border if enabled
        if (_showBorder && _borderColor.A > 0)
        {
            using (Pen borderPen = new Pen(_borderColor, 1))
            {
                g.DrawRectangle(borderPen, 0, 0, this.Width - 1, this.Height - 1);
            }
        }
    }

    private void DrawArrow(Graphics g, Rectangle rect, bool up, bool hovered)
    {
        // Draw arrow background if not transparent
        if (_arrowBackgroundColor.A > 0)
        {
            Color bgColor = hovered ? LightenColor(_arrowBackgroundColor, 30) : _arrowBackgroundColor;
            using (SolidBrush bgBrush = new SolidBrush(bgColor))
            {
                g.FillRectangle(bgBrush, rect);
            }
        }

        // Draw arrow
        int arrowSize = 6;
        Point[] arrowPoints;

        if (up)
        {
            arrowPoints = new Point[]
            {
                new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2 - arrowSize / 2),
                new Point(rect.X + rect.Width / 2 - arrowSize, rect.Y + rect.Height / 2 + arrowSize / 2),
                new Point(rect.X + rect.Width / 2 + arrowSize, rect.Y + rect.Height / 2 + arrowSize / 2)
            };
        }
        else
        {
            arrowPoints = new Point[]
            {
                new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2 + arrowSize / 2),
                new Point(rect.X + rect.Width / 2 - arrowSize, rect.Y + rect.Height / 2 - arrowSize / 2),
                new Point(rect.X + rect.Width / 2 + arrowSize, rect.Y + rect.Height / 2 - arrowSize / 2)
            };
        }

        Color arrowColor = hovered ? _arrowHoverColor : _arrowColor;
        if (arrowColor.A > 0)
        {
            using (SolidBrush arrowBrush = new SolidBrush(arrowColor))
            {
                g.FillPolygon(arrowBrush, arrowPoints);
            }
        }
    }

    private void DrawHorizontalArrow(Graphics g, Rectangle rect, bool left, bool hovered)
    {
        // Draw arrow background if not transparent
        if (_arrowBackgroundColor.A > 0)
        {
            Color bgColor = hovered ? LightenColor(_arrowBackgroundColor, 30) : _arrowBackgroundColor;
            using (SolidBrush bgBrush = new SolidBrush(bgColor))
            {
                g.FillRectangle(bgBrush, rect);
            }
        }

        // Draw arrow
        int arrowSize = 6;
        Point[] arrowPoints;

        if (left)
        {
            arrowPoints = new Point[]
            {
                new Point(rect.X + rect.Width / 2 - arrowSize / 2, rect.Y + rect.Height / 2),
                new Point(rect.X + rect.Width / 2 + arrowSize / 2, rect.Y + rect.Height / 2 - arrowSize),
                new Point(rect.X + rect.Width / 2 + arrowSize / 2, rect.Y + rect.Height / 2 + arrowSize)
            };
        }
        else
        {
            arrowPoints = new Point[]
            {
                new Point(rect.X + rect.Width / 2 + arrowSize / 2, rect.Y + rect.Height / 2),
                new Point(rect.X + rect.Width / 2 - arrowSize / 2, rect.Y + rect.Height / 2 - arrowSize),
                new Point(rect.X + rect.Width / 2 - arrowSize / 2, rect.Y + rect.Height / 2 + arrowSize)
            };
        }

        Color arrowColor = hovered ? _arrowHoverColor : _arrowColor;
        if (arrowColor.A > 0)
        {
            using (SolidBrush arrowBrush = new SolidBrush(arrowColor))
            {
                g.FillPolygon(arrowBrush, arrowPoints);
            }
        }
    }

    private void DrawThumb(Graphics g, Rectangle rect)
    {
        if (rect.Height <= 0 || rect.Width <= 0) return;

        // Blend colors based on animation states
        Color baseColor = isThumbDragging ? _thumbActiveColor :
                         (isThumbHovered ? _thumbHoverColor : _thumbColor);

        float animFactor = Math.Max(hoverAnimation, thumbAnimation);
        Color thumbColor = BlendColor(baseColor, _thumbActiveColor, animFactor);

        // Only draw if color is not transparent
        if (thumbColor.A > 0)
        {
            // Create rounded rectangle for thumb
            using (GraphicsPath path = CreateRoundedRectangle(rect, 4))
            {
                if (_useGradient && thumbColor.A > 0)
                {
                    using (LinearGradientBrush thumbBrush = new LinearGradientBrush(
                        rect,
                        LightenColor(thumbColor, 20),
                        DarkenColor(thumbColor, 20),
                        LinearGradientMode.Vertical))
                    {
                        g.FillPath(thumbBrush, path);
                    }
                }
                else
                {
                    using (SolidBrush thumbBrush = new SolidBrush(thumbColor))
                    {
                        g.FillPath(thumbBrush, path);
                    }
                }

                // Add subtle highlight (semi-transparent)
                Rectangle highlightRect = new Rectangle(rect.X, rect.Y, rect.Width, 2);
                using (LinearGradientBrush highlightBrush = new LinearGradientBrush(
                    highlightRect,
                    Color.FromArgb(80, 255, 255, 255),
                    Color.Transparent,
                    LinearGradientMode.Vertical))
                {
                    g.FillRectangle(highlightBrush, highlightRect);
                }

                // Add grip lines for larger thumbs
                if (rect.Height > 30)
                {
                    using (Pen gripPen = new Pen(Color.FromArgb(60, 255, 255, 255), 1))
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            int y = rect.Y + rect.Height / 2 - 4 + i * 4;
                            g.DrawLine(gripPen, rect.X + 4, y, rect.Right - 4, y);
                        }
                    }
                }
            }
        }
    }

    private void DrawHorizontalThumb(Graphics g, Rectangle rect)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;

        // Blend colors based on animation states
        Color baseColor = isThumbDragging ? _thumbActiveColor :
                         (isThumbHovered ? _thumbHoverColor : _thumbColor);

        float animFactor = Math.Max(hoverAnimation, thumbAnimation);
        Color thumbColor = BlendColor(baseColor, _thumbActiveColor, animFactor);

        // Only draw if color is not transparent
        if (thumbColor.A > 0)
        {
            // Create rounded rectangle for thumb
            using (GraphicsPath path = CreateRoundedRectangle(rect, 4))
            {
                if (_useGradient && thumbColor.A > 0)
                {
                    using (LinearGradientBrush thumbBrush = new LinearGradientBrush(
                        rect,
                        LightenColor(thumbColor, 20),
                        DarkenColor(thumbColor, 20),
                        LinearGradientMode.Horizontal))
                    {
                        g.FillPath(thumbBrush, path);
                    }
                }
                else
                {
                    using (SolidBrush thumbBrush = new SolidBrush(thumbColor))
                    {
                        g.FillPath(thumbBrush, path);
                    }
                }

                // Add subtle highlight
                Rectangle highlightRect = new Rectangle(rect.X, rect.Y, rect.Width, 2);
                using (LinearGradientBrush highlightBrush = new LinearGradientBrush(
                    highlightRect,
                    Color.FromArgb(80, 255, 255, 255),
                    Color.Transparent,
                    LinearGradientMode.Vertical))
                {
                    g.FillRectangle(highlightBrush, highlightRect);
                }

                // Add grip lines for larger thumbs
                if (rect.Width > 30)
                {
                    using (Pen gripPen = new Pen(Color.FromArgb(60, 255, 255, 255), 1))
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            int x = rect.X + rect.Width / 2 - 4 + i * 4;
                            g.DrawLine(gripPen, x, rect.Y + 4, x, rect.Bottom - 4);
                        }
                    }
                }
            }
        }
    }

    private GraphicsPath CreateRoundedRectangle(Rectangle rect, int radius)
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

    private int GetThumbSize(int arrowSize)
    {
        if (!_autoThumbSize)
            return _thumbSize;

        float range = _maximum - _minimum;
        if (range <= 0) return _thumbMinSize;

        int trackHeight = this.Height - 2 * arrowSize;
        float proportion = _largeChange / (range + _largeChange);
        int size = (int)(trackHeight * proportion);

        return Math.Max(_thumbMinSize, Math.Min(trackHeight - 10, size));
    }

    private int GetHorizontalThumbSize(int arrowSize)
    {
        if (!_autoThumbSize)
            return _thumbSize;

        float range = _maximum - _minimum;
        if (range <= 0) return _thumbMinSize;

        int trackWidth = this.Width - 2 * arrowSize;
        float proportion = _largeChange / (range + _largeChange);
        int size = (int)(trackWidth * proportion);

        return Math.Max(_thumbMinSize, Math.Min(trackWidth - 10, size));
    }

    private int GetThumbPosition(int arrowSize)
    {
        float range = _maximum - _minimum;
        if (range <= 0) return arrowSize;

        float proportion = (_value - _minimum) / range;
        int trackHeight = this.Height - 2 * arrowSize - GetThumbSize(arrowSize);

        return arrowSize + (int)(trackHeight * proportion);
    }

    private int GetHorizontalThumbPosition(int arrowSize)
    {
        float range = _maximum - _minimum;
        if (range <= 0) return arrowSize;

        float proportion = (_value - _minimum) / range;
        int trackWidth = this.Width - 2 * arrowSize - GetHorizontalThumbSize(arrowSize);

        return arrowSize + (int)(trackWidth * proportion);
    }

    // Mouse event handling
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        this.Focus();

        if (_orientation == Orientation.Vertical)
        {
            HandleVerticalMouseDown(e);
        }
        else
        {
            HandleHorizontalMouseDown(e);
        }
    }

    private void HandleVerticalMouseDown(MouseEventArgs e)
    {
        int arrowSize = _showArrows ? this.Width : 0;

        // Check arrows if enabled
        if (_showArrows)
        {
            if (e.Y < arrowSize)
            {
                // Up arrow
                Value -= _smallChange;
                return;
            }

            if (e.Y > this.Height - arrowSize)
            {
                // Down arrow
                Value += _smallChange;
                return;
            }
        }

        // Check thumb
        int thumbTop = GetThumbPosition(arrowSize);
        int thumbHeight = GetThumbSize(arrowSize);
        Rectangle thumbRect = new Rectangle(2, thumbTop, this.Width - 4, thumbHeight);

        if (thumbRect.Contains(e.Location))
        {
            // Start dragging thumb
            isThumbDragging = true;
            dragStartPoint = e.Location;
            dragStartValue = _value;
            this.Capture = true;
        }
        else
        {
            // Page click
            if (e.Y < thumbTop)
            {
                Value -= _largeChange;
            }
            else
            {
                Value += _largeChange;
            }
        }
    }

    private void HandleHorizontalMouseDown(MouseEventArgs e)
    {
        int arrowSize = _showArrows ? this.Height : 0;

        // Check arrows if enabled
        if (_showArrows)
        {
            if (e.X < arrowSize)
            {
                // Left arrow
                Value -= _smallChange;
                return;
            }

            if (e.X > this.Width - arrowSize)
            {
                // Right arrow
                Value += _smallChange;
                return;
            }
        }

        // Check thumb
        int thumbLeft = GetHorizontalThumbPosition(arrowSize);
        int thumbWidth = GetHorizontalThumbSize(arrowSize);
        Rectangle thumbRect = new Rectangle(thumbLeft, 2, thumbWidth, this.Height - 4);

        if (thumbRect.Contains(e.Location))
        {
            // Start dragging thumb
            isThumbDragging = true;
            dragStartPoint = e.Location;
            dragStartValue = _value;
            this.Capture = true;
        }
        else
        {
            // Page click
            if (e.X < thumbLeft)
            {
                Value -= _largeChange;
            }
            else
            {
                Value += _largeChange;
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_orientation == Orientation.Vertical)
        {
            HandleVerticalMouseMove(e);
        }
        else
        {
            HandleHorizontalMouseMove(e);
        }
    }

    private void HandleVerticalMouseMove(MouseEventArgs e)
    {
        int arrowSize = _showArrows ? this.Width : 0;

        // Update hover states
        if (_showArrows)
        {
            isUpArrowHovered = e.Y < arrowSize;
            isDownArrowHovered = e.Y > this.Height - arrowSize;
        }

        int thumbTop = GetThumbPosition(arrowSize);
        int thumbHeight = GetThumbSize(arrowSize);
        Rectangle thumbRect = new Rectangle(2, thumbTop, this.Width - 4, thumbHeight);

        isThumbHovered = thumbRect.Contains(e.Location);

        // Handle dragging
        if (isThumbDragging)
        {
            float range = _maximum - _minimum;
            int trackHeight = this.Height - 2 * arrowSize - thumbHeight;

            if (trackHeight > 0)
            {
                int deltaY = e.Y - dragStartPoint.Y;
                float deltaValue = (deltaY / (float)trackHeight) * range;

                Value = dragStartValue + (int)Math.Round(deltaValue);
            }
        }
    }

    private void HandleHorizontalMouseMove(MouseEventArgs e)
    {
        int arrowSize = _showArrows ? this.Height : 0;

        // Update hover states
        if (_showArrows)
        {
            isUpArrowHovered = e.X < arrowSize;
            isDownArrowHovered = e.X > this.Width - arrowSize;
        }

        int thumbLeft = GetHorizontalThumbPosition(arrowSize);
        int thumbWidth = GetHorizontalThumbSize(arrowSize);
        Rectangle thumbRect = new Rectangle(thumbLeft, 2, thumbWidth, this.Height - 4);

        isThumbHovered = thumbRect.Contains(e.Location);

        // Handle dragging
        if (isThumbDragging)
        {
            float range = _maximum - _minimum;
            int trackWidth = this.Width - 2 * arrowSize - thumbWidth;

            if (trackWidth > 0)
            {
                int deltaX = e.X - dragStartPoint.X;
                float deltaValue = (deltaX / (float)trackWidth) * range;

                Value = dragStartValue + (int)Math.Round(deltaValue);
            }
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        isThumbDragging = false;
        this.Capture = false;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        isUpArrowHovered = false;
        isDownArrowHovered = false;
        isThumbHovered = false;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);

        if (e.Delta > 0)
        {
            Value -= _smallChange * 3;
        }
        else if (e.Delta < 0)
        {
            Value += _smallChange * 3;
        }
    }

    // Helper methods
    private Color LightenColor(Color color, int amount)
    {
        return Color.FromArgb(
            color.A,
            Math.Min(255, color.R + amount),
            Math.Min(255, color.G + amount),
            Math.Min(255, color.B + amount)
        );
    }

    private Color DarkenColor(Color color, int amount)
    {
        return Color.FromArgb(
            color.A,
            Math.Max(0, color.R - amount),
            Math.Max(0, color.G - amount),
            Math.Max(0, color.B - amount)
        );
    }

    private Color BlendColor(Color color1, Color color2, float factor)
    {
        return Color.FromArgb(
            (int)(color1.A + (color2.A - color1.A) * factor),
            (int)(color1.R + (color2.R - color1.R) * factor),
            (int)(color1.G + (color2.G - color1.G) * factor),
            (int)(color1.B + (color2.B - color1.B) * factor)
        );
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            animationTimer?.Stop();
            animationTimer?.Dispose();
        }
        base.Dispose(disposing);
    }
}