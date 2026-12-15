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
    /// The place on the internet where the recitations are, and the folder for their copies on this computer.
    /// A connection can be cut at any moment, so everything here tries again and checks what it got.
    /// Nothing in it may be called from the window's own thread, because it waits.
    /// </summary>
    internal static class Cloud
    {
        private const int Tries = 5;
        private const int Patience = 15000; // ms without a single byte

        private static readonly string Address = Json.Embedded<Hosting>("hosting.json").Address;

        public static readonly string Folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Salah Times", "Recitations");

        static Cloud() => ServicePointManager.DefaultConnectionLimit = 8;

        public static Uri Link(string key) => new Uri(Address + key);

        /// <summary>A small file, or null when there is no internet.</summary>
        public static byte[] Read(string key)
        {
            for (int i = 1; ; i++)
            {
                try
                {
                    using (WebResponse response = Ask(key, 0).GetResponse())
                    using (Stream input = response.GetResponseStream())
                    using (var data = new MemoryStream())
                    {
                        input.CopyTo(data);
                        if (data.Length == response.ContentLength) return data.ToArray();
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

        /// <summary>
        /// A big file. It goes on from where it was cut, also the one from another day, and only gets its name once
        /// it is whole. Throws a WebException without internet, an InvalidDataException when the file online is
        /// another one by now, and an IOException when it cannot be saved.
        /// </summary>
        public static void Download(string key, string path, long bytes, string hash, CancellationToken cancel, Action<long> progress)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string draft = Draft(path);
            using (var output = new FileStream(draft, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read))
            {
                int failures = 0;
                for (bool again = false; ; )
                {
                    if (output.Length == bytes)
                    {
                        if (IsWhole(output, hash)) break;
                        if (again) throw new InvalidDataException();
                        again = true;
                    }
                    if (output.Length >= bytes) output.SetLength(0);

                    long before = output.Position = output.Length;
                    Receive(key, output, cancel, progress);
                    cancel.ThrowIfCancellationRequested();
                    if (output.Length >= bytes) continue;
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

        /// <summary>Adds what comes until the end or until the connection is cut.</summary>
        private static void Receive(string key, FileStream output, CancellationToken cancel, Action<long> progress)
        {
            HttpWebRequest request = Ask(key, output.Position);
            try
            {
                using (cancel.Register(request.Abort))
                using (var response = (HttpWebResponse)request.GetResponse())
                using (Stream input = response.GetResponseStream())
                {
                    if (response.StatusCode != HttpStatusCode.PartialContent) output.SetLength(0);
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
                        progress(output.Length);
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
        }
    }
}
