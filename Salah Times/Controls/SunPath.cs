using System;
using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using SalahTimes.Core;

namespace SalahTimes.Controls
{
    /// <summary>
    /// The sun over one day: one smooth wave with its top at midday. The horizon crosses it at
    /// sunrise and sunset, so it really sits lower in summer and higher in winter.
    /// </summary>
    public sealed class SunPath : FrameworkElement
    {
        private const double DayMinutes = 1440;

        private static readonly DependencyProperty MinuteProperty = DependencyProperty.Register(
            "Minute", typeof(double), typeof(SunPath), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        private Prayer[] prayers;
        private double rise, set, noon;

        public void Update(DateTime now, Prayer[] today, DateTime sunrise)
        {
            bool first = prayers == null;
            prayers = today;
            rise = MinuteOf(sunrise);
            set = MinuteOf(today[3].At);
            noon = (rise + set) / 2;
            // The marker travels from midnight to its place when the window opens.
            this.Animate(MinuteProperty, MinuteOf(now), first ? 1100 : Motion.Slow);
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext context)
        {
            if (prayers == null || ActualWidth < 1 || ActualHeight < 1) return;
            double minute = (double)GetValue(MinuteProperty);
            double horizon = Level(rise);

            var curve = new StreamGeometry();
            using (StreamGeometryContext path = curve.Open())
            {
                path.BeginFigure(PointAt(0), true, false);
                for (int step = 1; step <= 160; step++) path.LineTo(PointAt(step * DayMinutes / 160), true, true);
            }
            curve.Freeze();

            // Daylight between the curve and the horizon.
            var daylight = new LinearGradientBrush(Palette.Accent.Alpha(0.5), Palette.Accent.Alpha(0.04), 90);
            context.PushClip(new RectangleGeometry(new Rect(X(rise), -20, X(set) - X(rise), horizon + 20)));
            context.DrawGeometry(daylight, null, DayArea(horizon));
            context.Pop();

            var dashes = new Pen(Palette.Sky.Alpha(0.28).Brush(), 1) { DashStyle = new DashStyle(new[] { 4.0, 6.0 }, 0) };
            context.DrawLine(dashes, new Point(0, horizon), new Point(ActualWidth, horizon));
            context.DrawGeometry(null, Line(Palette.Sky.Alpha(0.22), 2), curve);
            context.PushClip(new RectangleGeometry(new Rect(-4, -20, X(minute) + 4, ActualHeight + 40)));
            context.DrawGeometry(null, Line(Palette.Accent, 3), curve);
            context.Pop();

            bool names = ActualWidth > 520;
            foreach (Prayer prayer in prayers)
            {
                double at = MinuteOf(prayer.At);
                bool passed = at <= minute;
                context.DrawEllipse((passed ? Palette.Accent : Palette.Night).Brush(), Line(passed ? Palette.Accent : Palette.Sky, 2), PointAt(at), 5, 5);
                if (names) DrawName(context, prayer, at);
            }
            DrawNow(context, PointAt(minute), minute >= rise && minute < set);
        }

        private Geometry DayArea(double horizon)
        {
            var area = new StreamGeometry();
            using (StreamGeometryContext path = area.Open())
            {
                path.BeginFigure(new Point(X(rise), horizon), true, true);
                for (int step = 0; step <= 80; step++) path.LineTo(PointAt(rise + (set - rise) * step / 80), false, false);
            }
            area.Freeze();
            return area;
        }

        private void DrawName(DrawingContext context, Prayer prayer, double at)
        {
            var typeface = new Typeface(TextElement.GetFontFamily(this), FontStyles.Normal, FontWeights.Medium, FontStretches.Normal);
            var text = new FormattedText(prayer.Name, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 13,
                Palette.Muted.Brush(), VisualTreeHelper.GetDpi(this).PixelsPerDip);
            // Names sit on the inner side of the curve so the line never runs through them.
            double side = prayer.Id == PrayerId.Dreka ? -text.Width / 2 : at < noon ? 9 : -text.Width - 9;
            Point point = PointAt(at);
            var area = new Rect(point.X + side, point.Y + 9, text.Width, text.Height);
            // The sun or moon passes over a name now and then; it would show through behind it.
            if (!Rect.Inflate(area, 18, 18).Contains(PointAt((double)GetValue(MinuteProperty)))) context.DrawText(text, area.TopLeft);
        }

        private void DrawNow(DrawingContext context, Point point, bool day)
        {
            context.DrawEllipse(new RadialGradientBrush(Palette.Sky.Alpha(0.55), Palette.Sky.Alpha(0)), null, point, 42, 42);
            context.DrawEllipse(Palette.Sky.Alpha(0.22).Brush(), null, point, 22, 22);
            context.DrawEllipse(Brushes.White, null, point, 16, 16);
            context.PushTransform(new TranslateTransform(point.X - 9, point.Y - 9));
            context.PushTransform(new ScaleTransform(0.75, 0.75));
            context.DrawGeometry(null, Line(Palette.Accent, 2.5), (Geometry)FindResource(day ? "IconSun" : "IconMoon"));
            context.Pop();
            context.Pop();
        }

        private double X(double minute) => minute / DayMinutes * ActualWidth;

        private double Level(double minute) => ActualHeight * (0.5 - 0.42 * Math.Cos(2 * Math.PI * (minute - noon) / DayMinutes));

        private Point PointAt(double minute) => new Point(X(minute), Level(minute));

        private static double MinuteOf(DateTime utc) => PrayerTimes.Local(utc).TimeOfDay.TotalMinutes;

        private static Pen Line(Color color, double thickness) => new Pen(color.Brush(), thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
    }
}
