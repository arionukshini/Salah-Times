using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace SalahTimes.Controls
{
    /// <summary>Draws one of the line icons from Themes/Icons.xaml, sharp at every size.</summary>
    public sealed class Icon : FrameworkElement
    {
        public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
            nameof(Data), typeof(Geometry), typeof(Icon), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
            nameof(Size), typeof(double), typeof(Icon), new FrameworkPropertyMetadata(20.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
            typeof(Icon), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

        public Geometry Data { get => (Geometry)GetValue(DataProperty); set => SetValue(DataProperty, value); }
        public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
        public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }
        public double Thickness { get; set; } = 2;
        public bool Filled { get; set; }

        protected override Size MeasureOverride(Size available) => new Size(Size, Size);

        protected override void OnRender(DrawingContext context)
        {
            if (Data == null) return;
            var pen = new Pen(Foreground, Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
            context.PushTransform(new ScaleTransform(Size / 24, Size / 24));
            context.DrawGeometry(Filled ? Foreground : null, pen, Data);
            context.Pop();
        }
    }
}
