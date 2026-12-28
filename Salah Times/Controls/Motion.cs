using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SalahTimes.Controls
{
    /// <summary>Every animation goes through here: one curve, and none when Windows has animations off.</summary>
    internal static class Motion
    {
        public const int Leaving = 110;
        public const int Quick = 180;
        public const int Normal = 320;
        public const int Slow = 520;

        private static readonly IEasingFunction Ease = new QuinticEase { EasingMode = EasingMode.EaseOut };

        public static bool Enabled => SystemParameters.ClientAreaAnimation;

        /// <param name="rate">Frames a second, for small things that move all the time. Without it, as many as the screen shows.</param>
        public static void Animate(this IAnimatable target, DependencyProperty property, double to, int ms = Normal, double? from = null, int delay = 0, Action done = null, int? rate = null)
        {
            var animation = new DoubleAnimation(to, Length(ms)) { From = from, EasingFunction = Ease, BeginTime = Delay(delay) };
            if (rate != null) Timeline.SetDesiredFrameRate(animation, rate);
            if (done != null) animation.Completed += (sender, args) => done();
            target.BeginAnimation(property, animation);
        }

        public static void Animate(this SolidColorBrush brush, Color to, int ms = Quick)
        {
            brush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(to, Length(ms)) { EasingFunction = Ease });
        }

        /// <summary>Fades an element in while it slides to its place.</summary>
        public static void Enter(this UIElement element, double x = 0, double y = 18, int delay = 0, int ms = 450)
        {
            var move = new TranslateTransform(x, y);
            element.RenderTransform = move;
            if (delay > 0) element.Opacity = 0;
            element.Animate(UIElement.OpacityProperty, 1, ms, 0, delay);
            move.Animate(TranslateTransform.XProperty, 0, ms, x, delay);
            move.Animate(TranslateTransform.YProperty, 0, ms, y, delay);
        }

        public static void Leave(this UIElement element, double x, Action done)
        {
            var move = new TranslateTransform();
            element.RenderTransform = move;
            element.Animate(UIElement.OpacityProperty, 0, Leaving, done: done);
            move.Animate(TranslateTransform.XProperty, x, Leaving);
        }

        private static Duration Length(int ms) => TimeSpan.FromMilliseconds(Enabled ? ms : 0);

        private static TimeSpan Delay(int ms) => TimeSpan.FromMilliseconds(Enabled ? ms : 0);
    }
}
