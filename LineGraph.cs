using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

public class LineGraph : Control
{
    private List<LineSeries> series = new List<LineSeries>();
    private Padding graphPadding = new Padding(40, 20, 40, 40);
    private float xMin, xMax, yMin, yMax;
    private bool autoScale = true;
    private Color gridColor = Color.FromArgb(230, 230, 230);
    private Color axisColor = Color.FromArgb(80, 80, 80);
    private Color backgroundColor = Color.White;
    private Font axisFont = new Font("Segoe UI", 8);
    private Font titleFont = new Font("Segoe UI", 10, FontStyle.Bold);
    private string title = "Line Graph";
    private string xAxisTitle = "X Axis";
    private string yAxisTitle = "Y Axis";
    private bool showLegend = true;
    private bool showGrid = true;
    private int lineThickness = 2;
    private int pointSize = 5;

    public LineGraph()
    {
        this.DoubleBuffered = true;
        this.ResizeRedraw = true;
        this.BackColor = backgroundColor;
        this.MinimumSize = new Size(300, 200);

        // Initialize with default data
        InitializeDefaultData();
    }

    private void InitializeDefaultData()
    {
        // Clear any existing series
        series.Clear();

        // Create default sample data series
        var random = new Random();

        // Series 1: Sine wave (Blue)
        var sinePoints = new List<PointF>();
        for (float x = 0; x <= 10; x += 0.25f)
        {
            sinePoints.Add(new PointF(x, (float)Math.Sin(x) * 3 + 5));
        }
        series.Add(new LineSeries("Sine Wave", Color.Blue, sinePoints));

        // Series 2: Cosine wave (Red)
        var cosinePoints = new List<PointF>();
        for (float x = 0; x <= 10; x += 0.25f)
        {
            cosinePoints.Add(new PointF(x, (float)Math.Cos(x) * 2.5f + 4));
        }
        series.Add(new LineSeries("Cosine Wave", Color.Red, cosinePoints));

        // Series 3: Linear trend (Green)
        var linearPoints = new List<PointF>();
        for (float x = 0; x <= 10; x += 0.5f)
        {
            linearPoints.Add(new PointF(x, x * 0.5f + 2));
        }
        series.Add(new LineSeries("Linear Trend", Color.Green, linearPoints));

        // Series 4: Quadratic (Purple)
        var quadraticPoints = new List<PointF>();
        for (float x = 0; x <= 10; x += 0.5f)
        {
            quadraticPoints.Add(new PointF(x, (float)(0.2 * Math.Pow(x - 5, 2) + 3)));
        }
        series.Add(new LineSeries("Quadratic", Color.Purple, quadraticPoints));

        // Calculate initial axis ranges
        CalculateAxisRanges();
    }

    // Method to reset to default data
    public void ResetToDefaultData()
    {
        InitializeDefaultData();
        Invalidate();
    }

    // Properties
    public bool AutoScale
    {
        get { return autoScale; }
        set { autoScale = value; Invalidate(); }
    }

    public Color GridColor
    {
        get { return gridColor; }
        set { gridColor = value; Invalidate(); }
    }

    public Color AxisColor
    {
        get { return axisColor; }
        set { axisColor = value; Invalidate(); }
    }

    public string Title
    {
        get { return title; }
        set { title = value; Invalidate(); }
    }

    public string XAxisTitle
    {
        get { return xAxisTitle; }
        set { xAxisTitle = value; Invalidate(); }
    }

    public string YAxisTitle
    {
        get { return yAxisTitle; }
        set { yAxisTitle = value; Invalidate(); }
    }

    public bool ShowLegend
    {
        get { return showLegend; }
        set { showLegend = value; Invalidate(); }
    }

    public bool ShowGrid
    {
        get { return showGrid; }
        set { showGrid = value; Invalidate(); }
    }

    public int LineThickness
    {
        get { return lineThickness; }
        set { lineThickness = Math.Max(1, value); Invalidate(); }
    }

    public int PointSize
    {
        get { return pointSize; }
        set { pointSize = Math.Max(2, Math.Min(10, value)); Invalidate(); }
    }

    // Get read-only access to series
    public IReadOnlyList<LineSeries> Series => series.AsReadOnly();

    // Methods to add/clear series
    public void AddSeries(LineSeries series)
    {
        this.series.Add(series);
        CalculateAxisRanges();
        Invalidate();
    }

    public void AddSeries(string name, Color color, List<PointF> points)
    {
        series.Add(new LineSeries(name, color, points));
        CalculateAxisRanges();
        Invalidate();
    }

    public void ClearSeries()
    {
        series.Clear();
        Invalidate();
    }

    public void RemoveSeries(string name)
    {
        var seriesToRemove = series.FirstOrDefault(s => s.Name == name);
        if (seriesToRemove != null)
        {
            series.Remove(seriesToRemove);
            CalculateAxisRanges();
            Invalidate();
        }
    }

    public void RemoveSeriesAt(int index)
    {
        if (index >= 0 && index < series.Count)
        {
            series.RemoveAt(index);
            CalculateAxisRanges();
            Invalidate();
        }
    }

