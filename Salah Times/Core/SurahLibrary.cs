using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Threading.Tasks;

namespace SalahTimes.Core
{
    /// <summary>
    /// All 114 surahs by each reciter, from Quran.com. The addresses and lengths of a reciter are asked for when
    /// he is opened. They are kept on this computer for a week, which is as long as Quran.com allows.
    /// Belongs to the window's own thread.
    /// </summary>
    internal sealed class SurahLibrary
    {
        // Some reciters are only on the sound server of Quran.com, which has its own lists.
        private const string AudioLists = "https://quranicaudio.com/api/qaris/";
        private const string AudioFiles = "https://download.quranicaudio.com/quran/";

        private const int Sample = 36; // a surah of a usual length

        private static readonly TimeSpan Week = TimeSpan.FromDays(7);

        /// <summary>The lists, and a folder for each reciter with what was downloaded.</summary>
        public static readonly string Folder = Folders.File("Surahs");

        private readonly RecitationSettings settings;
        private readonly Dictionary<Reciter, SurahRecitation[]> known = new Dictionary<Reciter, SurahRecitation[]>();
        private readonly Dictionary<Reciter, Task<bool>> asking = new Dictionary<Reciter, Task<bool>>();
        private readonly Dictionary<Reciter, DateTime> loaded = new Dictionary<Reciter, DateTime>();

        public SurahLibrary(RecitationSettings settings)
        {
            this.settings = settings;
            Task.Run(new Action(DeleteOld));
        }

        /// <summary>The ones that were shown or played already.</summary>
        public IEnumerable<SurahRecitation> Known => known.Values.SelectMany(items => items);

        /// <summary>The surahs of one reciter in their order. Always the same objects, because one may be playing.</summary>
        public SurahRecitation[] By(Reciter reciter)
        {
            if (known.TryGetValue(reciter, out SurahRecitation[] items)) return items;
            items = Quran.Surahs.Select(surah => new SurahRecitation(this, reciter, surah)).ToArray();
            foreach (SurahRecitation item in items) item.Favorite = settings.Favorites.Contains(item.Id);
            known.Add(reciter, items);
            return items;
        }

        /// <summary>The one with this id, or null when it is not one of these.</summary>
        public SurahRecitation Find(string id)
        {
            string[] parts = (id ?? "").Split('/');
            Reciter reciter = Quran.Reciters.FirstOrDefault(item => item.Id == parts[0]);
            return reciter == null || parts.Length != 2 ? null : By(reciter).FirstOrDefault(item => item.Id == id);
        }

        /// <summary>Asks for the addresses and lengths, unless they are here already. False without internet.</summary>
        public Task<bool> Load(Reciter reciter)
        {
            if (asking.TryGetValue(reciter, out Task<bool> running)) return running;
            if (loaded.TryGetValue(reciter, out DateTime date) && DateTime.UtcNow - date < Week) return Task.FromResult(true);
            Task<bool> answer = Ask(reciter);
            if (!answer.IsCompleted) asking[reciter] = answer;
            return answer;
        }

        /// <summary>A file is not where the list says, so the list is asked for again the next time.</summary>
        public void Forget(Reciter reciter)
        {
            loaded.Remove(reciter);
            Delete(ListPath(reciter));
        }

        private static string ListPath(Reciter reciter) => Path.Combine(Folder, reciter.Id + ".json");

        private async Task<bool> Ask(Reciter reciter)
        {
            DateTime date = DateTime.UtcNow;
            SurahFile[] files = await Task.Run(() =>
            {
                string path = ListPath(reciter);
                SurahFile[] saved = IsOld(path) ? null : Json.Load<SurahFile[]>(path);
                if (saved != null)
                {
                    date = File.GetLastWriteTimeUtc(path);
                    return saved;
                }
                SurahFile[] list = Request(reciter);
                if (list != null) Json.Save(path, list);
                return list;
            });
            asking.Remove(reciter);
            if (files == null) return false;
            SurahRecitation[] items = By(reciter);
            foreach (SurahFile file in files) items[file.Surah - 1].Take(file);
            loaded[reciter] = date;
            return true;
        }

        /// <summary>Null without internet, or when the answer is not one that is understood.</summary>
        private static SurahFile[] Request(Reciter reciter)
        {
            SurahFile[] files = reciter.Recitation > 0
                ? Cloud.Read<Answer>($"{Cloud.Quran}qdc/audio/reciters/{reciter.Recitation}/audio_files")?.Files?
                    .Select(file => new SurahFile { Surah = file.Surah ?? 0, Audio = file.Audio, Seconds = (file.Milliseconds ?? 0) / 1000 }).ToArray()
                : Cloud.Read<AudioFile[]>($"{AudioLists}{reciter.Qari}/audio_files/mp3")?
                    .Select(file => new SurahFile { Surah = file.Surah ?? 0, Audio = AudioFiles + reciter.Folder + file.Name, Seconds = Number(file.Format?.Seconds) }).ToArray();

            // Some lists have a file more, which belongs to no surah.
            files = files?.Where(file => file.Surah >= 1 && file.Surah <= Quran.Surahs.Length && file.Audio != null)
                .GroupBy(file => file.Surah).Select(same => same.First()).ToArray();
            if (files == null || files.Length == 0) return null;

            // The sizes in the lists are wrong, but the files of one reciter all have about the same quality.
            // So one of them tells how big the others are.
            SurahFile sample = files.FirstOrDefault(file => file.Surah == Sample && file.Seconds > 0);
            double rate = sample == null ? 0 : Cloud.Size(sample.Audio) / sample.Seconds;
            foreach (SurahFile file in files) file.Bytes = (long)(file.Seconds * rate);
            return files;
        }

        private static double Number(string text) =>
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? number : 0;

        private static bool IsOld(string path) => DateTime.UtcNow - File.GetLastWriteTimeUtc(path) >= Week;

        /// <summary>Also the lists of reciters that nobody opens any more may not stay longer.</summary>
        private static void DeleteOld()
        {
            if (!Directory.Exists(Folder)) return;
            foreach (string path in Directory.GetFiles(Folder, "*.json").Where(IsOld)) Delete(path);
        }

        private static void Delete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                // It is tried again the next time.
            }
        }

        [DataContract]
        private sealed class Answer
        {
            [DataMember(Name = "audio_files")] public AnswerFile[] Files { get; private set; }
        }

        [DataContract]
        private sealed class AnswerFile
        {
            [DataMember(Name = "chapter_id")] public int? Surah { get; private set; }
            [DataMember(Name = "audio_url")] public string Audio { get; private set; }
            [DataMember(Name = "duration")] public double? Milliseconds { get; private set; }
        }

        [DataContract]
        private sealed class AudioFile
        {
            [DataMember(Name = "surah_id")] public int? Surah { get; private set; }
            [DataMember(Name = "file_name")] public string Name { get; private set; }
            [DataMember(Name = "format")] public AudioFormat Format { get; private set; }
        }

        [DataContract]
        private sealed class AudioFormat
        {
            [DataMember(Name = "duration")] public string Seconds { get; private set; }
        }
    }

    /// <summary>One line in the list of a reciter, as it is kept on this computer.</summary>
    [DataContract]
    internal sealed class SurahFile
    {
        [DataMember(Name = "surah")] public int Surah;
        [DataMember(Name = "audio")] public string Audio;
        [DataMember(Name = "seconds")] public double Seconds;
        [DataMember(Name = "bytes")] public long Bytes; // about
    }
}
