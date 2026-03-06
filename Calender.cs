using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

public class AestheticCalendar : Control
{
    // Private fields
    private DateTime currentDate;
    private DateTime displayedMonth;
    private Dictionary<DateTime, CalendarDayInfo> dayInfoCache;
    private Size daySize;
    private int daysPerRow = 7;
    private int rowsPerMonth = 6;
    private Padding dayPadding = new Padding(2);
    private Timer animationTimer;
    private float monthTransitionOffset = 0;
    private bool isTransitioning = false;
    private DateTime targetMonth;

    // Colors and styling
    private Color headerBackgroundColor = Color.FromArgb(52, 73, 94);
    private Color headerTextColor = Color.White;
    private Color dayBackgroundColor = Color.FromArgb(255, 255, 255);
    private Color dayBorderColor = Color.FromArgb(220, 220, 220);
    private Color currentDayBackgroundColor = Color.FromArgb(52, 152, 219);
    private Color currentDayTextColor = Color.White;
    private Color selectedDayBackgroundColor = Color.FromArgb(46, 204, 113);
    private Color selectedDayTextColor = Color.White;
    private Color weekendDayColor = Color.FromArgb(241, 241, 241);
    private Color otherMonthDayColor = Color.FromArgb(200, 200, 200);
    private Color dayTextColor = Color.FromArgb(50, 50, 50);
    private Color todayIndicatorColor = Color.FromArgb(231, 76, 60);

    // Fonts - initialize with default values
    private Font headerFont;
    private Font dayFont;
    private Font dayOfWeekFont;

    // Selection
    private DateTime? selectedDate;
    private DateTime? hoverDate;
    private bool showWeekNumbers = false;
    private bool showTodayHighlight = true;
    private bool showMonthTransition = true;

    // Events
    public event EventHandler<DateChangedEventArgs> DateChanged;
    public event EventHandler<DateSelectedEventArgs> DateSelected;

    public AestheticCalendar()
    {
        this.DoubleBuffered = true;
        this.ResizeRedraw = true;
        this.SetStyle(ControlStyles.Selectable, true);
        this.TabStop = true;

        // Initialize dates
        currentDate = DateTime.Today;
        displayedMonth = new DateTime(currentDate.Year, currentDate.Month, 1);
        targetMonth = displayedMonth;

        // Initialize fonts with safe default values
        InitializeFonts();

        // Initialize day info cache
        dayInfoCache = new Dictionary<DateTime, CalendarDayInfo>();

        // Setup mouse events
        this.MouseClick += AestheticCalendar_MouseClick;
        this.MouseMove += AestheticCalendar_MouseMove;
        this.MouseLeave += AestheticCalendar_MouseLeave;

        // Setup animation timer
        animationTimer = new Timer();
        animationTimer.Interval = 16; // ~60 FPS
        animationTimer.Tick += AnimationTimer_Tick;

        // Set minimum size
        this.MinimumSize = new Size(300, 250);
    }

    private void InitializeFonts()
    {
        // Use safe default font sizes
        headerFont = new Font("Segoe UI", 12, FontStyle.Bold);
        dayOfWeekFont = new Font("Segoe UI", 9, FontStyle.Bold);
        dayFont = new Font("Segoe UI", 9, FontStyle.Regular);
    }

    private void UpdateFonts()
    {
        if (this.Height <= 0) return;

        try
        {
            float baseSize = Math.Max(6, this.Height / 20f); // Ensure minimum font size

            // Dispose old fonts
            headerFont?.Dispose();
            dayOfWeekFont?.Dispose();
            dayFont?.Dispose();

            headerFont = new Font("Segoe UI", Math.Min(24, baseSize * 1.2f), FontStyle.Bold);
            dayOfWeekFont = new Font("Segoe UI", Math.Min(16, baseSize * 0.8f), FontStyle.Bold);
            dayFont = new Font("Segoe UI", Math.Min(18, baseSize * 0.9f), FontStyle.Regular);
        }
        catch
        {
            // Fallback to default fonts if calculation fails
            InitializeFonts();
        }
    }

