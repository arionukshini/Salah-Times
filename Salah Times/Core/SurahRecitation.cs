using System;
using System.IO;
using System.Threading.Tasks;

namespace SalahTimes.Core
{
    /// <summary>A whole surah by one of the reciters, from Quran.com. The names are always there, the rest is asked for.</summary>
    public sealed class SurahRecitation : Recitation
    {
        private readonly SurahLibrary library;
        private string audio;
        private double seconds;
        private long bytes;

        internal SurahRecitation(SurahLibrary library, Reciter by, Surah surah)
        {
            this.library = library;
            By = by;
            Surah = surah;
            Id = MakeId(by, surah);
            SavedPath = Path.Combine(SurahLibrary.Folder, by.Id, surah.Number.ToString("000") + ".mp3");
            SearchText = Quran.Plain($"Surah {surah.English} {surah.Albanian}");
            Download = File.Exists(SavedPath) ? DownloadState.Saved : DownloadState.None;
            Thumb = Covers.Star;
        }

        internal Reciter By { get; }

        public override string Id { get; }
        public override string Name => Surah.Name;
        public override string Reciter => By.Name;
        public override string Note => Surah.Note;
        public override string Mark => Surah.Number.ToString();
        public override string Credit => "Quran.com";
        public override TimeSpan Length => TimeSpan.FromSeconds(seconds);

        internal override string Audio => audio;
        internal override string SavedPath { get; }
        internal override long Bytes => bytes;

        internal static string MakeId(Reciter by, Surah surah) => $"{by.Id}/{surah.Number}";

        internal override async Task<bool> Find() => await library.Load(By) && audio != null;

        internal override void LoadThumb() { }

        /// <summary>What the list of the reciter says about it.</summary>
        internal void Take(SurahFile file)
        {
            audio = file.Audio;
            bytes = file.Bytes;
            if (seconds > 0) return; // the player knows it better
            SetLength(file.Seconds);
        }

        internal override void Learn(TimeSpan length)
        {
            if (length > TimeSpan.Zero && Math.Abs(length.TotalSeconds - seconds) > 0.5) SetLength(length.TotalSeconds);
        }

        private void SetLength(double value)
        {
            seconds = value;
            Tell(nameof(Length));
            Tell(nameof(LengthText));
        }
    }
}
