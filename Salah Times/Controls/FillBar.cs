using System;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Media;

namespace SalahTimes.Controls
{
    /// <summary>The progress of the day: a round bar that glides to its new place.</summary>
    public sealed class FillBar : FrameworkElement
    {
        public static readonly DependencyProperty ShareProperty = DependencyProperty.Register(
            nameof(Share), typeof(double), typeof(FillBar), new PropertyMetadata(0.0, (sender, args) => ((FillBar)sender).Glide()));

        public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
            nameof(Fill), typeof(Brush), typeof(FillBar), new FrameworkPropertyMetadata(MakeFill(), FrameworkPropertyMetadataOptions.AffectsRender));

        private static readonly DependencyProperty ReachProperty = DependencyProperty.Register(
            "Reach", typeof(double), typeof(FillBar), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        private static readonly Brush Track = Palette.Sky.Alpha(0.16).Brush();

        public FillBar()
        {
            Height = 10;
            IsHitTestVisible = false;
        }

        /// <summary>From 0 to 1.</summary>
        public double Share { get => (double)GetValue(ShareProperty); set => SetValue(ShareProperty, value); }

        public Brush Fill { get => (Brush)GetValue(FillProperty); set => SetValue(FillProperty, value); }

        protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

        protected override void OnRender(DrawingContext context)
        {
            double round = ActualHeight / 2;
            context.DrawRoundedRectangle(Track, null, new Rect(RenderSize), round, round);
            double reach = (double)GetValue(ReachProperty);
            if (reach <= 0) return;
            // Never narrower than a circle, or the first bit would look cut off.
            context.DrawRoundedRectangle(Fill, null, new Rect(0, 0, Math.Max(Math.Min(ActualHeight, ActualWidth), ActualWidth * reach), ActualHeight), round, round);
        }

        private void Glide() => this.Animate(ReachProperty, Math.Max(0, Math.Min(1, Share)), IsVisible ? 700 : 0);

        private static Brush MakeFill()
        {
            var brush = new LinearGradientBrush(Palette.Accent, Palette.Sky, 0);
            brush.Freeze();
            return brush;
        }
    }
}
