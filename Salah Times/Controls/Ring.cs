using System;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SalahTimes.Controls
{
    /// <summary>A circle that fills up, or goes round while nobody knows how long it takes.</summary>
    public sealed class Ring : FrameworkElement
    {
        public static readonly DependencyProperty ShareProperty = DependencyProperty.Register(
            nameof(Share), typeof(double), typeof(Ring), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty SpinningProperty = DependencyProperty.Register(
            nameof(Spinning), typeof(bool), typeof(Ring), new PropertyMetadata(false, (sender, args) => ((Ring)sender).Run()));

        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
            typeof(Ring), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

        private static readonly DependencyProperty TurnProperty = DependencyProperty.Register(
            "Turn", typeof(double), typeof(Ring), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public Ring()
        {
            IsHitTestVisible = false;
            IsVisibleChanged += (sender, args) => Run();
        }

        /// <summary>From 0 to 1.</summary>
        public double Share { get => (double)GetValue(ShareProperty); set => SetValue(ShareProperty, value); }
        public bool Spinning { get => (bool)GetValue(SpinningProperty); set => SetValue(SpinningProperty, value); }
        public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }
        public double Thickness { get; set; } = 2;

        /// <summary>Only comes up when it takes longer than a blink.</summary>
        public void ShowLate(bool value)
        {
            if (value == (Visibility == Visibility.Visible)) return;
            Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            if (value) this.Animate(OpacityProperty, 1, Motion.Normal, 0, 300);
        }

        protected override void OnRender(DrawingContext context)
        {
            double radius = (Math.Min(ActualWidth, ActualHeight) - Thickness) / 2;
            if (radius <= 0) return;
            var middle = new Point(ActualWidth / 2, ActualHeight / 2);
            context.PushOpacity(0.25);
            context.DrawEllipse(null, new Pen(Foreground, Thickness), middle, radius, radius);
            context.Pop();

            double share = Spinning ? 0.28 : Math.Min(0.9999, Share);
            if (share <= 0) return;
            double from = Spinning ? (double)GetValue(TurnProperty) : 0;
            var arc = new StreamGeometry();
            using (StreamGeometryContext line = arc.Open())
            {
                line.BeginFigure(At(from), false, false);
                line.ArcTo(At(from + share), new Size(radius, radius), 0, share > 0.5, SweepDirection.Clockwise, true, false);
            }
            context.DrawGeometry(null, new Pen(Foreground, Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, arc);

            Point At(double part)
            {
                double angle = (part - 0.25) * Math.PI * 2;
                return new Point(middle.X + radius * Math.Cos(angle), middle.Y + radius * Math.Sin(angle));
            }
        }

        private void Run()
        {
            DoubleAnimation animation = null;
            if (Spinning && IsVisible)
            {
                animation = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.9)) { RepeatBehavior = RepeatBehavior.Forever };
                Timeline.SetDesiredFrameRate(animation, 60);
            }
            BeginAnimation(TurnProperty, animation);
            InvalidateVisual();
        }
    }
}
