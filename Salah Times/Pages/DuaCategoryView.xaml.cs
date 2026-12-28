using System;
using System.Windows.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>The duas of one category, to read and to put into the daily rundown.</summary>
    public partial class DuaCategoryView : UserControl
    {
        private readonly DuaCardList list = new DuaCardList();

        public DuaCategoryView()
        {
            InitializeComponent();
            Page.Children.Add(list);
            BackButton.Click += (sender, args) => Closed?.Invoke();
            SizeChanged += (sender, args) => Head.MaxWidth = DuaCardList.WidthFor(args.NewSize.Width);
        }

        /// <summary>Back to the categories.</summary>
        public event Action Closed;

        internal void Show(DuaCategory category)
        {
            Dua[] duas = category.Duas;
            Title.Text = category.Name;
            Count.Text = duas.Length + Texts.Say(" dua", " duas");
            list.Show(duas);
        }
    }
}
