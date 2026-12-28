using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace SalahTimes.Controls
{
    /// <summary>
    /// Columns for cards of very different heights. Each card goes where there is the most room, so a short dua
    /// next to a long one leaves no hole.
    /// </summary>
    public sealed class DuaColumns : Panel
    {
        private int columns = 1;

        public int Columns
        {
            get => columns;
            set
            {
                if (columns == value) return;
                columns = value;
                InvalidateMeasure();
            }
        }

        public double Gap { get; set; } = 14;

        protected override Size MeasureOverride(Size available)
        {
            var card = new Size(CardWidth(available.Width), double.PositiveInfinity);
            foreach (UIElement child in InternalChildren) child.Measure(card);
            return new Size(available.Width, Place(available.Width, false));
        }

        protected override Size ArrangeOverride(Size final)
        {
            Place(final.Width, true);
            return final;
        }

        private double CardWidth(double full) => Math.Max(0, (full - Gap * (Columns - 1)) / Columns);

        private double Place(double full, bool arrange)
        {
            double width = CardWidth(full);
            var bottoms = new double[Columns];
            foreach (UIElement child in InternalChildren)
            {
                int column = Array.IndexOf(bottoms, bottoms.Min());
                if (arrange) child.Arrange(new Rect(column * (width + Gap), bottoms[column], width, child.DesiredSize.Height));
                bottoms[column] += child.DesiredSize.Height + Gap;
            }
            return Math.Max(0, bottoms.Max() - Gap);
        }
    }
}
