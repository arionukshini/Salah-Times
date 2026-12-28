using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SalahTimes.Controls
{
    /// <summary>A card with a blue light inside that follows the mouse.</summary>
    public class LightBorder : Border
    {
        private readonly RadialGradientBrush light = new RadialGradientBrush(Palette.Accent.Alpha(0.36), Palette.Accent.Alpha(0))
        {
            MappingMode = BrushMappingMode.Absolute,
            RadiusX = 280,
            RadiusY = 280,
            Opacity = 0
        };

        private readonly SolidColorBrush line = new SolidColorBrush(Palette.Line);
        private readonly TranslateTransform rise = new TranslateTransform();
        private bool lit; // since the mouse came for the first time. A long list has no use for a light on every row

        public LightBorder()
        {
            BorderThickness = new Thickness(1);
            BorderBrush = line;
            RenderTransform = rise;
        }

        /// <summary>How far the card rises under the mouse.</summary>
        public double Lift { get; set; }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            Follow(e);
            if (!lit)
            {
                lit = true;
                InvalidateVisual();
            }
            light.Animate(Brush.OpacityProperty, 1);
            line.Animate(Palette.Accent.Alpha(0.6));
            if (Lift > 0) rise.Animate(TranslateTransform.YProperty, -Lift);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Follow(e);
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            light.Animate(Brush.OpacityProperty, 0);
            line.Animate(Palette.Line, Motion.Normal);
            rise.Animate(TranslateTransform.YProperty, 0);
        }

        protected override void OnRender(DrawingContext context)
        {
            base.OnRender(context);
            if (!lit) return;
            double radius = Math.Max(0, CornerRadius.TopLeft - 1);
            context.DrawRoundedRectangle(light, null, new Rect(1, 1, Math.Max(0, ActualWidth - 2), Math.Max(0, ActualHeight - 2)), radius, radius);
        }

        private void Follow(MouseEventArgs e)
        {
            Point point = e.GetPosition(this);
            light.Center = point;
            light.GradientOrigin = point;
        }
    }
}
