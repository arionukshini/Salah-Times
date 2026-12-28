using System;
using System.Collections.Concurrent;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SalahTimes.Controls;

namespace SalahTimes.Core
{
    /// <summary>The pictures of the recitations. Many share one, and each is only downloaded once.</summary>
    internal static class Covers
    {
        private const int StarSize = 240;

        private static readonly ConcurrentDictionary<string, BitmapSource> thumbs = new ConcurrentDictionary<string, BitmapSource>();
        private static BitmapSource star;
        private static BitmapSource starLight;

        /// <summary>The color of <see cref="StarLight"/> along the top.</summary>
        public static readonly Color StarTop = Color.FromRgb(0x0E, 0x44, 0x7D);

        /// <summary>The blue star pattern, for everything that has no cover.</summary>
        public static BitmapSource Star => star ?? (star = DrawStar());

        /// <summary>The light behind the player for the star pattern, which is too blue already to be made brighter like the others.</summary>
        public static BitmapSource StarLight => starLight ?? (starLight = Draw(new Border
        {
            Background = new LinearGradientBrush(new GradientStopCollection { new GradientStop(StarTop, 0), new GradientStop(Color.FromRgb(0x0A, 0x2A, 0x4E), 0.5), new GradientStop(Color.FromRgb(0x06, 0x14, 0x24), 1) }, 75)
        }));

        /// <summary>The picture as a file, or null when it is neither here nor can be downloaded. May wait for the internet.</summary>
        public static byte[] Read(string key)
        {
            string path = Path.Combine(Cloud.Folder, key.Replace('/', '\\'));
            try
            {
                if (File.Exists(path)) return File.ReadAllBytes(path);
                byte[] data = Cloud.Read(key);
                if (data == null) return null;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string draft = path + Guid.NewGuid().ToString("N");
                File.WriteAllBytes(draft, data);
                if (File.Exists(path)) File.Delete(draft);
                else File.Move(draft, path);
                return data;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                return null;
            }
        }

        /// <summary>In its own size when no width is given.</summary>
        public static BitmapSource Picture(string key, int width = 0)
        {
            byte[] data = Read(key);
            if (data == null) return null;
            try
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.DecodePixelWidth = width;
                image.StreamSource = new MemoryStream(data);
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch (Exception error) when (error is NotSupportedException || error is FileFormatException)
            {
                return null;
            }
        }

        /// <summary>The star pattern as a file, for Windows.</summary>
        public static byte[] StarFile()
        {
            var encoder = new PngBitmapEncoder { Frames = { BitmapFrame.Create(Star) } };
            using (var data = new MemoryStream())
            {
                encoder.Save(data);
                return data.ToArray();
            }
        }

        /// <summary>The small one for the lists.</summary>
        public static BitmapSource Thumb(string key)
        {
            if (thumbs.TryGetValue(key, out BitmapSource thumb)) return thumb;
            thumb = Picture(key, 120);
            if (thumb != null) thumbs[key] = thumb;
            return thumb;
        }

        private static BitmapSource DrawStar()
        {
            var art = new StarArt { Seed = 1, Opacity = 0.3, CacheMode = null };
            return Draw(new Border { Background = (Brush)Application.Current.FindResource("ArtFill"), Child = art, ClipToBounds = true });
        }

        private static BitmapSource Draw(UIElement element)
        {
            var size = new Size(StarSize / 2, StarSize / 2);
            element.Measure(size);
            element.Arrange(new Rect(size));
            var picture = new RenderTargetBitmap(StarSize, StarSize, 192, 192, PixelFormats.Pbgra32);
            picture.Render(element);
            picture.Freeze();
            return picture;
        }
    }
}