    // Update an existing series
    public void UpdateSeries(string name, List<PointF> newPoints)
    {
        var seriesToUpdate = series.FirstOrDefault(s => s.Name == name);
        if (seriesToUpdate != null)
        {
            seriesToUpdate.Points = newPoints;
            CalculateAxisRanges();
            Invalidate();
        }
    }

    public void UpdateSeries(int index, List<PointF> newPoints)
    {
        if (index >= 0 && index < series.Count)
        {
            series[index].Points = newPoints;
            CalculateAxisRanges();
            Invalidate();
        }
    }

    // Set custom axis ranges
    public void SetAxisRanges(float xMin, float xMax, float yMin, float yMax)
    {
        this.xMin = xMin;
        this.xMax = xMax;
        this.yMin = yMin;
        this.yMax = yMax;
        autoScale = false;
        Invalidate();
    }

    // Reset to auto-scale
    public void ResetAutoScale()
    {
        autoScale = true;
        CalculateAxisRanges();
        Invalidate();
    }

    private void CalculateAxisRanges()
    {
        if (!autoScale || series.Count == 0)
            return;

        xMin = float.MaxValue;
        xMax = float.MinValue;
        yMin = float.MaxValue;
        yMax = float.MinValue;

        foreach (var s in series)
        {
            foreach (var p in s.Points)
            {
                xMin = Math.Min(xMin, p.X);
                xMax = Math.Max(xMax, p.X);
                yMin = Math.Min(yMin, p.Y);
                yMax = Math.Max(yMax, p.Y);
            }
        }

        // Add some padding to the ranges
        float xPadding = (xMax - xMin) * 0.05f;
        float yPadding = (yMax - yMin) * 0.05f;

        if (xPadding == 0) xPadding = 1;
        if (yPadding == 0) yPadding = 1;

        xMin -= xPadding;
        xMax += xPadding;
        yMin -= yPadding;
        yMax += yPadding;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(this.BackColor);

        // Even with no series, we still have default data from constructor
        // so this will rarely if ever show "No data"

        CalculateAxisRanges();

        Rectangle graphArea = GetGraphArea();

        // Draw background
        using (SolidBrush brush = new SolidBrush(backgroundColor))
        {
            e.Graphics.FillRectangle(brush, graphArea);
        }

        // Draw grid
        if (showGrid)
        {
            DrawGrid(e.Graphics, graphArea);
        }

        // Draw axes
        DrawAxes(e.Graphics, graphArea);

        // Draw lines and points
        foreach (var s in series)
        {
            DrawSeries(e.Graphics, graphArea, s);
        }

        // Draw title
        DrawTitle(e.Graphics);

        // Draw legend
        if (showLegend)
        {
            DrawLegend(e.Graphics);
        }
    }

    private Rectangle GetGraphArea()
    {
        return new Rectangle(
            graphPadding.Left,
            graphPadding.Top,
            this.ClientSize.Width - graphPadding.Left - graphPadding.Right,
            this.ClientSize.Height - graphPadding.Top - graphPadding.Bottom
        );
    }

    private void DrawGrid(Graphics g, Rectangle graphArea)
    {
        using (Pen gridPen = new Pen(gridColor, 1))
        {
            gridPen.DashStyle = DashStyle.Dash;

            // Vertical grid lines
            int numXLines = 6;
            for (int i = 0; i <= numXLines; i++)
            {
                float x = graphArea.Left + (i * graphArea.Width / numXLines);
                g.DrawLine(gridPen, x, graphArea.Top, x, graphArea.Bottom);
            }

            // Horizontal grid lines
            int numYLines = 5;
            for (int i = 0; i <= numYLines; i++)
            {
                float y = graphArea.Bottom - (i * graphArea.Height / numYLines);
                g.DrawLine(gridPen, graphArea.Left, y, graphArea.Right, y);
            }
        }
    }

    private void DrawAxes(Graphics g, Rectangle graphArea)
    {
        using (Pen axisPen = new Pen(axisColor, 1))
        {
            // Draw axes
            g.DrawLine(axisPen, graphArea.Left, graphArea.Bottom, graphArea.Right, graphArea.Bottom); // X-axis
            g.DrawLine(axisPen, graphArea.Left, graphArea.Top, graphArea.Left, graphArea.Bottom); // Y-axis

            // Draw axis ticks and labels
            DrawAxisLabels(g, graphArea);
        }
    }

