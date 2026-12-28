using System;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SalahTimes.Controls
{
    /// <summary>
    /// A scroll area where the mouse wheel glides instead of jumping. Each step only moves the
    /// target and the page keeps following it, because a touchpad sends a new step every few
    /// milliseconds and an animation that starts over each time would never get anywhere.
    /// </summary>
    public sealed class SmoothScroll : ScrollViewer
    {
        private const double WheelGlide = 0.07; // seconds until about two thirds of the way is done
        private const double TouchpadGlide = 0.02; // Windows already makes these steps smooth

        private double target;
        private double offset;
        private double glide;
        private TimeSpan? frame;
        private bool gliding;

        public SmoothScroll()
        {
            Unloaded += (sender, args) => Stop();
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            if (ScrollableHeight <= 0) return;
            e.Handled = true;
            if (!gliding) target = offset = VerticalOffset;
            target = Math.Max(0, Math.Min(ScrollableHeight, target - e.Delta * 0.9));
            glide = e.Delta % Mouse.MouseWheelDeltaForOneLine == 0 ? WheelGlide : TouchpadGlide;
            Glide();
        }

        /// <summary>Goes there by itself, for example to a part that just opened.</summary>
        public void GlideTo(double place)
        {
            if (!gliding) offset = VerticalOffset;
            target = Math.Max(0, Math.Min(ScrollableHeight, place));
            glide = WheelGlide * 1.6;
            Glide();
        }

        private void Glide()
        {
            if (!Motion.Enabled)
            {
                ScrollToVerticalOffset(target);
                return;
            }
            if (gliding) return;
            gliding = true;
            frame = null;
            CompositionTarget.Rendering += Follow;
        }

        private void Follow(object sender, EventArgs e)
        {
            // Something else moved the page, like the scroll bar or a shorter list.
            if (Math.Abs(VerticalOffset - offset) > 1)
            {
                Stop();
                return;
            }
            TimeSpan now = ((RenderingEventArgs)e).RenderingTime;
            double passed = frame is TimeSpan before ? (now - before).TotalSeconds : 1 / 60.0;
            if (passed <= 0) return;
            frame = now;
            offset += (target - offset) * (1 - Math.Exp(-passed / glide));
            if (Math.Abs(target - offset) < 0.5)
            {
                offset = target;
                Stop();
            }
            ScrollToVerticalOffset(offset);
        }

        private void Stop()
        {
            gliding = false;
            CompositionTarget.Rendering -= Follow;
        }
    }
}
