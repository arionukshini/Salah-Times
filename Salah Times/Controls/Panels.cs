using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SalahTimes.Controls
{
    /// <summary>Equal columns. Either a fixed number of them, or as many as fit.</summary>
    public sealed class TileGrid : Panel
    {
        public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(
            nameof(Columns), typeof(int), typeof(TileGrid), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            nameof(Gap), typeof(double), typeof(TileGrid), new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty MinTileProperty = DependencyProperty.Register(
            nameof(MinTile), typeof(double), typeof(TileGrid), new FrameworkPropertyMetadata(200.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public int Columns { get => (int)GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }
        public double Gap { get => (double)GetValue(GapProperty); set => SetValue(GapProperty, value); }
        public double MinTile { get => (double)GetValue(MinTileProperty); set => SetValue(MinTileProperty, value); }

        protected override Size MeasureOverride(Size available)
        {
            int columns = ColumnsIn(available.Width);
            double width = TileWidth(available.Width, columns);
            UIElement[] tiles = Tiles();
            foreach (UIElement tile in tiles) tile.Measure(new Size(width, double.PositiveInfinity));
            double[] heights = RowHeights(tiles, columns);
            return new Size(available.Width, heights.Sum() + Gap * Math.Max(0, heights.Length - 1));
        }

        protected override Size ArrangeOverride(Size final)
        {
            int columns = ColumnsIn(final.Width);
            double width = TileWidth(final.Width, columns);
            UIElement[] tiles = Tiles();
            double[] heights = RowHeights(tiles, columns);
            double y = 0;
            for (int i = 0; i < tiles.Length; i++)
            {
                int column = i % columns;
                tiles[i].Arrange(new Rect(column * (width + Gap), y, width, heights[i / columns]));
                if (column == columns - 1) y += heights[i / columns] + Gap;
            }
            return final;
        }

        private int ColumnsIn(double width) => Columns > 0 ? Columns : Math.Max(1, (int)((width + Gap) / (MinTile + Gap)));

        private double TileWidth(double width, int columns) => Math.Max(0, (width - Gap * (columns - 1)) / columns);

        /// <summary>Hidden children leave no hole, so a list can be filtered by hiding.</summary>
        private UIElement[] Tiles() => InternalChildren.Cast<UIElement>().Where(child => child.Visibility != Visibility.Collapsed).ToArray();

        private static double[] RowHeights(UIElement[] tiles, int columns) => tiles
            .Select((child, index) => new { child.DesiredSize.Height, Row = index / columns })
            .GroupBy(item => item.Row)
            .Select(row => row.Max(item => item.Height))
            .ToArray();
    }

    /// <summary>Shares its space between the children by their Grow value, which can be animated.</summary>
    public sealed class GrowPanel : Panel
    {
        public static readonly DependencyProperty GrowProperty = DependencyProperty.RegisterAttached(
            "Grow", typeof(double), typeof(GrowPanel), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsParentMeasure));

        public static readonly DependencyProperty VerticalProperty = DependencyProperty.Register(
            nameof(Vertical), typeof(bool), typeof(GrowPanel), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public bool Vertical { get => (bool)GetValue(VerticalProperty); set => SetValue(VerticalProperty, value); }
        public double Gap { get; set; } = 16;

        public static double GetGrow(UIElement element) => (double)element.GetValue(GrowProperty);

        public static void SetGrow(UIElement element, double value) => element.SetValue(GrowProperty, value);

        protected override Size MeasureOverride(Size available)
        {
            Share(available, (child, area) => child.Measure(area.Size));
            return new Size(0, 0);
        }

        protected override Size ArrangeOverride(Size final)
        {
            Share(final, (child, area) => child.Arrange(area));
            return final;
        }

        private void Share(Size size, Action<UIElement, Rect> place)
        {
            double full = Vertical ? size.Height : size.Width;
            double across = Vertical ? size.Width : size.Height;
            if (double.IsInfinity(full)) full = 0;
            if (double.IsInfinity(across)) across = 0;
            double room = Math.Max(0, full - Gap * (InternalChildren.Count - 1));
            double total = InternalChildren.Cast<UIElement>().Sum(GetGrow);
            double start = 0;
            foreach (UIElement child in InternalChildren)
            {
                double length = room * GetGrow(child) / total;
                place(child, Vertical ? new Rect(0, start, across, length) : new Rect(start, 0, length, across));
                start += length + Gap;
            }
        }
    }

    /// <summary>Cuts everything inside it to round corners.</summary>
    public sealed class RoundClip : Grid
    {
        public double Radius { get; set; }

        protected override void OnRenderSizeChanged(SizeChangedInfo info)
        {
            base.OnRenderSizeChanged(info);
            Clip = new RectangleGeometry(new Rect(info.NewSize), Radius, Radius);
        }
    }

    /// <summary>Opens and closes its content by sliding its height.</summary>
    public sealed class Reveal : Decorator
    {
        private static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
            "Progress", typeof(double), typeof(Reveal), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        private bool open;

        public Reveal()
        {
            ClipToBounds = true;
            Opacity = 0;
            IsEnabled = false;
        }

        public void Show(bool value, bool animate = true)
        {
            if (value == open) return;
            open = value;
            IsEnabled = value;
            int ms = animate ? Motion.Normal : 0;
            this.Animate(ProgressProperty, value ? 1 : 0, ms);
            this.Animate(OpacityProperty, value ? 1 : 0, ms);
        }

        protected override Size MeasureOverride(Size available)
        {
            Child.Measure(new Size(available.Width, double.PositiveInfinity));
            return new Size(Child.DesiredSize.Width, Child.DesiredSize.Height * (double)GetValue(ProgressProperty));
        }

        protected override Size ArrangeOverride(Size final)
        {
            Child.Arrange(new Rect(0, 0, final.Width, Child.DesiredSize.Height));
            return final;
        }
    }
}
