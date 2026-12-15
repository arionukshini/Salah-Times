using System;
using System.Collections.Concurrent;
using System.IO;
using System.Windows.Media.Imaging;

namespace SalahTimes.Core
{
    /// <summary>The pictures of the recitations. Many share one, and each is only downloaded once.</summary>
    internal static class Covers
    {
        private static readonly ConcurrentDictionary<string, BitmapSource> thumbs = new ConcurrentDictionary<string, BitmapSource>();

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

        /// <summary>The small one for the lists.</summary>
        public static BitmapSource Thumb(string key)
        {
            if (thumbs.TryGetValue(key, out BitmapSource thumb)) return thumb;
            thumb = Picture(key, 120);
            if (thumb != null) thumbs[key] = thumb;
            return thumb;
        }
    }
}
