using System;
using System.Windows;
using System.Windows.Media;

namespace SalahTimes.Controls
{
    /// <summary>A handful of colored paper that flies up once and falls down.</summary>
    public sealed class Confetti : FrameworkElement
    {
        private const int Pieces = 70;

        private static readonly DependencyProperty TimeProperty = DependencyProperty.Register(
            "Time", typeof(double), typeof(Confetti), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        private static readonly Brush[] Colors =
        {
            Palette.Sky.Brush(), Palette.Accent.Brush(), Color.FromRgb(0xFF, 0xC8, 0x57).Brush(), Color.FromRgb(0xFF, 0x6B, 0x9D).Brush(), Color.FromRgb(0x3D, 0xDC, 0x97).Brush()
        };

        private readonly Piece[] pieces = new Piece[Pieces];

        public Confetti()
        {
            IsHitTestVisible = false;
            var random = new Random();
            for (int i = 0; i < Pieces; i++)
            {
                double angle = (random.NextDouble() * 1.3 - 0.65) - Math.PI / 2; // upwards, more or less
                double speed = 260 + random.NextDouble() * 420;
                pieces[i] = new Piece
                {
                    X = Math.Cos(angle) * speed,
                    Y = Math.Sin(angle) * speed,
                    Turn = random.NextDouble() * 900 - 450,
                    Size = 5 + random.NextDouble() * 5,
                    Brush = Colors[i % Colors.Length]
                };
            }
        }

        public void Throw()
        {
            if (!Motion.Enabled) return;
            BeginAnimation(TimeProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 2.2, TimeSpan.FromSeconds(2.2)));
        }

        protected override void OnRender(DrawingContext context)
        {
            double time = (double)GetValue(TimeProperty);
            if (time <= 0 || time >= 2.2) return;
            context.PushOpacity(Math.Min(1, (2.2 - time) * 1.6));
            foreach (Piece piece in pieces)
            {
                double slowed = (1 - Math.Exp(-1.6 * time)) / 1.6; // the air holds it back
                double x = ActualWidth / 2 + piece.X * slowed, y = ActualHeight * 0.55 + piece.Y * slowed + 210 * time * time;
                context.PushTransform(new RotateTransform(piece.Turn * time, x, y));
                context.DrawRectangle(piece.Brush, null, new Rect(x - piece.Size / 2, y - piece.Size / 3, piece.Size, piece.Size * 0.66));
                context.Pop();
            }
            context.Pop();
        }

        private sealed class Piece
        {
            public double X, Y, Turn, Size;
            public Brush Brush;
        }
    }
}
