using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

public class PieChart : Control
{
    private List<PieSlice> slices = new List<PieSlice>();
    private Padding chartPadding = new Padding(20, 20, 20, 20);
    private Color backgroundColor = Color.White;
    private Font labelFont = new Font("Segoe UI", 9);
    private Font titleFont = new Font("Segoe UI", 12, FontStyle.Bold);
    private string title = "Pie Chart";
    private bool showLegend = true;
    private bool showLabels = true;
    private bool showPercentages = true;
    private float startAngle = 0f;
    private float holeSize = 0f; // 0 = pie, >0 = donut (0-0.8)

    // Predefined color palette for default slices
    private readonly Color[] defaultColors = new Color[]
    {
        Color.FromArgb(52, 152, 219),  // Blue
        Color.FromArgb(46, 204, 113),  // Green
        Color.FromArgb(155, 89, 182),  // Purple
        Color.FromArgb(241, 196, 15),  // Yellow
        Color.FromArgb(230, 126, 34),  // Orange
        Color.FromArgb(231, 76, 60),   // Red
        Color.FromArgb(26, 188, 156),  // Turquoise
        Color.FromArgb(52, 73, 94),    // Dark Blue
        Color.FromArgb(149, 165, 166), // Gray
        Color.FromArgb(243, 156, 18)   // Gold
    };

    public PieChart()
    {
        this.DoubleBuffered = true;
        this.ResizeRedraw = true;
        this.BackColor = backgroundColor;
        this.MinimumSize = new Size(300, 300);

        // Initialize with default data
        InitializeDefaultData();
    }

    private void InitializeDefaultData()
    {
        slices.Clear();

        // Create default sample data
        slices.Add(new PieSlice("Product A", 35, defaultColors[0]));
        slices.Add(new PieSlice("Product B", 25, defaultColors[1]));
        slices.Add(new PieSlice("Product C", 20, defaultColors[2]));
        slices.Add(new PieSlice("Product D", 15, defaultColors[3]));
        slices.Add(new PieSlice("Product E", 5, defaultColors[4]));
    }

    // Properties
    public string Title
    {
        get { return title; }
        set { title = value; Invalidate(); }
    }

    public bool ShowLegend
    {
        get { return showLegend; }
        set { showLegend = value; Invalidate(); }
    }

    public bool ShowLabels
    {
        get { return showLabels; }
        set { showLabels = value; Invalidate(); }
    }

    public bool ShowPercentages
    {
        get { return showPercentages; }
        set { showPercentages = value; Invalidate(); }
    }

    public float StartAngle
    {
        get { return startAngle; }
        set { startAngle = value % 360; Invalidate(); }
    }

    public float HoleSize
    {
        get { return holeSize; }
        set { holeSize = Math.Max(0, Math.Min(0.8f, value)); Invalidate(); }
    }

    public IReadOnlyList<PieSlice> Slices => slices.AsReadOnly();

    public decimal TotalValue => slices.Sum(s => s.Value);

    // Methods to manage slices
    public void AddSlice(string name, decimal value)
    {
        Color color = defaultColors[slices.Count % defaultColors.Length];
        slices.Add(new PieSlice(name, value, color));
        Invalidate();
    }

    public void AddSlice(string name, decimal value, Color color)
    {
        slices.Add(new PieSlice(name, value, color));
        Invalidate();
    }

    public void AddSlice(PieSlice slice)
    {
        slices.Add(slice);
        Invalidate();
    }

    public void InsertSlice(int index, string name, decimal value, Color color)
    {
        slices.Insert(index, new PieSlice(name, value, color));
        Invalidate();
    }

    public void RemoveSlice(string name)
    {
        var slice = slices.FirstOrDefault(s => s.Name == name);
        if (slice != null)
        {
            slices.Remove(slice);
            Invalidate();
        }
    }

    public void RemoveSliceAt(int index)
    {
        if (index >= 0 && index < slices.Count)
        {
            slices.RemoveAt(index);
            Invalidate();
        }
    }

    public void ClearSlices()
    {
        slices.Clear();
        Invalidate();
    }

    public void ResetToDefaultData()
    {
        InitializeDefaultData();
        Invalidate();
    }