    // Properties (same as before)
    [Category("Behavior")]
    [Description("The currently displayed month")]
    public DateTime DisplayedMonth
    {
        get { return displayedMonth; }
        set
        {
            DateTime newMonth = new DateTime(value.Year, value.Month, 1);
            if (displayedMonth != newMonth)
            {
                if (showMonthTransition && !isTransitioning)
                {
                    StartMonthTransition(newMonth);
                }
                else
                {
                    displayedMonth = newMonth;
                    targetMonth = newMonth;
                    Invalidate();
                }
                OnDateChanged(new DateChangedEventArgs(displayedMonth, currentDate));
            }
        }
    }

    [Category("Behavior")]
    [Description("The currently selected date")]
    public DateTime? SelectedDate
    {
        get { return selectedDate; }
        set
        {
            if (selectedDate != value)
            {
                selectedDate = value;
                if (value.HasValue)
                {
                    OnDateSelected(new DateSelectedEventArgs(value.Value));
                }
                Invalidate();
            }
        }
    }

    [Category("Appearance")]
    [Description("Header background color")]
    public Color HeaderBackgroundColor
    {
        get { return headerBackgroundColor; }
        set { headerBackgroundColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Header text color")]
    public Color HeaderTextColor
    {
        get { return headerTextColor; }
        set { headerTextColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Current day background color")]
    public Color CurrentDayBackgroundColor
    {
        get { return currentDayBackgroundColor; }
        set { currentDayBackgroundColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Selected day background color")]
    public Color SelectedDayBackgroundColor
    {
        get { return selectedDayBackgroundColor; }
        set { selectedDayBackgroundColor = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Show week numbers")]
    public bool ShowWeekNumbers
    {
        get { return showWeekNumbers; }
        set { showWeekNumbers = value; Invalidate(); }
    }

    [Category("Appearance")]
    [Description("Show today highlight")]
    public bool ShowTodayHighlight
    {
        get { return showTodayHighlight; }
        set { showTodayHighlight = value; Invalidate(); }
    }

    [Category("Behavior")]
    [Description("Enable month transition animations")]
    public bool ShowMonthTransition
    {
        get { return showMonthTransition; }
        set { showMonthTransition = value; }
    }

    // Public methods (same as before)
    public void GoToNextMonth()
    {
        DisplayedMonth = displayedMonth.AddMonths(1);
    }

    public void GoToPreviousMonth()
    {
        DisplayedMonth = displayedMonth.AddMonths(-1);
    }

    public void GoToToday()
    {
        DisplayedMonth = new DateTime(currentDate.Year, currentDate.Month, 1);
        SelectedDate = currentDate;
    }

    public void GoToDate(DateTime date)
    {
        DisplayedMonth = new DateTime(date.Year, date.Month, 1);
        SelectedDate = date;
    }

    // Protected methods
    protected virtual void OnDateChanged(DateChangedEventArgs e)
    {
        DateChanged?.Invoke(this, e);
    }

    protected virtual void OnDateSelected(DateSelectedEventArgs e)
    {
        DateSelected?.Invoke(this, e);
    }

    private void StartMonthTransition(DateTime newMonth)
    {
        targetMonth = newMonth;
        isTransitioning = true;
        monthTransitionOffset = displayedMonth > targetMonth ? -1 : 1;
        animationTimer.Start();
    }

    private void AnimationTimer_Tick(object sender, EventArgs e)
    {
        if (!isTransitioning) return;

        // Smooth transition
        float step = 0.15f;
        if (Math.Abs(monthTransitionOffset) <= step)
        {
            // End transition
            monthTransitionOffset = 0;
            isTransitioning = false;
            displayedMonth = targetMonth;
            animationTimer.Stop();
        }
        else
        {
            // Continue transition
            monthTransitionOffset -= Math.Sign(monthTransitionOffset) * step;
        }

        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (this.Height > 0)
        {
            UpdateFonts();
            CalculateDaySize();
        }
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Ensure fonts are set when handle is created
        if (this.Height > 0)
        {
            UpdateFonts();
        }
    }

    private void CalculateDaySize()
    {
        if (this.ClientSize.Width <= 0 || this.ClientSize.Height <= 0) return;

        int availableWidth = this.ClientSize.Width - (showWeekNumbers ? 30 : 0) - dayPadding.Horizontal;
        int availableHeight = this.ClientSize.Height - 70 - dayPadding.Vertical; // Subtract header and day of week

        if (availableWidth > 0 && availableHeight > 0)
        {
            daySize = new Size(
                availableWidth / daysPerRow,
                availableHeight / rowsPerMonth
            );
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        if (this.ClientSize.Width <= 0 || this.ClientSize.Height <= 0) return;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = TextRenderingHint.AntiAlias;

        CalculateDaySize();

        // Draw background
        using (LinearGradientBrush bgBrush = new LinearGradientBrush(
            this.ClientRectangle,
            Color.FromArgb(250, 250, 250),
            Color.FromArgb(240, 240, 240),
            90))
        {
            e.Graphics.FillRectangle(bgBrush, this.ClientRectangle);
        }

        // Draw header
        DrawHeader(e.Graphics);

        // Draw day headers
        DrawDayHeaders(e.Graphics);

        // Draw calendar days with transition effect
        if (isTransitioning && daySize.Width > 0 && daySize.Height > 0)
        {
            DrawTransitioningMonth(e.Graphics);
        }
        else if (daySize.Width > 0 && daySize.Height > 0)
        {
            DrawMonth(e.Graphics, displayedMonth, 0);
        }

        // Draw border
        DrawBorder(e.Graphics);
    }

    private void DrawHeader(Graphics g)
    {
        Rectangle headerRect = new Rectangle(0, 0, this.ClientSize.Width, 40);

        // Draw header background with gradient
        using (LinearGradientBrush headerBrush = new LinearGradientBrush(
            headerRect,
            headerBackgroundColor,
            LightenColor(headerBackgroundColor, 20),
            90))
        {
            g.FillRectangle(headerBrush, headerRect);
        }

        // Draw header text
        string monthText = displayedMonth.ToString("MMMM yyyy", CultureInfo.CurrentCulture);
        SizeF textSize = g.MeasureString(monthText, headerFont);

        using (StringFormat sf = new StringFormat())
        {
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;

            // Draw text shadow
            Rectangle shadowRect = new Rectangle(headerRect.X + 1, headerRect.Y + 1, headerRect.Width, headerRect.Height);
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(50, 0, 0, 0)))
            {
                g.DrawString(monthText, headerFont, shadowBrush, shadowRect, sf);
            }

            // Draw text
            using (SolidBrush textBrush = new SolidBrush(headerTextColor))
            {
                g.DrawString(monthText, headerFont, textBrush, headerRect, sf);
            }
        }

        // Draw navigation arrows
        DrawNavigationArrows(g, headerRect);
    }

    private void DrawNavigationArrows(Graphics g, Rectangle headerRect)
    {
        int arrowSize = 20;
        int arrowY = headerRect.Y + (headerRect.Height - arrowSize) / 2;

        // Left arrow
        Rectangle leftArrowRect = new Rectangle(10, arrowY, arrowSize, arrowSize);
        DrawArrow(g, leftArrowRect, true, leftArrowRect.Contains(PointToClient(MousePosition)));

        // Right arrow
        Rectangle rightArrowRect = new Rectangle(this.ClientSize.Width - arrowSize - 10, arrowY, arrowSize, arrowSize);
        DrawArrow(g, rightArrowRect, false, rightArrowRect.Contains(PointToClient(MousePosition)));
    }

    private void DrawArrow(Graphics g, Rectangle rect, bool left, bool hover)
    {
        using (SolidBrush arrowBrush = new SolidBrush(hover ? Color.White : Color.FromArgb(200, 255, 255, 255)))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Point[] arrowPoints;
            if (left)
            {
                arrowPoints = new Point[]
                {
                    new Point(rect.Right - 5, rect.Top + 3),
                    new Point(rect.Left + 5, rect.Top + rect.Height / 2),
                    new Point(rect.Right - 5, rect.Bottom - 3)
                };
            }
            else
            {
                arrowPoints = new Point[]
                {
                    new Point(rect.Left + 5, rect.Top + 3),
                    new Point(rect.Right - 5, rect.Top + rect.Height / 2),
                    new Point(rect.Left + 5, rect.Bottom - 3)
                };
            }

            g.FillPolygon(arrowBrush, arrowPoints);
        }
    }

    private void DrawDayHeaders(Graphics g)
    {
        string[] dayNames = CultureInfo.CurrentCulture.DateTimeFormat.AbbreviatedDayNames;
        if (CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek != DayOfWeek.Monday)
        {
            // Reorder days based on culture
            dayNames = ReorderDaysForCulture(dayNames);
        }

        int startX = showWeekNumbers ? 30 : 0;

        for (int i = 0; i < daysPerRow; i++)
        {
            Rectangle dayHeaderRect = new Rectangle(
                startX + i * daySize.Width,
                45,
                daySize.Width,
                20
            );

            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;

                using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(100, 100, 100)))
                {
                    g.DrawString(dayNames[i], dayOfWeekFont, textBrush, dayHeaderRect, sf);
                }
            }
        }
    }

    private string[] ReorderDaysForCulture(string[] days)
    {
        List<string> reordered = new List<string>();
        int firstDay = (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;

        for (int i = 0; i < 7; i++)
        {
            reordered.Add(days[(firstDay + i) % 7]);
        }

        return reordered.ToArray();
    }

    private void DrawMonth(Graphics g, DateTime month, float offsetX)
    {
        if (daySize.Width <= 0 || daySize.Height <= 0) return;

        DateTime firstOfMonth = new DateTime(month.Year, month.Month, 1);
        int daysInMonth = DateTime.DaysInMonth(month.Year, month.Month);
        int startDayOfWeek = ((int)firstOfMonth.DayOfWeek - (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek + 7) % 7;

        int startX = showWeekNumbers ? 30 : 0;
        int startY = 70;

        // Draw previous month days
        DateTime prevMonth = month.AddMonths(-1);
        int daysInPrevMonth = DateTime.DaysInMonth(prevMonth.Year, prevMonth.Month);
        int prevMonthStartDay = daysInPrevMonth - startDayOfWeek + 1;

        for (int i = 0; i < startDayOfWeek; i++)
        {
            int day = prevMonthStartDay + i;
            DateTime date = new DateTime(prevMonth.Year, prevMonth.Month, day);

            Rectangle dayRect = new Rectangle(
                startX + i * daySize.Width + (int)offsetX,
                startY,
                daySize.Width,
                daySize.Height
            );

            DrawDay(g, dayRect, date, true, false);
        }

        // Draw current month days
        int row = 0;
        int col = startDayOfWeek;

        for (int day = 1; day <= daysInMonth; day++)
        {
            DateTime date = new DateTime(month.Year, month.Month, day);

            if (col >= daysPerRow)
            {
                col = 0;
                row++;
                startY += daySize.Height;
            }

            Rectangle dayRect = new Rectangle(
                startX + col * daySize.Width + (int)offsetX,
                startY,
                daySize.Width,
                daySize.Height
            );

            bool isCurrentMonth = true;
            bool isSelected = selectedDate.HasValue && selectedDate.Value.Date == date;

            DrawDay(g, dayRect, date, isCurrentMonth, isSelected);

            col++;
        }

        // Draw next month days
        if (col < daysPerRow || row < rowsPerMonth - 1)
        {
            DateTime nextMonth = month.AddMonths(1);
            int nextMonthDay = 1;

            while (row < rowsPerMonth)
            {
                while (col < daysPerRow && row < rowsPerMonth)
                {
                    DateTime date = new DateTime(nextMonth.Year, nextMonth.Month, nextMonthDay);

                    Rectangle dayRect = new Rectangle(
                        startX + col * daySize.Width + (int)offsetX,
                        startY,
                        daySize.Width,
                        daySize.Height
                    );

                    DrawDay(g, dayRect, date, false, false);

                    nextMonthDay++;
                    col++;
                }
                col = 0;
                row++;
                startY += daySize.Height;
            }
        }
    }

    private void DrawTransitioningMonth(Graphics g)
    {
        if (daySize.Width <= 0) return;

        if (monthTransitionOffset > 0)
        {
            // Moving to next month
            DrawMonth(g, displayedMonth, -monthTransitionOffset * daySize.Width);
            DrawMonth(g, targetMonth, (1 - monthTransitionOffset) * daySize.Width);
        }
        else
        {
            // Moving to previous month
            DrawMonth(g, targetMonth, (1 + monthTransitionOffset) * daySize.Width);
            DrawMonth(g, displayedMonth, -monthTransitionOffset * daySize.Width);
        }
    }

    private void DrawDay(Graphics g, Rectangle rect, DateTime date, bool isCurrentMonth, bool isSelected)
    {
        // Draw day background
        Color bgColor = GetDayBackgroundColor(date, isCurrentMonth, isSelected);

        using (SolidBrush bgBrush = new SolidBrush(bgColor))
        {
            g.FillRectangle(bgBrush, rect);
        }

        // Draw day border
        using (Pen borderPen = new Pen(dayBorderColor, 1))
        {
            g.DrawRectangle(borderPen, rect);
        }

        // Draw today indicator
        if (showTodayHighlight && date.Date == currentDate.Date)
        {
            using (Pen todayPen = new Pen(todayIndicatorColor, 2))
            {
                g.DrawRectangle(todayPen, rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2);
            }
        }

        // Draw hover effect
        if (hoverDate.HasValue && hoverDate.Value.Date == date.Date)
        {
            using (SolidBrush hoverBrush = new SolidBrush(Color.FromArgb(30, 0, 120, 215)))
            {
                g.FillRectangle(hoverBrush, rect);
            }
        }

        // Draw day number
        string dayText = date.Day.ToString();
        Color textColor = GetDayTextColor(date, isCurrentMonth, isSelected);

        using (StringFormat sf = new StringFormat())
        {
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;

            using (SolidBrush textBrush = new SolidBrush(textColor))
            {
                g.DrawString(dayText, dayFont, textBrush, rect, sf);
            }
        }

        // Draw week number if enabled
        if (showWeekNumbers && rect.X <= 30)
        {
            DrawWeekNumber(g, rect, date);
        }
    }

    private Color GetDayBackgroundColor(DateTime date, bool isCurrentMonth, bool isSelected)
    {
        if (isSelected)
        {
            return selectedDayBackgroundColor;
        }

        if (date.Date == currentDate.Date)
        {
            return currentDayBackgroundColor;
        }

        if (!isCurrentMonth)
        {
            return Color.FromArgb(250, 250, 250);
        }

        if (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday)
        {
            return weekendDayColor;
        }

        return dayBackgroundColor;
    }

    private Color GetDayTextColor(DateTime date, bool isCurrentMonth, bool isSelected)
    {
        if (isSelected || date.Date == currentDate.Date)
        {
            return Color.White;
        }

        if (!isCurrentMonth)
        {
            return otherMonthDayColor;
        }

        return dayTextColor;
    }

    private void DrawWeekNumber(Graphics g, Rectangle rect, DateTime date)
    {
        CultureInfo ci = CultureInfo.CurrentCulture;
        int weekNum = ci.Calendar.GetWeekOfYear(date, ci.DateTimeFormat.CalendarWeekRule, ci.DateTimeFormat.FirstDayOfWeek);

        Rectangle weekRect = new Rectangle(
            0,
            rect.Y,
            25,
            rect.Height
        );

        using (StringFormat sf = new StringFormat())
        {
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;

            using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(150, 150, 150)))
            {
                g.DrawString(weekNum.ToString(), dayFont, textBrush, weekRect, sf);
            }
        }
    }

    private void DrawBorder(Graphics g)
    {
        using (Pen borderPen = new Pen(Color.FromArgb(200, 200, 200), 1))
        {
            g.DrawRectangle(borderPen, 0, 0, this.ClientSize.Width - 1, this.ClientSize.Height - 1);
        }
    }

    private Color LightenColor(Color color, int amount)
    {
        return Color.FromArgb(
            color.A,
            Math.Min(255, color.R + amount),
            Math.Min(255, color.G + amount),
            Math.Min(255, color.B + amount)
        );
    }

    // Mouse event handlers
    private void AestheticCalendar_MouseClick(object sender, MouseEventArgs e)
    {
        // Check navigation arrows
        if (e.Y < 40)
        {
            if (e.X < 40)
            {
                GoToPreviousMonth();
                return;
            }
            else if (e.X > this.ClientSize.Width - 40)
            {
                GoToNextMonth();
                return;
            }
        }

        // Check day selection
        DateTime? clickedDate = GetDateFromPosition(e.Location);
        if (clickedDate.HasValue)
        {
            SelectedDate = clickedDate.Value;
        }
    }

    private void AestheticCalendar_MouseMove(object sender, MouseEventArgs e)
    {
        DateTime? newHoverDate = GetDateFromPosition(e.Location);
        if (newHoverDate != hoverDate)
        {
            hoverDate = newHoverDate;
            Invalidate();
        }
    }

    private void AestheticCalendar_MouseLeave(object sender, EventArgs e)
    {
        hoverDate = null;
        Invalidate();
    }

    private DateTime? GetDateFromPosition(Point point)
    {
        if (point.Y < 70 || daySize.Height <= 0 || daySize.Width <= 0) return null; // Above day grid

        int startX = showWeekNumbers ? 30 : 0;
        int row = (point.Y - 70) / daySize.Height;
        int col = (point.X - startX) / daySize.Width;

        if (row < 0 || row >= rowsPerMonth || col < 0 || col >= daysPerRow)
        {
            return null;
        }

        // Calculate date based on grid position
        DateTime firstOfMonth = new DateTime(displayedMonth.Year, displayedMonth.Month, 1);
        int startDayOfWeek = ((int)firstOfMonth.DayOfWeek - (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek + 7) % 7;

        int dayNumber = row * daysPerRow + col - startDayOfWeek + 1;
        DateTime date = firstOfMonth.AddDays(dayNumber - 1);

        return date;
    }

    protected override bool IsInputKey(Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Left:
            case Keys.Right:
            case Keys.Up:
            case Keys.Down:
            case Keys.PageUp:
            case Keys.PageDown:
            case Keys.Home:
                return true;
        }
        return base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (!selectedDate.HasValue)
        {
            selectedDate = currentDate;
        }

        DateTime newDate = selectedDate.Value;

        switch (e.KeyCode)
        {
            case Keys.Left:
                newDate = newDate.AddDays(-1);
                break;
            case Keys.Right:
                newDate = newDate.AddDays(1);
                break;
            case Keys.Up:
                newDate = newDate.AddDays(-7);
                break;
            case Keys.Down:
                newDate = newDate.AddDays(7);
                break;
            case Keys.PageUp:
                newDate = newDate.AddMonths(-1);
                break;
            case Keys.PageDown:
                newDate = newDate.AddMonths(1);
                break;
            case Keys.Home:
                newDate = currentDate;
                break;
        }

        // Ensure we stay in valid range
        if (newDate.Year >= 1900 && newDate.Year <= 2100)
        {
            SelectedDate = newDate;
            if (newDate.Month != displayedMonth.Month || newDate.Year != displayedMonth.Year)
            {
                DisplayedMonth = new DateTime(newDate.Year, newDate.Month, 1);
            }
        }
    }

    // Clean up resources
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            animationTimer?.Dispose();
            headerFont?.Dispose();
            dayFont?.Dispose();
            dayOfWeekFont?.Dispose();
        }
        base.Dispose(disposing);
    }
}

// Event args classes
public class DateChangedEventArgs : EventArgs
{
    public DateTime NewMonth { get; }
    public DateTime CurrentDate { get; }

    public DateChangedEventArgs(DateTime newMonth, DateTime currentDate)
    {
        NewMonth = newMonth;
        CurrentDate = currentDate;
    }
}

public class DateSelectedEventArgs : EventArgs
{
    public DateTime SelectedDate { get; }

    public DateSelectedEventArgs(DateTime selectedDate)
    {
        SelectedDate = selectedDate;
    }
}

// Day info class for caching
public class CalendarDayInfo
{
    public DateTime Date { get; set; }
    public bool IsCurrentMonth { get; set; }
    public bool IsToday { get; set; }
    public bool IsSelected { get; set; }
    public bool IsWeekend { get; set; }
    public string DisplayText { get; set; }
    public Color BackColor { get; set; }
    public Color TextColor { get; set; }
}