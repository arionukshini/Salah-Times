using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SalahTimes.Controls
{
    /// <summary>A scroll area where the mouse wheel glides instead of jumping.</summary>
    public sealed class SmoothScroll : ScrollViewer
    {
        private static readonly DependencyProperty OffsetProperty = DependencyProperty.Register(
            "Offset", typeof(double), typeof(SmoothScroll),
            new PropertyMetadata(0.0, (sender, args) => ((SmoothScroll)sender).ScrollToVerticalOffset((double)args.NewValue)));

        private double target;
        private bool gliding;

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            if (ScrollableHeight <= 0) return;
            e.Handled = true;
            if (!gliding) target = VerticalOffset;
            target = Math.Max(0, Math.Min(ScrollableHeight, target - e.Delta * 0.9));
            gliding = true;
            this.Animate(OffsetProperty, target, Motion.Normal, VerticalOffset, done: () =>
            {
                if (Math.Abs(VerticalOffset - target) < 1) gliding = false;
            });
        }
    }
}
