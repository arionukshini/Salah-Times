using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace SalahTimes.Controls
{
    /// <summary>
    /// A line to pull along, used for the volume and for the place in a recitation.
    /// With levels it is drawn as the sound itself.
    /// </summary>
    public sealed class Scrubber : RangeBase
    {
        private const double BarWidth = 4;
        private const double BarGap = 3;
        private const double LabelRoom = 34;
        private static readonly Brush Near = Colors.White.Alpha(0.55).Brush();
        private static readonly Brush Rest = Colors.White.Alpha(0.24).Brush();

        private static readonly DependencyProperty RiseProperty = DependencyProperty.Register(
            "Rise", typeof(double), typeof(Scrubber), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        private float[] levels;
        private double? mouse; // where it is, from 0 to 1

        public Scrubber()
        {
            OverridesDefaultStyle = true; // drawn below, no template
            Cursor = Cursors.Hand;
        }

        /// <summary>The user chose another place.</summary>
        public event Action<double> Moved;

        /// <summary>Tells while it is being pulled already, and not only at the end.</summary>
        public bool Live { get; set; }

        public bool Pulling { get; private set; }

        /// <summary>The knob is always there, and not only under the mouse.</summary>
        public bool Knob { get; set; }

        /// <summary>The text over the mouse. Takes some room above the bars.</summary>
        public Func<double, string> Label { get; set; }

        public float[] Levels
        {
            set
            {
                if (levels == value) return;
                levels = value;
                if (value == null) BeginAnimation(RiseProperty, null);
                else this.Animate(RiseProperty, 1, 900, 0);
                InvalidateVisual();
            }
        }

        private double Share => Maximum > Minimum ? (Value - Minimum) / (Maximum - Minimum) : 0;

        protected override AutomationPeer OnCreateAutomationPeer() => new RangeBaseAutomationPeer(this);

        protected override void OnValueChanged(double oldValue, double newValue)
        {
            base.OnValueChanged(oldValue, newValue);
            InvalidateVisual();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            Focus();
            Pulling = CaptureMouse();
            Follow(e);
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Follow(e);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (!Pulling) return;
            if (!Live) Moved?.Invoke(Value);
            ReleaseMouseCapture();
            e.Handled = true;
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            Pulling = false;
            if (!IsMouseOver) mouse = null;
            InvalidateVisual();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if (!Pulling) mouse = null;
            InvalidateVisual();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int step = e.Key == Key.Right || e.Key == Key.Up ? 1 : e.Key == Key.Left || e.Key == Key.Down ? -1 : 0;
            if (step == 0) return;
            Value += step * SmallChange;
            Moved?.Invoke(Value);
            e.Handled = true;
        }

        protected override void OnRender(DrawingContext context)
        {
            context.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
            double top = Label == null ? 0 : LabelRoom;
            if (levels == null) DrawLine(context, top);
            else DrawBars(context, top);
            if (Label != null && mouse is double place) DrawLabel(context, place);
        }

        private void DrawLine(DrawingContext context, double top)
        {
            bool active = mouse != null || Pulling;
            double thick = active ? 6 : 4;
            double middle = top + (ActualHeight - top) / 2;
            double reach = ActualWidth * Share;
            context.DrawRoundedRectangle(Rest, null, new Rect(0, middle - thick / 2, ActualWidth, thick), thick / 2, thick / 2);
            context.DrawRoundedRectangle(Brushes.White, null, new Rect(0, middle - thick / 2, reach, thick), thick / 2, thick / 2);
            double round = Knob ? 9 : 7;
            if (active || Knob) context.DrawEllipse(Brushes.White, null, new Point(Math.Max(round, Math.Min(ActualWidth - round, reach)), middle), round, round);
        }

        private void DrawBars(DrawingContext context, double top)
        {
            double rise = (double)GetValue(RiseProperty);
            double height = ActualHeight - top;
            int count = Math.Max(1, (int)((ActualWidth + BarGap) / (BarWidth + BarGap)));
            double step = (ActualWidth + BarGap) / count;
            double reach = ActualWidth * Share;
            double near = mouse is double place ? ActualWidth * place : 0;
            for (int i = 0; i < count; i++)
            {
                // They come up one after the other, from left to right.
                double up = Math.Max(0, Math.Min(1, rise * 2 - (double)i / count));
                double tall = Math.Max(BarWidth, height * Level(i, count) * up);
                var bar = new Rect(i * step, top + (height - tall) / 2, BarWidth, tall);
                Brush brush = bar.Right <= reach ? Brushes.White : bar.Right <= near ? Near : Rest;
                context.DrawRoundedRectangle(brush, null, bar, BarWidth / 2, BarWidth / 2);
                if (bar.Left >= reach || bar.Right <= reach) continue;
                context.PushClip(new RectangleGeometry(new Rect(bar.Left, bar.Top, reach - bar.Left, bar.Height)));
                context.DrawRoundedRectangle(Brushes.White, null, bar, BarWidth / 2, BarWidth / 2);
                context.Pop();
            }
        }

        /// <summary>The middle of all values that fall on one bar, with the quiet ones lower so the pauses stand out.</summary>
        private double Level(int bar, int count)
        {
            int from = bar * levels.Length / count;
            int to = Math.Max(from + 1, (bar + 1) * levels.Length / count);
            double sum = 0;
            for (int i = from; i < to; i++) sum += levels[i];
            return Math.Pow(sum / (to - from), 1.8);
        }

        private void DrawLabel(DrawingContext context, double place)
        {
            var text = new FormattedText(Label(Minimum + place * (Maximum - Minimum)), CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface(FontFamily, FontStyles.Normal, FontWeights.Medium, FontStretches.Normal), 13, Palette.Night.Brush(), VisualTreeHelper.GetDpi(this).PixelsPerDip);
            double width = text.Width + 18;
            double left = Math.Max(0, Math.Min(ActualWidth - width, ActualWidth * place - width / 2));
            context.DrawRoundedRectangle(Brushes.White, null, new Rect(left, 0, width, 24), 12, 12);
            context.DrawText(text, new Point(left + 9, 12 - text.Height / 2));
        }

        private void Follow(MouseEventArgs e)
        {
            mouse = ActualWidth > 0 ? Math.Max(0, Math.Min(1, e.GetPosition(this).X / ActualWidth)) : 0;
            if (Pulling)
            {
                Value = Minimum + mouse.Value * (Maximum - Minimum);
                if (Live) Moved?.Invoke(Value);
            }
            InvalidateVisual();
        }
    }
}
