using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SalahTimes.Controls
{
    /// <summary>Four little bars that move while something is playing.</summary>
    public sealed class PlayingBars : FrameworkElement
    {
        public static readonly DependencyProperty PlayingProperty = DependencyProperty.Register(
            nameof(Playing), typeof(bool), typeof(PlayingBars), new PropertyMetadata(false, (sender, args) => ((PlayingBars)sender).Run()));

        private static readonly DependencyProperty PhaseProperty = DependencyProperty.Register(
            "Phase", typeof(double), typeof(PlayingBars), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public PlayingBars()
        {
            Width = 20;
            Height = 18;
            IsHitTestVisible = false;
            IsVisibleChanged += (sender, args) => Run();
        }

        public bool Playing { get => (bool)GetValue(PlayingProperty); set => SetValue(PlayingProperty, value); }

        protected override void OnRender(DrawingContext context)
        {
            double phase = (double)GetValue(PhaseProperty) * Math.PI * 2;
            for (int i = 0; i < 4; i++)
            {
                double height = Playing ? 5 + (ActualHeight - 5) * Math.Abs(Math.Sin(phase * (i % 2 + 1) + i * 1.3)) : 4;
                context.DrawRoundedRectangle(Brushes.White, null, new Rect(i * 5.5, (ActualHeight - height) / 2, 3.5, height), 1.75, 1.75);
            }
        }

        private void Run()
        {
            DoubleAnimation animation = null;
            if (Playing && IsVisible && Motion.Enabled)
            {
                animation = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(2.4)) { RepeatBehavior = RepeatBehavior.Forever };
                Timeline.SetDesiredFrameRate(animation, 30);
            }
            BeginAnimation(PhaseProperty, animation);
            InvalidateVisual();
        }
    }
}
