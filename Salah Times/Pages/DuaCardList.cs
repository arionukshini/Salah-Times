using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Threading;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>Duas as cards, in one column or two. A category shows its own, and the search what it found.</summary>
    internal sealed class DuaCardList : Grid
    {
        private const int FirstCards = 4;

        private readonly DailyDuas daily = DailyDuas.Current;
        private readonly DuaColumns list = new DuaColumns { Margin = new Thickness(20, 10, 20, 24) };
        private readonly SmoothScroll scroll;
        private int fills;

        public DuaCardList()
        {
            scroll = new SmoothScroll { Content = list };
            var edge = new Rectangle();
            edge.SetResourceReference(StyleProperty, "ListEdge");
            Children.Add(scroll);
            Children.Add(edge);
            SizeChanged += (sender, args) =>
            {
                // Two are only side by side when the lines stay long enough to read.
                list.Columns = args.NewSize.Width < 980 ? 1 : 2;
                list.MaxWidth = WidthFor(args.NewSize.Width);
            };
            Loaded += (sender, args) =>
            {
                daily.PlanChanged += ShowPlaces;
                ShowPlaces();
            };
            Unloaded += (sender, args) => daily.PlanChanged -= ShowPlaces;
        }

        public static double WidthFor(double page) => page < 980 ? Sizes.ReadingWidth : Sizes.PageWidth;

        /// <summary>The first cards are there at once, and the rest comes one by one, so it opens smoothly.</summary>
        public async void Show(IReadOnlyList<Dua> duas)
        {
            int turn = ++fills;
            list.Children.Clear();
            scroll.ScrollToTop();
            for (int i = 0; i < duas.Count; i++)
            {
                if (i >= FirstCards) await Dispatcher.Yield(DispatcherPriority.Background);
                if (turn != fills) return;
                list.Children.Add(new DuaCard(duas[i], daily));
            }
        }

        private void ShowPlaces()
        {
            if (!IsVisible) return;
            foreach (DuaCard card in list.Children.OfType<DuaCard>()) card.ShowPlace();
        }
    }
}
