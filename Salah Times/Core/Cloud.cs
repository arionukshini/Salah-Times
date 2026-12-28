using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Threading;

namespace SalahTimes.Core
{
    /// <summary>
    /// The places on the internet where the recitations are, and the folder for the copies of the hand-picked ones.
    /// A connection can be cut at any moment, so everything here tries again and checks what it got.
    /// Nothing in it may be called from the window's own thread, because it waits.
    /// </summary>
    internal static class Cloud
    {
        private const int Tries = 5;
        private const int Patience = 15000; // ms without a single byte

        private const int Overlap = 4096; // bytes

        private static readonly Hosting Places = Json.Embedded<Hosting>("hosting.json");

        /// <summary>Our small server, which asks Quran.com for us. See server/quran.</summary>
        public static readonly string Quran = Places.Quran;

        /// <summary>The one that keeps the reading the same on all devices. See server/sync.</summary>
        public static readonly string Sync = Places.Sync;

        public static readonly string Folder = Folders.File("Recitations");

        static Cloud() => ServicePointManager.DefaultConnectionLimit = 8;

        /// <summary>The address of one of our own files. A whole address stays as it is.</summary>
        public static Uri Link(string key) => new Uri(new Uri(Places.Address), key);

        /// <summary>A small file, or null when there is no internet.</summary>
        public static byte[] Read(string key)
        {
            for (int i = 1; ; i++)
            {
                try
                {
                    HttpWebRequest request = Ask(key, 0);
                    request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                    using (WebResponse response = request.GetResponse())
                    using (Stream input = response.GetResponseStream())
                    using (var data = new MemoryStream())
                    {
                        input.CopyTo(data);
                        // Not every server says how long its answer is.
                        if (response.ContentLength < 0 || data.Length == response.ContentLength) return data.ToArray();
                    }
                }
                catch (Exception error) when (error is WebException || error is IOException)
                {
                    if (IsGone(error)) return null;
                }
                if (i == 3) return null;
                Thread.Sleep(300 * i);
            }
        }

        /// <summary>What a service answers, or null when there is no internet or it says something else than expected.</summary>
        public static T Read<T>(string address) where T : class
        {
            byte[] data = Read(address);
            if (data == null) return null;
            try
            {
                using (var stream = new MemoryStream(data)) return Json.Read<T>(stream);
            }
            catch (SerializationException)
            {
                return null;
            }
        }

        /// <summary>How big a file is, or 0 when nobody says it.</summary>
        public static long Size(string key)
        {
            HttpWebRequest request = Ask(key, 0);
            request.Method = "HEAD";
            try
            {
                using (WebResponse response = request.GetResponse()) return Math.Max(0, response.ContentLength);
            }
            catch (WebException)
            {
                return 0;
            }
        }

        /// <summary>
        /// A big file. It goes on from where it was cut, also the one from another day, and only gets its name once
        /// it is whole. Without a hash its size is not known before the server says it. The progress is told from 0 to 1.
        /// Throws a WebException without internet, an InvalidDataException when the file online is another one by now,
        /// and an IOException when it cannot be saved.
        /// </summary>
        public static void Download(string key, string path, long bytes, string hash, CancellationToken cancel, Action<double> progress)
        {
            long whole = hash == null ? long.MaxValue : bytes;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string draft = Draft(path);
            using (var output = new FileStream(draft, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read))
            {
                int failures = 0;
                for (bool again = false; ; )
                {
                    if (output.Length == whole)
                    {
                        if (hash == null || IsWhole(output, hash)) break;
                        if (again) throw new InvalidDataException();
                        again = true;
                    }
                    if (output.Length >= whole) output.SetLength(0);

                    long before = output.Length;
                    Receive(key, output, hash == null, ref whole, cancel, progress);
                    cancel.ThrowIfCancellationRequested();
                    if (output.Length >= whole) continue;
                    failures = output.Length > before ? 0 : failures + 1;
                    if (failures == Tries) throw new WebException();
                    cancel.WaitHandle.WaitOne(300 + 1000 * failures);
                    cancel.ThrowIfCancellationRequested();
                }
            }
            File.Delete(path);
            File.Move(draft, path);
        }

        public static string Draft(string path) => path + ".part";

        /// <summary>
        /// Adds what comes until the end or until the connection is cut. A file without a hash is asked for from a
        /// little before the end of what is here: when that part is not the same, it is another file and starts over.
        /// </summary>
        private static void Receive(string key, FileStream output, bool compare, ref long whole, CancellationToken cancel, Action<double> progress)
        {
            var last = new byte[compare ? Math.Min(Overlap, output.Length) : 0];
            output.Position = output.Length - last.Length;
            for (int count = 0; count < last.Length;) count += output.Read(last, count, last.Length - count);
            HttpWebRequest request = Ask(key, output.Length - last.Length);
            try
            {
                using (cancel.Register(request.Abort))
                using (var response = (HttpWebResponse)request.GetResponse())
                using (Stream input = response.GetResponseStream())
                {
                    bool goesOn = response.StatusCode == HttpStatusCode.PartialContent;
                    if (compare && response.ContentLength >= 0) whole = (goesOn ? output.Length - last.Length : 0) + response.ContentLength;
                    try
                    {
                        if (goesOn && !IsSame(input, last))
                        {
                            output.SetLength(0);
                            return;
                        }
                    }
                    catch (IOException)
                    {
                        return;
                    }
                    if (!goesOn) output.SetLength(0);
                    output.Position = output.Length;
                    var buffer = new byte[65536];
                    while (true)
                    {
                        int count;
                        try
                        {
                            count = input.Read(buffer, 0, buffer.Length);
                        }
                        catch (IOException)
                        {
                            return;
                        }
                        if (count == 0) return;
                        output.Write(buffer, 0, count);
                        progress((double)output.Length / whole);
                    }
                }
            }
            catch (WebException error)
            {
                if (IsGone(error)) throw new InvalidDataException();
            }
            catch (ObjectDisposedException)
            {
                // It was cancelled in the middle.
            }
        }

        private static HttpWebRequest Ask(string key, long from)
        {
            var request = (HttpWebRequest)WebRequest.Create(Link(key));
            request.UserAgent = "SalahTimes/" + App.VersionText;
            request.Timeout = request.ReadWriteTimeout = Patience;
            if (from > 0) request.AddRange(from);
            return request;
        }

        /// <summary>The server answers, and says that there is no such file.</summary>
        private static bool IsGone(Exception error) =>
            (error as WebException)?.Response is HttpWebResponse response
            && (response.StatusCode == HttpStatusCode.NotFound || response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable);

        private static bool IsSame(Stream input, byte[] expected)
        {
            for (int i = 0; i < expected.Length; i++)
            {
                if (input.ReadByte() != expected[i]) return false;
            }
            return true;
        }

        private static bool IsWhole(Stream file, string hash)
        {
            file.Position = 0;
            using (SHA256 sha = SHA256.Create())
            {
                return string.Concat(sha.ComputeHash(file).Select(part => part.ToString("x2"))).StartsWith(hash);
            }
        }

        [DataContract]
        private sealed class Hosting
        {
            [DataMember(Name = "address")] public string Address { get; private set; }
            [DataMember(Name = "quran")] public string Quran { get; private set; }
            [DataMember(Name = "sync")] public string Sync { get; private set; }
        }
    }
}
