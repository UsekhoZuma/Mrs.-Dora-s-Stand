using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public class RoundedPanel : Panel
{
    private int borderRadius = 20;
    private int borderSize = 1;
    private Color borderColor = Color.Black;

    [Category("Appearance")]
    public int BorderRadius
    {
        get { return borderRadius; }
        set
        {
            borderRadius = value < 0 ? 0 : value;
            Invalidate();
        }
    }

    [Category("Appearance")]
    public int BorderSize
    {
        get { return borderSize; }
        set
        {
            borderSize = value < 0 ? 0 : value;
            Invalidate();
        }
    }

    [Category("Appearance")]
    public Color BorderColor
    {
        get { return borderColor; }
        set
        {
            borderColor = value;
            Invalidate();
        }
    }

    public RoundedPanel()
    {
        DoubleBuffered = true;
        Resize += (sender, e) => UpdateRegion();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        Rectangle rectSurface = this.ClientRectangle;
        Rectangle rectBorder = Rectangle.Inflate(rectSurface, -borderSize, -borderSize);

        using (GraphicsPath pathSurface = GetRoundedPath(rectSurface, borderRadius))
        using (GraphicsPath pathBorder = GetRoundedPath(rectBorder, borderRadius - borderSize))
        using (Pen penBorder = new Pen(borderColor, borderSize))
        {
            this.Region = new Region(pathSurface);

            if (borderSize >= 1)
            {
                e.Graphics.DrawPath(penBorder, pathBorder);
            }
        }
    }

    private GraphicsPath GetRoundedPath(Rectangle rect, int radius)
    {
        GraphicsPath path = new GraphicsPath();
        float curveSize = radius * 2F;

        if (radius > 0)
        {
            path.StartFigure();
            path.AddArc(rect.X, rect.Y, curveSize, curveSize, 180, 90);
            path.AddArc(rect.Right - curveSize, rect.Y, curveSize, curveSize, 270, 90);
            path.AddArc(rect.Right - curveSize, rect.Bottom - curveSize, curveSize, curveSize, 0, 90);
            path.AddArc(rect.X, rect.Bottom - curveSize, curveSize, curveSize, 90, 90);
            path.CloseFigure();
        }
        else
        {
            path.AddRectangle(rect);
        }

        return path;
    }

    private void UpdateRegion()
    {
        using (GraphicsPath path = GetRoundedPath(this.ClientRectangle, borderRadius))
        {
            this.Region = new Region(path);
        }
    }
}