    public void UpdateSlice(string name, decimal newValue)
    {
        var slice = slices.FirstOrDefault(s => s.Name == name);
        if (slice != null)
        {
            slice.Value = newValue;
            Invalidate();
        }
    }

    public void UpdateSlice(int index, decimal newValue)
    {
        if (index >= 0 && index < slices.Count)
        {
            slices[index].Value = newValue;
            Invalidate();
        }
    }

    public void UpdateSliceColor(string name, Color newColor)
    {
        var slice = slices.FirstOrDefault(s => s.Name == name);
        if (slice != null)
        {
            slice.Color = newColor;
            Invalidate();
        }
    }

    public void SetSliceColors(Color[] colors)
    {
        for (int i = 0; i < Math.Min(slices.Count, colors.Length); i++)
        {
            slices[i].Color = colors[i];
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(this.BackColor);

        if (slices.Count == 0)
        {
            DrawNoDataMessage(e.Graphics);
            return;
        }

        decimal total = TotalValue;
        if (total == 0) return;

        Rectangle chartArea = GetChartArea();

        // Draw title
        DrawTitle(e.Graphics);

        // Draw pie/donut
        DrawPie(e.Graphics, chartArea, total);

        // Draw legend
        if (showLegend)
        {
            DrawLegend(e.Graphics, chartArea);
        }
    }

    private Rectangle GetChartArea()
    {
        int legendWidth = showLegend ? 120 : 0;
        int availableWidth = this.ClientSize.Width - chartPadding.Left - chartPadding.Right - legendWidth;
        int availableHeight = this.ClientSize.Height - chartPadding.Top - chartPadding.Bottom - 30; // Subtract title space

        int size = Math.Min(availableWidth, availableHeight);

        return new Rectangle(
            chartPadding.Left,
            chartPadding.Top + 30, // Space for title
            size,
            size
        );
    }

    private void DrawNoDataMessage(Graphics g)
    {
        string message = "No data to display";
        using (Font font = new Font("Segoe UI", 12))
        using (StringFormat sf = new StringFormat())
        {
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;
            g.DrawString(message, font, Brushes.Gray, this.ClientRectangle, sf);
        }
    }

    private void DrawTitle(Graphics g)
    {
        using (StringFormat sf = new StringFormat())
        {
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;

            g.DrawString(title, titleFont, Brushes.Black,
                new PointF(this.ClientSize.Width / 2, 10), sf);
        }
    }

    private void DrawPie(Graphics g, Rectangle chartArea, decimal total)
    {
        float currentAngle = startAngle;

        // Create a slightly smaller rectangle for the pie (adds a small margin)
        Rectangle pieRect = new Rectangle(
            chartArea.X + 5,
            chartArea.Y + 5,
            chartArea.Width - 10,
            chartArea.Height - 10
        );

        // Draw shadow (optional)
        Rectangle shadowRect = new Rectangle(
            pieRect.X + 3,
            pieRect.Y + 3,
            pieRect.Width,
            pieRect.Height
        );

        using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(50, 0, 0, 0)))
        {
            if (holeSize > 0)
            {
                GraphicsPath shadowPath = new GraphicsPath();
                shadowPath.AddEllipse(shadowRect);
                if (holeSize > 0)
                {
                    int holeWidth = (int)(pieRect.Width * holeSize);
                    int holeHeight = (int)(pieRect.Height * holeSize);
                    Rectangle holeRect = new Rectangle(
                        pieRect.X + (pieRect.Width - holeWidth) / 2 + 3,
                        pieRect.Y + (pieRect.Height - holeHeight) / 2 + 3,
                        holeWidth,
                        holeHeight
                    );
                    shadowPath.AddEllipse(holeRect);
                }
                g.FillPath(shadowBrush, shadowPath);
            }
            else
            {
                g.FillEllipse(shadowBrush, shadowRect);
            }
        }

