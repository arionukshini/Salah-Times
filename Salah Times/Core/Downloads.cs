using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace SalahTimes.Core
{
    /// <summary>
    /// Saves recitations on this computer, to hear them without internet. They wait in a line, which is
    /// remembered: without a connection it stops, and it goes on by itself.
    /// </summary>
    internal sealed class Downloads
    {
        private const int AtOnce = 2;

        private readonly Recitations recitations;
        private readonly Action<Recitation> letGo;
        private readonly List<Recitation> waiting = new List<Recitation>();
        private readonly Dictionary<Recitation, CancellationTokenSource> running = new Dictionary<Recitation, CancellationTokenSource>();
        private readonly DispatcherTimer retry = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
        private bool resumed; // what was left of the hand-picked ones the last time is in the line again

        /// <param name="letGo">Called before a file is deleted, because it may be playing.</param>
        public Downloads(Recitations recitations, Action<Recitation> letGo)
        {
            this.recitations = recitations;
            this.letGo = letGo;
            recitations.Changed += ResumePicked;
            retry.Tick += (sender, args) => TryAgain();
            NetworkChange.NetworkAddressChanged += (sender, args) => dispatcher.BeginInvoke(new Action(TryAgain));
        }

        /// <summary>One more or one less, in the line or on the disk.</summary>
        public event Action Changed;

        public int Left => waiting.Count + running.Count;

        /// <summary>The connection is gone. Stays true until something comes again.</summary>
        public bool Offline { get; private set; }

        public bool DiskFull { get; private set; }

        public static string Size(long bytes) => bytes >= 1e9
            ? (bytes / 1e9).ToString("0.0", CultureInfo.InvariantCulture) + " GB"
            : Math.Max(1, Math.Round(bytes / 1e6)) + " MB";

        public void Add(IEnumerable<Recitation> items)
        {
            DiskFull = false;
            foreach (Recitation item in items.Where(item => item.Download == DownloadState.None).ToArray())
            {
                item.Progress = 0;
                item.Download = DownloadState.Waiting;
                waiting.Add(item);
            }
            Next();
        }

        /// <summary>What the button does: downloads it, stops that, or deletes it.</summary>
        public void Switch(Recitation item)
        {
            if (item.Download == DownloadState.None) Add(new[] { item });
            else if (item.Download == DownloadState.Saved) Remove(new[] { item });
            else Cancel(new[] { item });
        }

        public void Cancel(IEnumerable<Recitation> items)
        {
            foreach (Recitation item in items.ToArray())
            {
                if (running.TryGetValue(item, out CancellationTokenSource cancel)) cancel.Cancel();
                else if (waiting.Remove(item)) Drop(item);
            }
            Next();
        }

        public void CancelAll() => Cancel(waiting.Concat(running.Keys));

        public void Remove(IEnumerable<Recitation> items)
        {
            foreach (Recitation item in items.Where(item => item.Download == DownloadState.Saved).ToArray())
            {
                item.Download = DownloadState.None;
                letGo(item);
                Delete(item.SavedPath);
            }
            Changed?.Invoke();
        }

        /// <summary>Empties the folders, also when the list was not loaded yet.</summary>
        public void RemoveAll()
        {
            CancelAll();
            Remove(recitations.Items.Concat(recitations.Surahs.Known));
            foreach (FileInfo file in Saved()) Delete(file.FullName);
            Changed?.Invoke();
        }

        /// <summary>The files on the disk, which are there before the list is.</summary>
        public static FileInfo[] Saved()
        {
            return new[] { Path.Combine(Cloud.Folder, "audio"), SurahLibrary.Folder }.Select(path => new DirectoryInfo(path))
                .Where(folder => folder.Exists).SelectMany(folder => folder.GetFiles("*.mp3", SearchOption.AllDirectories)).ToArray();
        }

        /// <summary>
        /// Goes on with what was not finished when the app was closed. The hand-picked ones have to wait
        /// until their list is here.
        /// </summary>
        public void Resume()
        {
            if (resumed || recitations.Settings.Downloads.Count == 0) return;
            Add(recitations.Settings.Downloads.Select(recitations.Surahs.Find).Where(item => item != null).ToArray());
            recitations.Open();
        }

        private void ResumePicked()
        {
            if (recitations.Items.Length == 0) return;
            recitations.Changed -= ResumePicked;
            resumed = true;
            Add(recitations.Items.Where(item => recitations.Settings.Downloads.Contains(item.Id)));
        }

        private void TryAgain()
        {
            if (!retry.IsEnabled) return;
            retry.Stop();
            Next();
        }

        private void Next()
        {
            while (!retry.IsEnabled && waiting.Count > 0 && running.Count < AtOnce)
            {
                Recitation item = waiting[0];
                waiting.RemoveAt(0);
                Run(item);
            }
            Remember();
            Changed?.Invoke();
        }

        private void Online()
        {
            Offline = false;
            Changed?.Invoke();
        }

        private async void Run(Recitation item)
        {
            var cancel = new CancellationTokenSource();
            running.Add(item, cancel);
            item.Download = DownloadState.Loading;
            var shown = Stopwatch.StartNew();
            try
            {
                if (!await item.Find()) throw new WebException();
                await Task.Run(() => Cloud.Download(item.Audio, item.SavedPath, item.Bytes, item.Hash, cancel.Token, done =>
                {
                    if (shown.ElapsedMilliseconds < 100) return;
                    shown.Restart();
                    item.Progress = done;
                    if (Offline) dispatcher.BeginInvoke(new Action(Online));
                }));
                item.Progress = 1;
                item.Download = DownloadState.Saved;
            }
            catch (OperationCanceledException)
            {
                Drop(item);
            }
            catch (WebException)
            {
                item.Download = DownloadState.Waiting;
                waiting.Insert(0, item);
                Offline = true;
                retry.Start();
            }
            catch (InvalidDataException)
            {
                // Online there is another file than the one in this list, so the list is old.
                Drop(item);
                if (item is SurahRecitation surah) recitations.Surahs.Forget(surah.By);
                else recitations.Open(now: true);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Drop(item);
                DiskFull = true;
                foreach (Recitation other in waiting) Drop(other);
                waiting.Clear();
            }
            running.Remove(item);
            cancel.Dispose();
            Next();
        }

        private static void Drop(Recitation item)
        {
            item.Download = DownloadState.None;
            item.Progress = 0;
            Delete(Cloud.Draft(item.SavedPath));
        }

        private void Remember()
        {
            IEnumerable<string> ids = running.Keys.Concat(waiting).Select(item => item.Id);
            // The hand-picked ones from the last time may still wait for their list, and must not be forgotten.
            if (!resumed) ids = ids.Concat(recitations.Settings.Downloads.Where(id => recitations.Surahs.Find(id) == null)).Distinct();
            ids = ids.ToArray();
            if (ids.SequenceEqual(recitations.Settings.Downloads)) return;
            recitations.Settings.Downloads.Clear();
            recitations.Settings.Downloads.AddRange(ids);
            recitations.Settings.Save();
        }

        /// <summary>The player needs a moment to let go of a file.</summary>
        private static async void Delete(string path)
        {
            for (int i = 0; i < 20; i++)
            {
                try
                {
                    File.Delete(path);
                    return;
                }
                catch (DirectoryNotFoundException)
                {
                    return;
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
                {
                    await Task.Delay(250);
                }
            }
        }
    }
}
