using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public class CircularButton : Button
{
    private int borderSize = 2;
    private Color borderColor = Color.Black;

    [Category("Appearance")]
    public int BorderSize
    {
        get => borderSize;
        set
        {
            borderSize = value < 0 ? 0 : value;
            Invalidate();
        }
    }

    [Category("Appearance")]
    public Color BorderColor
    {
        get => borderColor;
        set
        {
            borderColor = value;
            Invalidate();
        }
    }

    public CircularButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Resize += CircularButton_Resize;
        MinimumSize = new Size(20, 20); // Prevent too-small rendering glitches
    }

    private void CircularButton_Resize(object sender, EventArgs e)
    {
        // Force perfect square
        if (Width != Height)
            Height = Width;

        UpdateRegion();
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        base.OnPaint(pevent);

        pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        Rectangle rectSurface = this.ClientRectangle;
        Rectangle rectBorder = Rectangle.Inflate(rectSurface, -borderSize, -borderSize);

        using (GraphicsPath pathSurface = new GraphicsPath())
        using (GraphicsPath pathBorder = new GraphicsPath())
        using (Pen penBorder = new Pen(borderColor, borderSize))
        {
            pathSurface.AddEllipse(rectSurface);
            pathBorder.AddEllipse(rectBorder);

            this.Region = new Region(pathSurface);

            if (borderSize > 0)
                pevent.Graphics.DrawPath(penBorder, pathBorder);
        }
    }

    private void UpdateRegion()
    {
        using (GraphicsPath path = new GraphicsPath())
        {
            path.AddEllipse(this.ClientRectangle);
            this.Region = new Region(path);
        }
    }
}