        // Draw each slice
        for (int i = 0; i < slices.Count; i++)
        {
            var slice = slices[i];
            float sweepAngle = (float)(slice.Value / total * 360);

            // Ensure minimum visibility for very small slices
            if (sweepAngle < 0.5f) sweepAngle = 0.5f;

            using (SolidBrush brush = new SolidBrush(slice.Color))
            {
                if (holeSize > 0)
                {
                    // Draw donut slice
                    GraphicsPath path = new GraphicsPath();
                    path.AddPie(pieRect, currentAngle, sweepAngle);

                    // Create hole
                    int holeWidth = (int)(pieRect.Width * holeSize);
                    int holeHeight = (int)(pieRect.Height * holeSize);
                    Rectangle holeRect = new Rectangle(
                        pieRect.X + (pieRect.Width - holeWidth) / 2,
                        pieRect.Y + (pieRect.Height - holeHeight) / 2,
                        holeWidth,
                        holeHeight
                    );

                    // Combine paths to create donut
                    GraphicsPath donutPath = new GraphicsPath();
                    donutPath.AddPie(pieRect, currentAngle, sweepAngle);
                    donutPath.AddEllipse(holeRect);

                    g.FillPath(brush, donutPath);
                }
                else
                {
                    // Draw regular pie slice
                    g.FillPie(brush, pieRect, currentAngle, sweepAngle);
                }
            }

            // Draw label if enabled
            if (showLabels)
            {
                DrawSliceLabel(g, pieRect, currentAngle, sweepAngle, slice, total);
            }

            currentAngle += sweepAngle;
        }

