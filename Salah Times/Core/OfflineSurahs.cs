using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SalahTimes.Core
{
    /// <summary>
    /// Whole surahs for reading without internet: the sound of every verse, by the reciter who is chosen, and its texts.
    /// One after another, because each of them is many small files. Belongs to the window's own thread.
    /// </summary>
    internal sealed class OfflineSurahs
    {
        private const int AtOnce = 4;

        private static readonly string Folder = Folders.File("Verses");
        private static OfflineSurahs current;

        private readonly HashSet<string> saved;
        private readonly List<KeyValuePair<Surah, VerseReciter>> line = new List<KeyValuePair<Surah, VerseReciter>>(); // the first one is on its way
        private CancellationTokenSource cancel;
        private int done;
        private bool renewed;

        private OfflineSurahs()
        {
            // The mark is only written once all of its verses are here.
            saved = new HashSet<string>(Directory.Exists(Folder)
                ? Directory.GetFiles(Folder, "*.done", SearchOption.AllDirectories).Select(path => path.Substring(Folder.Length + 1).Replace(".done", ""))
                : new string[0]);
        }

        /// <summary>One more or one less, or the next step of a download.</summary>
        public event Action Changed;

        public static OfflineSurahs Current => current ?? (current = new OfflineSurahs());

        /// <summary>The last download stopped, because there is no internet or no room on the disk.</summary>
        public bool Failed { get; private set; }

        public bool IsSaved(Surah surah) => saved.Contains(Key(surah, VerseReciter.Chosen));

        /// <summary>From 0 to 1, or null when it is not being downloaded.</summary>
        public double? Progress(Surah surah)
        {
            int place = line.FindIndex(item => item.Key == surah && item.Value == VerseReciter.Chosen);
            return place < 0 ? (double?)null : place > 0 ? 0 : (double)done / surah.Ayahs;
        }

        public void Save(Surah surah)
        {
            Failed = false;
            line.Add(new KeyValuePair<Surah, VerseReciter>(surah, VerseReciter.Chosen));
            if (line.Count == 1) Run();
            Changed?.Invoke();
        }

        public void Cancel(Surah surah)
        {
            int place = line.FindIndex(item => item.Key == surah && item.Value == VerseReciter.Chosen);
            if (place == 0) cancel.Cancel();
            else if (place > 0) line.RemoveAt(place);
            Changed?.Invoke();
        }

        public void Delete(Surah surah)
        {
            VerseReciter reciter = VerseReciter.Chosen;
            saved.Remove(Key(surah, reciter));
            Remove(MarkOf(surah, reciter));
            foreach (string path in Verses(surah).Select(verse => PathOf(verse, reciter))) Remove(path);
            Changed?.Invoke();
        }

        public void DeleteAll()
        {
            line.RemoveRange(Math.Min(1, line.Count), Math.Max(0, line.Count - 1));
            cancel?.Cancel();
            saved.Clear();
            if (Directory.Exists(Folder))
            {
                foreach (string path in Directory.GetFiles(Folder, "*", SearchOption.AllDirectories)) Remove(path);
            }
            Changed?.Invoke();
        }

        /// <summary>How many surahs are here, by all reciters together, and how much room they take.</summary>
        public static int Count(out long bytes)
        {
            bytes = 0;
            if (!Directory.Exists(Folder)) return 0;
            FileInfo[] files = new DirectoryInfo(Folder).GetFiles("*", SearchOption.AllDirectories);
            bytes = files.Sum(file => file.Length);
            return files.Count(file => file.Extension == ".done");
        }

        /// <summary>The sound of a verse from the disk, or null when it is not there. Runs in the background.</summary>
        public static byte[] Read(Verse verse, VerseReciter reciter)
        {
            try
            {
                string path = PathOf(verse, reciter);
                return File.Exists(path) ? File.ReadAllBytes(path) : null;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                return null;
            }
        }

        /// <summary>
        /// The texts may only be kept for some days. So while there is internet, the ones of the saved surahs are
        /// asked for again in good time, once each time the app runs.
        /// </summary>
        public async void Renew()
        {
            if (renewed) return;
            renewed = true;
            int[] numbers = saved.Select(key => int.Parse(Path.GetFileName(key))).Distinct().ToArray();
            foreach (int number in numbers)
            {
                if (!await Translations.Renew(Quran.Surahs[number - 1])) return;
            }
        }

        private async void Run()
        {
            while (line.Count > 0)
            {
                Surah surah = line[0].Key;
                VerseReciter reciter = line[0].Value;
                done = 0;
                using (cancel = new CancellationTokenSource())
                {
                    CancellationToken token = cancel.Token;
                    var step = new Progress<int>(count =>
                    {
                        done = Math.Max(done, count);
                        Changed?.Invoke();
                    });
                    Verse[] verses = Verses(surah);
                    bool whole = await Task.Run(() => Get(verses, reciter, step, token));
                    if (whole) await Translations.Renew(surah);
                    if (whole && !token.IsCancellationRequested && Mark(surah, reciter)) saved.Add(Key(surah, reciter));
                    else if (!token.IsCancellationRequested)
                    {
                        Failed = true;
                        line.Clear();
                    }
                }
                cancel = null;
                if (line.Count > 0) line.RemoveAt(0);
                Changed?.Invoke();
            }
        }

        /// <summary>Verses that are here already are not asked for again, so a stopped download goes on where it was.</summary>
        private static bool Get(Verse[] verses, VerseReciter reciter, IProgress<int> step, CancellationToken token)
        {
            int count = 0;
            ParallelLoopResult result = Parallel.ForEach(verses, new ParallelOptions { MaxDegreeOfParallelism = AtOnce }, (verse, loop) =>
            {
                if (token.IsCancellationRequested || !Get(verse, reciter)) loop.Stop();
                else step.Report(Interlocked.Increment(ref count));
            });
            return result.IsCompleted;
        }

        private static bool Get(Verse verse, VerseReciter reciter)
        {
            string path = PathOf(verse, reciter);
            if (File.Exists(path)) return true;
            byte[] data = Cloud.Read(reciter.Link(verse));
            if (data == null) return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string draft = Cloud.Draft(path);
                File.WriteAllBytes(draft, data);
                File.Move(draft, path);
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                return false;
            }
        }

        private static bool Mark(Surah surah, VerseReciter reciter)
        {
            try
            {
                File.WriteAllBytes(MarkOf(surah, reciter), new byte[0]);
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                return false;
            }
        }

        private static void Remove(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                // It is only a small file, and written over the next time.
            }
        }

        private static Verse[] Verses(Surah surah) => Enumerable.Range(1, surah.Ayahs).Select(ayah => QuranText.Find(surah.Number, ayah)).ToArray();

        private static string Key(Surah surah, VerseReciter reciter) => $"{reciter.Number}\\{surah.Number:000}";

        private static string MarkOf(Surah surah, VerseReciter reciter) => Path.Combine(Folder, Key(surah, reciter) + ".done");

        private static string PathOf(Verse verse, VerseReciter reciter) =>
            Path.Combine(Folder, reciter.Number.ToString(), $"{verse.Surah.Number:000}{verse.Ayah:000}.mp3");
    }
}
