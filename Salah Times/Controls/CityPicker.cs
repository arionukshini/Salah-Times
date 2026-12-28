using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace SalahTimes.Controls
{
    /// <summary>The city menu in the top bar. Opens under the button, lined up with its right side.</summary>
    public sealed class CityPicker : ComboBox
    {
        // Room around the menu for its shadow, see PART_Menu in Theme.xaml.
        private const double ShadowRoom = 24;

        public static readonly DependencyProperty CompactProperty = DependencyProperty.Register(
            nameof(Compact), typeof(bool), typeof(CityPicker), new PropertyMetadata(false));

        private FrameworkElement menu;

        public bool Compact { get => (bool)GetValue(CompactProperty); set => SetValue(CompactProperty, value); }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            menu = (FrameworkElement)GetTemplateChild("PART_Menu");
            ((Popup)GetTemplateChild("PART_Popup")).CustomPopupPlacementCallback = (popup, target, offset) =>
            {
                double zoom = PointToScreen(new Point(ActualWidth, 0)).X - PointToScreen(new Point()).X;
                double scale = zoom / ActualWidth; // the screen and the zoom of a big window
                var point = new Point(target.Width - popup.Width + ShadowRoom * scale, target.Height + (8 - ShadowRoom) * scale);
                return new[] { new CustomPopupPlacement(point, PopupPrimaryAxis.None) };
            };
        }

        protected override void OnDropDownOpened(EventArgs e)
        {
            base.OnDropDownOpened(e);
            var scale = new ScaleTransform(0.95, 0.95);
            var move = new TranslateTransform(0, -8);
            menu.RenderTransform = new TransformGroup { Children = { scale, move } };
            menu.Animate(OpacityProperty, 1, Motion.Quick, 0);
            scale.Animate(ScaleTransform.ScaleXProperty, 1);
            scale.Animate(ScaleTransform.ScaleYProperty, 1);
            move.Animate(TranslateTransform.YProperty, 0);
        }
    }
}
