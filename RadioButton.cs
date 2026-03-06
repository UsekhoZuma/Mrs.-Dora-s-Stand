using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows.Forms;

[Serializable]
public class RadioButtonItem : ISerializable
{
    public string Text { get; set; }
    public object Tag { get; set; }

    public RadioButtonItem(string text)
    {
        Text = text;
    }

    public RadioButtonItem(string text, object tag)
    {
        Text = text;
        Tag = tag;
    }

    // For serialization
    protected RadioButtonItem(SerializationInfo info, StreamingContext context)
    {
        Text = info.GetString("Text");
        Tag = info.GetValue("Tag", typeof(object));
    }

    public void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        info.AddValue("Text", Text);
        info.AddValue("Tag", Tag);
    }
}

public class AestheticRadioButtonGroup : Control
{
    // Private fields
    private BindingList<RadioButtonItem> items = new BindingList<RadioButtonItem>();
    private int selectedIndex = -1;
    private int hoverIndex = -1;
    private Orientation orientation = Orientation.Horizontal;
    private int buttonHeight = 40;
    private int buttonWidth = 100;
    private int spacing = 5;
    private int borderRadius = 8;

    // Animation fields
    private Timer animationTimer;
    private float[] hoverAnimations;
    private float[] selectAnimations;
    private bool animationsEnabled = true;
    private bool isDisposing = false;

    // Colors
    private Color _buttonBackColor = Color.FromArgb(240, 240, 240);
    private Color _buttonHoverColor = Color.FromArgb(220, 220, 220);
    private Color _buttonSelectedColor = Color.FromArgb(76, 175, 80); // Material Green
    private Color _buttonBorderColor = Color.FromArgb(200, 200, 200);
    private Color _textColor = Color.FromArgb(60, 60, 60);
    private Color _textSelectedColor = Color.White;
    private Color _shadowColor = Color.FromArgb(50, 0, 0, 0);

    // Font
    private Font _buttonFont = new Font("Segoe UI", 10, FontStyle.Regular);

    // Events
    public event EventHandler<SelectedIndexChangedEventArgs> SelectedIndexChanged;

