using System;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace SalahTimes.Controls
{
    /// <summary>On/off switch with a knob that slides.</summary>
    public sealed class Switch : ToggleButton
    {
        private static readonly Color RestLine = Color.FromRgb(0x21, 0x3D, 0x5A);

        private static readonly DependencyProperty PositionProperty = DependencyProperty.Register(
            "Position", typeof(double), typeof(Switch), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public Switch()
        {
            OverridesDefaultStyle = true; // drawn below, no template
            Width = 54;
            Height = 32;
        }

        protected override void OnChecked(RoutedEventArgs e)
        {
            Slide(1);
            base.OnChecked(e);
        }

        protected override void OnUnchecked(RoutedEventArgs e)
        {
            Slide(0);
            base.OnUnchecked(e);
        }

        protected override void OnRender(DrawingContext context)
        {
            double position = (double)GetValue(PositionProperty);
            var edge = new Pen(Mix(RestLine, Palette.Accent, position).Brush(), 1);
            context.DrawRoundedRectangle(Mix(Palette.Raised, Palette.Accent, position).Brush(), edge,
                new Rect(0.5, 0.5, ActualWidth - 1, ActualHeight - 1), ActualHeight / 2, ActualHeight / 2);
            // The knob stretches a little halfway.
            double stretch = 6 * Math.Sin(position * Math.PI);
            var knob = new Rect(4 + position * (ActualWidth - 32) - stretch / 2, 4, 24 + stretch, 24);
            context.DrawRoundedRectangle(Mix(Palette.Faint, Colors.White, position).Brush(), null, knob, 12, 12);
        }

        private void Slide(double to) => this.Animate(PositionProperty, to, IsLoaded ? Motion.Normal : 0);

        private static Color Mix(Color from, Color to, double amount) => Color.FromRgb(
            (byte)(from.R + (to.R - from.R) * amount),
            (byte)(from.G + (to.G - from.G) * amount),
            (byte)(from.B + (to.B - from.B) * amount));
    }
}
