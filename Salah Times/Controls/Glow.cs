using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SalahTimes.Controls
{
    /// <summary>Turns a cover into the soft light behind the player.</summary>
    internal static class Glow
    {
        private const int Size = 48;
        private const int Radius = 4;
        private const double Light = 0.27; // how bright it is on average, so white text always stands out
        private const double Saturation = 2;
        private static readonly double[] Tint = { 1.5, 1.04, 0.72 }; // blue, green, red: what black and white covers get

        /// <summary>
        /// Works on a tiny copy. Stretched over the window it is already smooth, without a live blur.
        /// The second color is the one along the top edge.
        /// </summary>
        public static BitmapSource From(BitmapSource cover, out Color top)
        {
            var small = new FormatConvertedBitmap(
                new TransformedBitmap(cover, new ScaleTransform((double)Size / cover.PixelWidth, (double)Size / cover.PixelHeight)), PixelFormats.Bgr32, null, 0);
            int width = small.PixelWidth, height = small.PixelHeight;
            var bytes = new byte[width * height * 4];
            small.CopyPixels(bytes, width * 4, 0);

            var colors = new double[3][];
            for (int channel = 0; channel < 3; channel++)
            {
                var values = new double[width * height];
                for (int i = 0; i < values.Length; i++) values[i] = bytes[i * 4 + channel] / 255.0;
                for (int pass = 0; pass < 3; pass++)
                {
                    values = Blur(values, width, 1, height, width);
                    values = Blur(values, height, width, width, 1);
                }
                colors[channel] = values;
            }

            double Brightness(int i) => colors[2][i] * 0.299 + colors[1][i] * 0.587 + colors[0][i] * 0.114;

            double total = 0, color = 0;
            for (int i = 0; i < width * height; i++)
            {
                total += Brightness(i);
                color += Math.Max(colors[0][i], Math.Max(colors[1][i], colors[2][i])) - Math.Min(colors[0][i], Math.Min(colors[1][i], colors[2][i]));
            }
            double tint = Math.Max(0, 1 - color / Math.Max(0.01, total) / 0.18);
            double strength = Math.Min(2.2, Light / Math.Max(0.01, total / (width * height)));
            for (int i = 0; i < width * height; i++)
            {
                double gray = Brightness(i);
                for (int channel = 0; channel < 3; channel++)
                {
                    double value = (gray + (colors[channel][i] - gray) * Saturation) * strength * (1 + (Tint[channel] - 1) * tint);
                    bytes[i * 4 + channel] = (byte)(255 * Math.Max(0, Math.Min(0.6, value)));
                }
            }
            BitmapSource glow = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr32, null, bytes, width * 4);
            glow.Freeze();

            int[] sum = new int[3];
            for (int i = 0; i < width * 4; i += 4)
            {
                for (int channel = 0; channel < 3; channel++) sum[channel] += bytes[i + channel];
            }
            top = Color.FromRgb((byte)(sum[2] / width), (byte)(sum[1] / width), (byte)(sum[0] / width));
            return glow;
        }

        /// <summary>Averages every value with its neighbors, along each line.</summary>
        private static double[] Blur(double[] values, int length, int next, int lines, int nextLine)
        {
            var result = new double[values.Length];
            for (int line = 0; line < lines; line++)
            {
                for (int i = 0; i < length; i++)
                {
                    double sum = 0;
                    for (int k = i - Radius; k <= i + Radius; k++) sum += values[line * nextLine + Math.Max(0, Math.Min(length - 1, k)) * next];
                    result[line * nextLine + i * next] = sum / (Radius * 2 + 1);
                }
            }
            return result;
        }
    }
}