    private void DrawAxisLabels(Graphics g, Rectangle graphArea)
    {
        // X-axis labels
        int numXLabels = 6;
        for (int i = 0; i <= numXLabels; i++)
        {
            float x = graphArea.Left + (i * graphArea.Width / numXLabels);
            float value = xMin + (i * (xMax - xMin) / numXLabels);

            string label = value.ToString("0.##");
            SizeF labelSize = g.MeasureString(label, axisFont);

            g.DrawString(label, axisFont, Brushes.Black,
                x - labelSize.Width / 2,
                graphArea.Bottom + 5);
        }

        // Y-axis labels
        int numYLabels = 5;
        for (int i = 0; i <= numYLabels; i++)
        {
            float y = graphArea.Bottom - (i * graphArea.Height / numYLabels);
            float value = yMin + (i * (yMax - yMin) / numYLabels);

            string label = value.ToString("0.##");
            SizeF labelSize = g.MeasureString(label, axisFont);

            g.DrawString(label, axisFont, Brushes.Black,
                graphArea.Left - labelSize.Width - 5,
                y - labelSize.Height / 2);
        }

        // Axis titles
        using (StringFormat sf = new StringFormat())
        {
            // X-axis title
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;
            g.DrawString(xAxisTitle, axisFont, Brushes.Black,
                new PointF(graphArea.Left + graphArea.Width / 2,
                          graphArea.Bottom + 25), sf);

            // Y-axis title (rotated)
            g.TranslateTransform(graphArea.Left - 30, graphArea.Top + graphArea.Height / 2);
            g.RotateTransform(-90);
            sf.Alignment = StringAlignment.Center;
            g.DrawString(yAxisTitle, axisFont, Brushes.Black, 0, 0, sf);
            g.ResetTransform();
        }
    }

    private void DrawSeries(Graphics g, Rectangle graphArea, LineSeries series)
    {
        if (series.Points.Count < 2) return;

        List<PointF> screenPoints = new List<PointF>();

        foreach (var p in series.Points)
        {
            float x = graphArea.Left + (p.X - xMin) * graphArea.Width / (xMax - xMin);
            float y = graphArea.Bottom - (p.Y - yMin) * graphArea.Height / (yMax - yMin);

            // Clamp to graph area
            x = Math.Max(graphArea.Left, Math.Min(graphArea.Right, x));
            y = Math.Max(graphArea.Top, Math.Min(graphArea.Bottom, y));

            screenPoints.Add(new PointF(x, y));
        }

        // Draw line
        using (Pen linePen = new Pen(series.Color, lineThickness))
        {
            linePen.LineJoin = LineJoin.Round;
            linePen.StartCap = LineCap.Round;
            linePen.EndCap = LineCap.Round;

            g.DrawLines(linePen, screenPoints.ToArray());
        }

        // Draw points
        foreach (var point in screenPoints)
        {
            using (SolidBrush pointBrush = new SolidBrush(series.Color))
            {
                g.FillEllipse(pointBrush,
                    point.X - pointSize / 2,
                    point.Y - pointSize / 2,
                    pointSize, pointSize);

                // Add white border for better visibility
                using (Pen borderPen = new Pen(Color.White, 1))
                {
                    g.DrawEllipse(borderPen,
                        point.X - pointSize / 2,
                        point.Y - pointSize / 2,
                        pointSize, pointSize);
                }
            }
        }
    }

    private void DrawTitle(Graphics g)
    {
        using (StringFormat sf = new StringFormat())
        {
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;

            g.DrawString(title, titleFont, Brushes.Black,
                new PointF(this.ClientSize.Width / 2, 5), sf);
        }
    }

    private void DrawLegend(Graphics g)
    {
        if (series.Count == 0) return;

        int legendItemHeight = 20;
        int legendWidth = 120;
        int legendHeight = series.Count * legendItemHeight + 10;
        int legendX = this.ClientSize.Width - legendWidth - 10;
        int legendY = graphPadding.Top + 10;

        // Draw legend background
        using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(200, 255, 255, 255)))
        using (Pen borderPen = new Pen(Color.FromArgb(100, 100, 100), 1))
        {
            g.FillRectangle(bgBrush, legendX, legendY, legendWidth, legendHeight);
            g.DrawRectangle(borderPen, legendX, legendY, legendWidth, legendHeight);
        }

        // Draw legend items
        for (int i = 0; i < series.Count; i++)
        {
            int y = legendY + 5 + i * legendItemHeight;

            // Line sample
            using (Pen linePen = new Pen(series[i].Color, lineThickness))
            {
                g.DrawLine(linePen, legendX + 5, y + 8, legendX + 25, y + 8);
            }

            // Point sample
            using (SolidBrush pointBrush = new SolidBrush(series[i].Color))
            {
                g.FillEllipse(pointBrush, legendX + 13, y + 5, 6, 6);
            }

            // Series name
            g.DrawString(series[i].Name, axisFont, Brushes.Black,
                legendX + 35, y + 2);
        }
    }
}

// Series class to hold line data
public class LineSeries
{
    public string Name { get; set; }
    public Color Color { get; set; }
    public List<PointF> Points { get; set; }

    public LineSeries(string name, Color color, List<PointF> points)
    {
        Name = name;
        Color = color;
        Points = points ?? new List<PointF>();
    }

    public void AddPoint(float x, float y)
    {
        Points.Add(new PointF(x, y));
    }

    public void ClearPoints()
    {
        Points.Clear();
    }

    // Create a copy of this series
    public LineSeries Clone()
    {
        return new LineSeries(this.Name, this.Color, new List<PointF>(this.Points));
    }
}