using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage.Streams;

namespace SalahTimes.Core
{
    /// <summary>One who recites verse by verse on Quran.com.</summary>
    internal sealed class VerseReciter
    {
        private const string Server = "https://verses.quran.com/";
        private const string Mirror = "https://mirrors.quranicaudio.com/everyayah/";

        private readonly string id; // in reciters.json
        private readonly string folder;
        private readonly string style;

        private VerseReciter(int number, string id, string folder, string style = null)
        {
            Number = number;
            this.id = id;
            this.folder = folder;
            this.style = style;
        }

        public static readonly VerseReciter[] All = new[]
        {
            new VerseReciter(7, "alafasy", Server + "Alafasy/mp3/"),
            new VerseReciter(174, "dosari", Mirror + "Yasser_Ad-Dussary_128kbps/"),
            new VerseReciter(3, "sudais", Server + "Sudais/mp3/"),
            new VerseReciter(2, "abdulbasit", Server + "AbdulBaset/Murattal/mp3/", "Murattal"),
            new VerseReciter(1, "abdulbasit", Server + "AbdulBaset/Mujawwad/mp3/", "Mujawwad"),
            new VerseReciter(6, "husary", Mirror + "Husary_64kbps/"),
            new VerseReciter(9, "minshawi", Server + "Minshawi/Murattal/mp3/"),
            new VerseReciter(10, "shuraim", Server + "Shuraym/mp3/"),
            new VerseReciter(4, "shatri", Server + "Shatri/mp3/"),
            new VerseReciter(5, "rifai", Server + "Rifai/mp3/"),
            new VerseReciter(159, "muaiqly", Mirror + "Maher_AlMuaiqly_64kbps/"),
            new VerseReciter(13, "ghamdi", Mirror + "Ghamadi_40kbps/")
        }.Where(item => item.Reciter != null).ToArray();

        /// <summary>The choice and the downloads are remembered by it. Quran.com has the same numbers.</summary>
        public int Number { get; }

        public string Name => style == null ? Reciter.Name : $"{Reciter.Name} ({style})";

        private Reciter Reciter => Quran.Reciters.FirstOrDefault(item => item.Id == id);

        public static VerseReciter Chosen => All.FirstOrDefault(item => item.Number == ReaderSettings.Current.Reciter) ?? All[0];

        public string Link(Verse verse) => $"{folder}{verse.Surah.Number:000}{verse.Ayah:000}.mp3";
    }

    /// <summary>
    /// Plays single verses. The next one is already loaded while one plays, so they follow each other without a gap.
    /// Only surahs that were downloaded come from the disk, see OfflineSurahs.
    /// </summary>
    internal sealed class VersePlayer
    {
        private const int Kept = 8; // verses in the memory

        private readonly AudioPlayer other;
        private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
        private readonly List<KeyValuePair<string, Task<byte[]>>> loaded = new List<KeyValuePair<string, Task<byte[]>>>();
        private MediaPlayer media;
        private MediaSource source;
        private int turn;

        /// <param name="other">The player of the recitations. Only one of the two is heard at a time.</param>
        public VersePlayer(AudioPlayer other) => this.other = other;

        /// <summary>It started, stopped, or waits for the internet.</summary>
        public event Action Changed;

        /// <summary>The verse was heard to its end.</summary>
        public event Action Ended;

        public bool Playing { get; private set; }
        public bool Loading { get; private set; }
        public bool Failed { get; private set; }

        /// <param name="by">Somebody else than the chosen one, to hear how he sounds.</param>
        public async void Play(Verse verse, VerseReciter by = null)
        {
            int mine = ++turn;
            if (other.Playing) other.Pause();
            other.Changed -= GiveWay;
            other.Changed += GiveWay;
            Close();
            Show(playing: true, loading: true);

            byte[] data = await Load(verse, by ?? VerseReciter.Chosen);
            if (mine != turn) return;
            if (data == null)
            {
                Show(failed: true);
                return;
            }
            var stream = new InMemoryRandomAccessStream();
            using (var writer = new DataWriter(stream.GetOutputStreamAt(0)))
            {
                writer.WriteBytes(data);
                await writer.StoreAsync();
            }
            if (mine != turn) return;
            if (media == null) CreateMedia();
            // As loud as the recitations. The ear hears steps and not power, see AudioPlayer.
            media.Volume = other.Volume * other.Volume;
            source = MediaSource.CreateFromStream(stream, "audio/mpeg");
            media.Source = source;
            media.Play();
            Show(playing: true);
        }

        public void Stop()
        {
            turn++;
            other.Changed -= GiveWay;
            Close();
            if (Playing || Loading || Failed) Show();
        }

        /// <summary>Loads a verse that is likely to be next.</summary>
        public void Prepare(Verse verse)
        {
            Task<byte[]> _ = Load(verse, VerseReciter.Chosen);
        }

        /// <summary>Also for the verse that is heard right now.</summary>
        public void FollowSpeed()
        {
            if (source != null) media.PlaybackSession.PlaybackRate = ReaderSettings.Current.Speed;
        }

        private Task<byte[]> Load(Verse verse, VerseReciter reciter)
        {
            string link = reciter.Link(verse);
            KeyValuePair<string, Task<byte[]>> known = loaded.FirstOrDefault(item => item.Key == link);
            // One that failed is tried again.
            if (known.Value != null && !(known.Value.IsCompleted && known.Value.Result == null)) return known.Value;
            loaded.RemoveAll(item => item.Key == link);
            if (loaded.Count >= Kept) loaded.RemoveAt(0);
            Task<byte[]> task = Task.Run(() => OfflineSurahs.Read(verse, reciter) ?? Cloud.Read(link));
            loaded.Add(new KeyValuePair<string, Task<byte[]>>(link, task));
            return task;
        }

        private void CreateMedia()
        {
            media = new MediaPlayer { AutoPlay = false, AudioCategory = MediaPlayerAudioCategory.Media };
            media.CommandManager.IsEnabled = false; // the keys of the keyboard belong to the recitations
            media.MediaOpened += (sender, args) => Later(FollowSpeed);
            media.MediaEnded += (sender, args) => Later(() =>
            {
                Show();
                Ended?.Invoke();
            });
            media.MediaFailed += (sender, args) => Later(() => Show(failed: true));
        }

        /// <summary>A recitation was started somewhere else.</summary>
        private void GiveWay()
        {
            if (other.Playing) Stop();
        }

        private void Close()
        {
            if (source == null) return;
            media.Pause();
            media.Source = null;
            source.Dispose();
            source = null;
        }

        private void Show(bool playing = false, bool loading = false, bool failed = false)
        {
            Playing = playing;
            Loading = loading;
            Failed = failed;
            Changed?.Invoke();
        }

        /// <summary>From the thread of Windows to the one of the window, unless something else was started since.</summary>
        private void Later(Action action)
        {
            int mine = turn;
            dispatcher.BeginInvoke(new Action(() =>
            {
                if (mine == turn && source != null) action();
            }));
        }
    }
}