        // Draw outline
        using (Pen outlinePen = new Pen(Color.White, 2))
        {
            if (holeSize > 0)
            {
                // Draw outer circle
                g.DrawEllipse(outlinePen, pieRect);

                // Draw inner circle
                int holeWidth = (int)(pieRect.Width * holeSize);
                int holeHeight = (int)(pieRect.Height * holeSize);
                Rectangle holeRect = new Rectangle(
                    pieRect.X + (pieRect.Width - holeWidth) / 2,
                    pieRect.Y + (pieRect.Height - holeHeight) / 2,
                    holeWidth,
                    holeHeight
                );
                g.DrawEllipse(outlinePen, holeRect);

                // Draw lines from center to edges for each slice
                if (holeSize > 0)
                {
                    currentAngle = startAngle;
                    PointF center = new PointF(
                        pieRect.X + pieRect.Width / 2,
                        pieRect.Y + pieRect.Height / 2
                    );

                    float innerRadius = pieRect.Width * holeSize / 2;
                    float outerRadius = pieRect.Width / 2;

                    for (int i = 0; i <= slices.Count; i++)
                    {
                        float angle = (currentAngle * (float)Math.PI / 180);
                        PointF innerPoint = new PointF(
                            center.X + (float)Math.Cos(angle) * innerRadius,
                            center.Y + (float)Math.Sin(angle) * innerRadius
                        );
                        PointF outerPoint = new PointF(
                            center.X + (float)Math.Cos(angle) * outerRadius,
                            center.Y + (float)Math.Sin(angle) * outerRadius
                        );

                        g.DrawLine(outlinePen, innerPoint, outerPoint);

                        if (i < slices.Count)
                        {
                            currentAngle += (float)(slices[i].Value / total * 360);
                        }
                    }
                }
            }
            else
            {
                g.DrawEllipse(outlinePen, pieRect);
            }
        }
    }

    private void DrawSliceLabel(Graphics g, Rectangle pieRect, float startAngle, float sweepAngle, PieSlice slice, decimal total)
    {
        float midAngle = startAngle + sweepAngle / 2;
        float radius = pieRect.Width / 2;
        float labelRadius = radius * 0.7f; // Position label at 70% of radius

        PointF center = new PointF(
            pieRect.X + pieRect.Width / 2,
            pieRect.Y + pieRect.Height / 2
        );

        float angleRad = midAngle * (float)Math.PI / 180;
        PointF labelPoint = new PointF(
            center.X + (float)Math.Cos(angleRad) * labelRadius,
            center.Y + (float)Math.Sin(angleRad) * labelRadius
        );

        string labelText = showPercentages
            ? $"{slice.Name}\n({slice.Value / total * 100:F1}%)"
            : slice.Name;

        using (StringFormat sf = new StringFormat())
        {
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;

            // Draw label background for better readability
            SizeF textSize = g.MeasureString(labelText, labelFont);
            RectangleF textBg = new RectangleF(
                labelPoint.X - textSize.Width / 2 - 2,
                labelPoint.Y - textSize.Height / 2 - 2,
                textSize.Width + 4,
                textSize.Height + 4
            );

            using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(180, 255, 255, 255)))
            {
                g.FillRectangle(bgBrush, textBg);
            }

            using (Pen borderPen = new Pen(Color.FromArgb(100, 100, 100), 1))
            {
                g.DrawRectangle(borderPen, Rectangle.Round(textBg));
            }

            g.DrawString(labelText, labelFont, Brushes.Black, labelPoint, sf);
        }
    }

    private void DrawLegend(Graphics g, Rectangle chartArea)
    {
        int legendX = chartArea.Right + 20;
        int legendY = chartArea.Top;
        int legendItemHeight = 25;
        int legendWidth = 100;

        // Draw legend background
        Rectangle legendRect = new Rectangle(
            legendX - 5,
            legendY - 5,
            legendWidth + 10,
            slices.Count * legendItemHeight + 10
        );

        using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(200, 255, 255, 255)))
        using (Pen borderPen = new Pen(Color.FromArgb(100, 100, 100), 1))
        {
            g.FillRectangle(bgBrush, legendRect);
            g.DrawRectangle(borderPen, legendRect);
        }

        // Draw legend items
        decimal total = TotalValue;

        for (int i = 0; i < slices.Count; i++)
        {
            int y = legendY + i * legendItemHeight;

            // Color box
            using (SolidBrush colorBrush = new SolidBrush(slices[i].Color))
            {
                g.FillRectangle(colorBrush, legendX, y, 15, 15);
            }

            using (Pen borderPen = new Pen(Color.FromArgb(100, 100, 100), 1))
            {
                g.DrawRectangle(borderPen, legendX, y, 15, 15);
            }

            // Label
            string labelText = showPercentages
                ? $"{slices[i].Name} ({slices[i].Value / total * 100:F1}%)"
                : slices[i].Name;

            // Truncate long names
            if (g.MeasureString(labelText, labelFont).Width > legendWidth - 25)
            {
                while (g.MeasureString(labelText + "...", labelFont).Width > legendWidth - 25 && labelText.Length > 3)
                {
                    labelText = labelText.Substring(0, labelText.Length - 1);
                }
                labelText += "...";
            }

            g.DrawString(labelText, labelFont, Brushes.Black, legendX + 20, y);
        }
    }

    // Method to get slice at specific point (for hit testing)
    public int GetSliceIndexAtPoint(Point point)
    {
        if (slices.Count == 0) return -1;

        Rectangle chartArea = GetChartArea();
        PointF center = new PointF(
            chartArea.X + chartArea.Width / 2,
            chartArea.Y + chartArea.Height / 2
        );

        // Check if point is within pie radius
        float radius = chartArea.Width / 2;
        float distance = (float)Math.Sqrt(Math.Pow(point.X - center.X, 2) + Math.Pow(point.Y - center.Y, 2));

        if (holeSize > 0)
        {
            float innerRadius = radius * holeSize;
            if (distance < innerRadius || distance > radius) return -1;
        }
        else
        {
            if (distance > radius) return -1;
        }

        // Calculate angle
        float angle = (float)(Math.Atan2(point.Y - center.Y, point.X - center.X) * 180 / Math.PI);
        angle = (angle + 360) % 360;

        // Adjust for start angle
        float adjustedAngle = (angle - startAngle + 360) % 360;

        // Find slice
        decimal total = TotalValue;
        float currentAngle = 0;

        for (int i = 0; i < slices.Count; i++)
        {
            float sweepAngle = (float)(slices[i].Value / total * 360);
            if (adjustedAngle >= currentAngle && adjustedAngle < currentAngle + sweepAngle)
            {
                return i;
            }
            currentAngle += sweepAngle;
        }

        return -1;
    }
}

// PieSlice class to hold slice data
public class PieSlice
{
    public string Name { get; set; }
    public decimal Value { get; set; }
    public Color Color { get; set; }

    public PieSlice(string name, decimal value, Color color)
    {
        Name = name;
        Value = value;
        Color = color;
    }

    public PieSlice Clone()
    {
        return new PieSlice(this.Name, this.Value, this.Color);
    }
}