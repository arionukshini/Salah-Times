using System;
using System.Windows;
using System.Windows.Media;

namespace SalahTimes.Controls
{
    /// <summary>Eight-point star tiling, drawn in code. Stands in for pictures until there are real ones.</summary>
    public sealed class StarArt : FrameworkElement
    {
        public static readonly DependencyProperty SeedProperty = DependencyProperty.Register(
            nameof(Seed), typeof(int), typeof(StarArt), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        private const double Step = 256;

        private static readonly Geometry Tile = MakeTile();

        public StarArt()
        {
            IsHitTestVisible = false;
            // Drawn once and kept as a picture, so turning and growing it costs nothing.
            CacheMode = new BitmapCache(1.2);
        }

        /// <summary>Each number gives the pattern another size and angle.</summary>
        public int Seed { get => (int)GetValue(SeedProperty); set => SetValue(SeedProperty, value); }

        /// <summary>Grows in big steps, so a card that slowly gets wider does not draw it anew in every frame.</summary>
        protected override Size ArrangeOverride(Size final) => new Size(Math.Ceiling(final.Width / Step) * Step, Math.Ceiling(final.Height / Step) * Step);

        protected override void OnRender(DrawingContext context)
        {
            double size = 44 + Seed % 3 * 10;
            var pattern = new DrawingBrush(new GeometryDrawing(null, new Pen(Brushes.White, 1.4), Tile))
            {
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, size, size),
                ViewportUnits = BrushMappingMode.Absolute,
                Viewbox = new Rect(0, 0, 60, 60),
                ViewboxUnits = BrushMappingMode.Absolute,
                Transform = new RotateTransform(Seed * 37 % 90)
            };
            context.DrawRectangle(pattern, null, new Rect(RenderSize));
        }

        private static Geometry MakeTile()
        {
            var square = new Rect(15, 15, 30, 30);
            var group = new GeometryGroup();
            group.Children.Add(new RectangleGeometry(square));
            group.Children.Add(new RectangleGeometry(square) { Transform = new RotateTransform(45, 30, 30) });
            group.Children.Add(Geometry.Parse("M30 8.8V0 M30 51.2V60 M8.8 30H0 M51.2 30H60 M15 15 0 0 M45 15 60 0 M15 45 0 60 M45 45 60 60"));
            group.Freeze();
            return group;
        }
    }
}