    public AestheticRadioButtonGroup()
    {
        this.DoubleBuffered = true;
        this.ResizeRedraw = true;
        this.SetStyle(ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
        this.TabStop = true;
        this.BackColor = Color.Transparent;

        // Setup animation timer
        animationTimer = new Timer();
        animationTimer.Interval = 16; // ~60 FPS
        animationTimer.Tick += AnimationTimer_Tick;
        animationTimer.Start();

        // Add some default items
        items = new BindingList<RadioButtonItem>();
        items.ListChanged += Items_ListChanged;
        items.Add(new RadioButtonItem("Option 1"));
        items.Add(new RadioButtonItem("Option 2"));
        items.Add(new RadioButtonItem("Option 3"));

        selectedIndex = 0; // Select first by default

        UpdateAnimationArrays();
        CalculateSize();
    }

    private void Items_ListChanged(object sender, ListChangedEventArgs e)
    {
        UpdateAnimationArrays();
        if (selectedIndex >= items.Count)
            selectedIndex = items.Count - 1;
        CalculateSize();
        Invalidate();
    }

    private void UpdateAnimationArrays()
    {
        hoverAnimations = new float[items.Count];
        selectAnimations = new float[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            selectAnimations[i] = (i == selectedIndex) ? 1 : 0;
        }
    }

    private void AnimationTimer_Tick(object sender, EventArgs e)
    {
        if (isDisposing || !animationsEnabled || items.Count == 0) return;

        bool needsRedraw = false;

        // Update hover animations
        for (int i = 0; i < items.Count; i++)
        {
            if (hoverAnimations == null || i >= hoverAnimations.Length) continue;

            float targetHover = (i == hoverIndex) ? 1 : 0;
            if (Math.Abs(hoverAnimations[i] - targetHover) > 0.01f)
            {
                hoverAnimations[i] += (targetHover - hoverAnimations[i]) * 0.2f;
                needsRedraw = true;
            }
        }

        // Update select animations
        for (int i = 0; i < items.Count; i++)
        {
            if (selectAnimations == null || i >= selectAnimations.Length) continue;

            float targetSelect = (i == selectedIndex) ? 1 : 0;
            if (Math.Abs(selectAnimations[i] - targetSelect) > 0.01f)
            {
                selectAnimations[i] += (targetSelect - selectAnimations[i]) * 0.15f;
                needsRedraw = true;
            }
        }

        if (needsRedraw)
        {
            Invalidate();
        }
    }

    // Properties
    [Category("Behavior")]
    [Description("The items in the radio button group")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public BindingList<RadioButtonItem> Items
    {
        get { return items; }
    }

    [Category("Behavior")]
    [Description("The selected index")]
    public int SelectedIndex
    {
        get { return selectedIndex; }
        set
        {
            if (value >= -1 && value < items.Count && selectedIndex != value)
            {
                selectedIndex = value;
                UpdateAnimationArrays();
                OnSelectedIndexChanged(new SelectedIndexChangedEventArgs(selectedIndex));
                Invalidate();
            }
        }
    }

    [Category("Behavior")]
    [Description("The selected item")]
    [Browsable(false)]
    public RadioButtonItem SelectedItem
    {
        get { return selectedIndex >= 0 && selectedIndex < items.Count ? items[selectedIndex] : null; }
    }

    [Category("Appearance")]
    [Description("The orientation of the buttons")]
    public Orientation Orientation
    {
        get { return orientation; }
        set
        {
            orientation = value;
            CalculateSize();
            Invalidate();
        }
    }

    [Category("Appearance")]
    [Description("The height of each button (for vertical orientation)")]
    public int ButtonHeight
    {
        get { return buttonHeight; }
        set
        {
            buttonHeight = Math.Max(25, value);
            CalculateSize();
            Invalidate();
        }
    }

    [Category("Appearance")]
    [Description("The width of each button (for horizontal orientation)")]
    public int ButtonWidth
    {
        get { return buttonWidth; }
        set
        {
            buttonWidth = Math.Max(50, value);
            CalculateSize();
            Invalidate();
        }
    }

    [Category("Appearance")]
    [Description("Spacing between buttons")]
    public int Spacing
    {
        get { return spacing; }
        set
        {
            spacing = Math.Max(0, value);
            CalculateSize();
            Invalidate();
        }
    }

    [Category("Appearance")]
    [Description("Border radius of buttons")]
    public int BorderRadius
    {
        get { return borderRadius; }
        set { borderRadius = Math.Max(0, Math.Min(20, value)); Invalidate(); }
    }

    [Category("Behavior")]
    [Description("Enable smooth animations")]
    public bool AnimationsEnabled
    {
        get { return animationsEnabled; }
        set { animationsEnabled = value; }
    }

    [Category("Appearance")]
    [Description("Button background color")]
    public Color ButtonBackColor
    {
        get { return _buttonBackColor; }
        set { _buttonBackColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Button hover color")]
    public Color ButtonHoverColor
    {
        get { return _buttonHoverColor; }
        set { _buttonHoverColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Button selected color (green when selected)")]
    public Color ButtonSelectedColor
    {
        get { return _buttonSelectedColor; }
        set { _buttonSelectedColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Button border color")]
    public Color ButtonBorderColor
    {
        get { return _buttonBorderColor; }
        set { _buttonBorderColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Text color")]
    public Color TextColor
    {
        get { return _textColor; }
        set { _textColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Text color when selected")]
    public Color TextSelectedColor
    {
        get { return _textSelectedColor; }
        set { _textSelectedColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Button font")]
    public Font ButtonFont
    {
        get { return _buttonFont; }
        set
        {
            _buttonFont = value ?? new Font("Segoe UI", 10);
            CalculateSize();
            Invalidate();
        }
    }

    private void CalculateSize()
    {
        if (items.Count == 0) return;

        if (orientation == Orientation.Horizontal)
        {
            this.Width = items.Count * (buttonWidth + spacing) - spacing;
            this.Height = buttonHeight;
        }
        else
        {
            this.Width = buttonWidth;
            this.Height = items.Count * (buttonHeight + spacing) - spacing;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = TextRenderingHint.AntiAlias;

        // Clear with transparent background
        e.Graphics.Clear(this.BackColor);

        for (int i = 0; i < items.Count; i++)
        {
            Rectangle buttonRect = GetButtonRect(i);
            DrawButton(e.Graphics, buttonRect, i);
        }
    }

    private Rectangle GetButtonRect(int index)
    {
        if (orientation == Orientation.Horizontal)
        {
            return new Rectangle(
                index * (buttonWidth + spacing),
                0,
                buttonWidth,
                buttonHeight
            );
        }
        else
        {
            return new Rectangle(
                0,
                index * (buttonHeight + spacing),
                buttonWidth,
                buttonHeight
            );
        }
    }

    private void DrawButton(Graphics g, Rectangle rect, int index)
    {
        // Blend colors based on animations
        float hoverFactor = (hoverAnimations != null && index < hoverAnimations.Length) ? hoverAnimations[index] : 0;
        float selectFactor = (selectAnimations != null && index < selectAnimations.Length) ? selectAnimations[index] : 0;

        // Calculate button color (blend between normal, hover, and selected)
        Color buttonColor = _buttonBackColor;

        if (selectFactor > 0.01f)
        {
            // Blend to selected color
            buttonColor = BlendColor(_buttonBackColor, _buttonSelectedColor, selectFactor);
        }
        else if (hoverFactor > 0.01f)
        {
            // Blend to hover color
            buttonColor = BlendColor(_buttonBackColor, _buttonHoverColor, hoverFactor);
        }

        // Draw shadow
        Rectangle shadowRect = new Rectangle(rect.X + 2, rect.Y + 2, rect.Width, rect.Height);
        using (GraphicsPath shadowPath = CreateRoundedRectangle(shadowRect, borderRadius))
        using (PathGradientBrush shadowBrush = new PathGradientBrush(shadowPath))
        {
            shadowBrush.CenterColor = Color.FromArgb(30, 0, 0, 0);
            shadowBrush.SurroundColors = new Color[] { Color.Transparent };
            shadowBrush.FocusScales = new PointF(0.8f, 0.8f);
            g.FillPath(shadowBrush, shadowPath);
        }

        // Draw button background
        using (GraphicsPath path = CreateRoundedRectangle(rect, borderRadius))
        {
            // Fill with main color
            using (SolidBrush buttonBrush = new SolidBrush(buttonColor))
            {
                g.FillPath(buttonBrush, path);
            }

            // Add subtle highlight at top
            Rectangle highlightRect = new Rectangle(rect.X, rect.Y, rect.Width, rect.Height / 3);
            using (LinearGradientBrush highlightBrush = new LinearGradientBrush(
                highlightRect,
                Color.FromArgb(60, 255, 255, 255),
                Color.Transparent,
                LinearGradientMode.Vertical))
            {
                g.SetClip(path);
                g.FillRectangle(highlightBrush, highlightRect);
                g.ResetClip();
            }

            // Draw border
            using (Pen borderPen = new Pen(_buttonBorderColor, 1))
            {
                g.DrawPath(borderPen, path);
            }

            // Draw inner glow for selected button
            if (selectFactor > 0.5f)
            {
                Rectangle innerRect = new Rectangle(rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2);
                using (GraphicsPath innerPath = CreateRoundedRectangle(innerRect, Math.Max(1, borderRadius - 1)))
                using (Pen glowPen = new Pen(Color.FromArgb(100, 255, 255, 255), 2))
                {
                    g.DrawPath(glowPen, innerPath);
                }
            }
        }

        // Draw text
        string text = items[index].Text;
        Color textColor = selectFactor > 0.5f ? _textSelectedColor : _textColor;

        using (StringFormat sf = new StringFormat())
        {
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;

            // Draw text shadow for better readability
            if (selectFactor <= 0.5f)
            {
                Rectangle shadowTextRect = new Rectangle(rect.X + 1, rect.Y + 1, rect.Width, rect.Height);
                using (SolidBrush shadowBrush = new SolidBrush(_shadowColor))
                {
                    g.DrawString(text, _buttonFont, shadowBrush, shadowTextRect, sf);
                }
            }

            // Draw text
            using (SolidBrush textBrush = new SolidBrush(textColor))
            {
                g.DrawString(text, _buttonFont, textBrush, rect, sf);
            }
        }

        // Draw focus rectangle if control has focus
        if (this.Focused && index == selectedIndex)
        {
            Rectangle focusRect = new Rectangle(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height - 4);
            using (Pen focusPen = new Pen(Color.FromArgb(100, 100, 100, 100), 1))
            {
                focusPen.DashStyle = DashStyle.Dash;
                g.DrawRectangle(focusPen, focusRect);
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

    private Color BlendColor(Color color1, Color color2, float factor)
    {
        return Color.FromArgb(
            (int)(color1.A + (color2.A - color1.A) * factor),
            (int)(color1.R + (color2.R - color1.R) * factor),
            (int)(color1.G + (color2.G - color1.G) * factor),
            (int)(color1.B + (color2.B - color1.B) * factor)
        );
    }

    // Mouse event handling
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        int newHoverIndex = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (GetButtonRect(i).Contains(e.Location))
            {
                newHoverIndex = i;
                break;
            }
        }

        if (hoverIndex != newHoverIndex)
        {
            hoverIndex = newHoverIndex;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hoverIndex = -1;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);

        for (int i = 0; i < items.Count; i++)
        {
            if (GetButtonRect(i).Contains(e.Location))
            {
                SelectedIndex = i;
                break;
            }
        }
    }

    // Keyboard handling
    protected override bool IsInputKey(Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Left:
            case Keys.Right:
            case Keys.Up:
            case Keys.Down:
            case Keys.Home:
            case Keys.End:
                return true;
        }
        return base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (items.Count == 0) return;

        switch (e.KeyCode)
        {
            case Keys.Left:
            case Keys.Up:
                SelectedIndex = Math.Max(0, selectedIndex - 1);
                e.Handled = true;
                break;
            case Keys.Right:
            case Keys.Down:
                SelectedIndex = Math.Min(items.Count - 1, selectedIndex + 1);
                e.Handled = true;
                break;
            case Keys.Home:
                SelectedIndex = 0;
                e.Handled = true;
                break;
            case Keys.End:
                SelectedIndex = items.Count - 1;
                e.Handled = true;
                break;
        }
    }

    protected virtual void OnSelectedIndexChanged(SelectedIndexChangedEventArgs e)
    {
        SelectedIndexChanged?.Invoke(this, e);
    }

    protected override void Dispose(bool disposing)
    {
        isDisposing = true;

        if (disposing)
        {
            if (animationTimer != null)
            {
                animationTimer.Stop();
                animationTimer.Dispose();
                animationTimer = null;
            }

            if (_buttonFont != null)
            {
                _buttonFont.Dispose();
                _buttonFont = null;
            }

            if (items != null)
            {
                items.ListChanged -= Items_ListChanged;
            }
        }

        base.Dispose(disposing);
    }
}

// Event args for selected index changed
[Serializable]
public class SelectedIndexChangedEventArgs : EventArgs
{
    public int SelectedIndex { get; }

    public SelectedIndexChangedEventArgs(int selectedIndex)
    {
        SelectedIndex = selectedIndex;
    }
}