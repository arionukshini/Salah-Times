using System;
using System.Windows;
using System.Windows.Media;

namespace SalahTimes.Controls
{
    /// <summary>The night in three thirds, filled up to now, with a mark in the middle.</summary>
    public sealed class NightBar : FrameworkElement
    {
        private const double Gap = 4;
        private const double Thick = 16;

        private static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value", typeof(double), typeof(NightBar), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public void Set(double value) => this.Animate(ValueProperty, Math.Max(0, Math.Min(1, value)), 900);

        protected override void OnRender(DrawingContext context)
        {
            double value = (double)GetValue(ValueProperty);
            double top = (ActualHeight - Thick) / 2;
            double third = Math.Max(0, (ActualWidth - Gap * 2) / 3);

            context.PushClip(new RectangleGeometry(new Rect(0, top, ActualWidth, Thick), Thick / 2, Thick / 2));
            for (int i = 0; i < 3; i++)
            {
                double left = i * (third + Gap);
                double filled = Math.Max(0, Math.Min(1, value * 3 - i));
                context.DrawRoundedRectangle(Palette.Accent.Alpha(0.16).Brush(), null, new Rect(left, top, third, Thick), 4, 4);
                context.DrawRoundedRectangle(Palette.Accent.Brush(), null, new Rect(left, top, third * filled, Thick), 4, 4);
            }
            context.Pop();
            context.DrawRoundedRectangle(Palette.Sky.Brush(), null, new Rect(ActualWidth / 2 - 1.5, 0, 3, ActualHeight), 1.5, 1.5);
        }
    }
}
