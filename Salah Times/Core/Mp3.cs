using System;
using System.IO;
using System.Text;

namespace SalahTimes.Core
{
    /// <summary>What an MP3 file says about itself: its ID3 tags, its cover and how long it is.</summary>
    internal sealed class Mp3
    {
        private static readonly int[] Rates = { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 0 };
        private static readonly int[] HalfRates = { 0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160, 0 };
        private static readonly int[] Samples = { 44100, 48000, 32000, 0 };

        public string Title { get; private set; }
        public string Artist { get; private set; }
        public int Track { get; private set; }
        public byte[] Cover { get; private set; }
        public TimeSpan Length { get; private set; }

        /// <summary>The cover is most of the tag, so it is only read when asked for.</summary>
        public static Mp3 Read(string path, bool cover = false)
        {
            var file = new Mp3();
            using (FileStream stream = File.OpenRead(path))
            {
                byte[] head = Take(stream, 10);
                long end = 0;
                if (head.Length == 10 && Encoding.ASCII.GetString(head, 0, 3) == "ID3")
                {
                    end = 10 + Small(head, 6);
                    file.ReadTags(stream, end, head[3], cover);
                }
                if (!cover) file.ReadLength(stream, end);
            }
            return file;
        }

        private void ReadTags(Stream stream, long end, int version, bool cover)
        {
            while (stream.Position + 10 < end)
            {
                byte[] head = Take(stream, 10);
                if (head.Length < 10 || head[0] == 0) return;
                string id = Encoding.ASCII.GetString(head, 0, 4);
                int size = version >= 4 ? Small(head, 4) : Big(head, 4);
                long next = stream.Position + size;
                if (size <= 0 || next > end) return;
                if (cover)
                {
                    if (id == "APIC") Cover = Picture(Take(stream, size));
                }
                else if (id == "TIT2") Title = Text(Take(stream, size));
                else if (id == "TPE1") Artist = Text(Take(stream, size));
                else if (id == "TRCK") Track = int.TryParse(Text(Take(stream, size)).Split('/')[0], out int track) ? track : 0;
                stream.Position = next;
            }
        }

        private void ReadLength(Stream stream, long start)
        {
            stream.Position = start;
            byte[] data = Take(stream, 8192);
            for (int i = 0; i + 200 < data.Length; i++)
            {
                if (data[i] != 0xFF || (data[i + 1] & 0xE6) != 0xE2) continue; // the start of a layer 3 frame
                bool full = (data[i + 1] & 0x18) == 0x18; // MPEG 1, the others have half the samples
                int kbps = (full ? Rates : HalfRates)[data[i + 2] >> 4];
                int rate = Samples[data[i + 2] >> 2 & 3] / (full ? 1 : (data[i + 1] & 0x18) == 0x10 ? 2 : 4);
                if (kbps == 0 || rate == 0) continue;

                bool mono = data[i + 3] >> 6 == 3;
                int info = i + 4 + (full ? (mono ? 17 : 32) : (mono ? 9 : 17));
                string mark = Encoding.ASCII.GetString(data, info, 4);
                if ((mark == "Xing" || mark == "Info") && (data[info + 7] & 1) == 1)
                {
                    Length = TimeSpan.FromSeconds((double)Big(data, info + 8) * (full ? 1152 : 576) / rate);
                }
                else
                {
                    Length = TimeSpan.FromSeconds((stream.Length - start) / (kbps * 125.0));
                }
                return;
            }
        }

        private static string Text(byte[] data)
        {
            if (data.Length < 2) return "";
            Encoding encoding = data[0] == 0 ? Encoding.GetEncoding(28591) : data[0] == 3 ? Encoding.UTF8 : data[0] == 2 ? Encoding.BigEndianUnicode : Encoding.Unicode;
            int start = 1;
            if (data[0] == 1 && data.Length >= 3)
            {
                if (data[1] == 0xFE) encoding = Encoding.BigEndianUnicode;
                start = 3;
            }
            return encoding.GetString(data, start, data.Length - start).Split('\0')[0].Trim();
        }

        /// <summary>Encoding, type of image, kind of picture and a description come before the picture itself.</summary>
        private static byte[] Picture(byte[] data)
        {
            int at = Array.IndexOf(data, (byte)0, 1) + 2;
            bool wide = data[0] == 1 || data[0] == 2;
            while (at < data.Length && (data[at] != 0 || (wide && data[at + 1] != 0))) at += wide ? 2 : 1;
            at += wide ? 2 : 1;
            if (at >= data.Length) return null;
            var picture = new byte[data.Length - at];
            Array.Copy(data, at, picture, 0, picture.Length);
            return picture;
        }

        private static byte[] Take(Stream stream, int count)
        {
            var data = new byte[count];
            int read = 0, step;
            while (read < count && (step = stream.Read(data, read, count - read)) > 0) read += step;
            if (read < count) Array.Resize(ref data, read);
            return data;
        }

        private static int Big(byte[] data, int at) => data[at] << 24 | data[at + 1] << 16 | data[at + 2] << 8 | data[at + 3];

        private static int Small(byte[] data, int at) => data[at] << 21 | data[at + 1] << 14 | data[at + 2] << 7 | data[at + 3];
    }
}
