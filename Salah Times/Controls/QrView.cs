using System;
using System.Windows;
using System.Windows.Media;
using SalahTimes.Core;

namespace SalahTimes.Controls
{
    /// <summary>Shows a QR code on white, with the empty edge that a camera needs around it.</summary>
    internal sealed class QrView : FrameworkElement
    {
        private const int Edge = 4; // squares

        private readonly QrCode code;

        public QrView(string text) => code = QrCode.Make(text);

        protected override void OnRender(DrawingContext context)
        {
            // Every square gets the same number of whole pixels, or else the camera sees gray lines.
            double pixels = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice.M11 ?? 1;
            double side = Math.Max(1, Math.Floor(ActualWidth * pixels / (code.Size + 2 * Edge))) / pixels;
            double start = Math.Round((ActualWidth - side * code.Size) / 2 * pixels) / pixels;
            context.DrawRoundedRectangle(Brushes.White, null, new Rect(0, 0, ActualWidth, ActualHeight), 18, 18);

            var squares = new StreamGeometry();
            using (StreamGeometryContext drawing = squares.Open())
            {
                for (int y = 0; y < code.Size; y++)
                {
                    for (int x = 0, length; x < code.Size; x += length)
                    {
                        length = 1;
                        if (!code.IsDark(x, y)) continue;
                        while (x + length < code.Size && code.IsDark(x + length, y)) length++;
                        double left = start + x * side, top = start + y * side;
                        drawing.BeginFigure(new Point(left, top), true, true);
                        drawing.PolyLineTo(new[] { new Point(left + length * side, top), new Point(left + length * side, top + side), new Point(left, top + side) }, false, false);
                    }
                }
            }
            squares.Freeze();
            context.DrawGeometry(Brushes.Black, null, squares);
        }

        protected override Size MeasureOverride(Size available) => new Size(0, 0);
    }
}
