using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows.Threading;
using Windows.Media;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage.Streams;

namespace SalahTimes.Core
{
    /// <summary>
    /// Plays recitations one after another. Windows shows what is playing next to its volume,
    /// and the media keys of the keyboard work too.
    /// </summary>
    internal sealed class AudioPlayer
    {
        /// <summary>Stands for "when this recitation ends" in the sleep timer.</summary>
        public const int SleepAtEnd = -1;

        private static readonly int[] SleepSteps = { 0, 15, 30, 60, SleepAtEnd };
        private static readonly double[] Speeds = { 1, 1.25, 1.5, 0.75 };

        private const int Tries = 3; // in a row, before it says that there is no internet
        private const int LongWait = 20; // seconds without a sound
        private static readonly TimeSpan GiveUp = TimeSpan.FromMinutes(3); // it should not start again at night

        private readonly RecitationSettings settings;
        private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
        private readonly DispatcherTimer sleep = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        private readonly DispatcherTimer watch = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        private readonly Random random = new Random();

        private MediaPlayer media;
        private MediaSource source;
        private Recitation searching; // its address is on the way
        private Recitation[] list = new Recitation[0]; // as it was chosen
        private Recitation[] queue = new Recitation[0]; // as it is played, shuffled or not
        private int at;
        private TimeSpan? waiting; // where to go once the file is open
        private bool wanted; // playing, or about to
        private bool saved; // it plays from the disk
        private TimeSpan heard; // how far it came before the connection was lost
        private int tries;
        private int silent; // seconds
        private int steady; // seconds
        private DateTime failedAt;
        private bool loading;
        private DateTime sleepAt;

        public AudioPlayer(RecitationSettings settings)
        {
            this.settings = settings;
            sleep.Tick += (sender, args) => CheckSleep();
            watch.Tick += (sender, args) => Watch();
            NetworkChange.NetworkAddressChanged += (sender, args) => Later(() =>
            {
                if (Failed && wanted) Again();
            });
        }

        /// <summary>Another recitation, play or pause, or one of the options.</summary>
        public event Action Changed;

        public Recitation Current { get; private set; }
        public bool Playing { get; private set; }
        public bool Failed { get; private set; }

        /// <summary>It should play, but the sound is still on its way.</summary>
        public bool Loading => wanted && !Failed && (searching != null || source != null && (waiting != null
            || media.PlaybackSession.PlaybackState == MediaPlaybackState.Buffering || media.PlaybackSession.PlaybackState == MediaPlaybackState.Opening));

        public int Place => at + 1;
        public int Count => queue.Length;
        public Recitation Following => queue.Length < 2 || (at + 1 == queue.Length && Repeat != RepeatMode.All) ? null : queue[(at + 1) % queue.Length];

        public bool Shuffle => settings.Shuffle;
        public RepeatMode Repeat => settings.Repeat;
        public double Speed => settings.Speed;
        public int SleepMinutes { get; private set; }
        public TimeSpan SleepLeft => sleepAt - DateTime.UtcNow;

        public double Volume
        {
            get => settings.Volume;
            set
            {
                settings.Volume = Math.Max(0, Math.Min(1, value));
                ApplyVolume();
                Changed?.Invoke();
            }
        }

        public TimeSpan Position
        {
            get => waiting ?? (source == null ? TimeSpan.Zero : media.PlaybackSession.Position);
            set
            {
                if (Current == null) return;
                double seconds = value.TotalSeconds;
                if (Current.Length > TimeSpan.Zero) seconds = Math.Min(Current.Length.TotalSeconds - 0.5, seconds);
                var time = TimeSpan.FromSeconds(Math.Max(0, seconds));
                heard = time;
                if (source == null || waiting != null) waiting = time;
                else media.PlaybackSession.Position = time;
            }
        }

        /// <summary>Plays one, and then the others of the list it was chosen from.</summary>
        public void Play(IEnumerable<Recitation> items, Recitation item)
        {
            Line(items, item);
            Start(TimeSpan.Zero);
        }

        public void PlayShuffled(IEnumerable<Recitation> items)
        {
            Recitation[] all = items.ToArray();
            if (all.Length == 0) return;
            settings.Shuffle = true;
            Play(all, all[random.Next(all.Length)]);
        }

        /// <summary>Puts the last one back where it was left, without playing it.</summary>
        public void Restore(IEnumerable<Recitation> items)
        {
            Recitation last = items.FirstOrDefault(item => item.Id == settings.Last);
            if (Current != null || last == null) return;
            Line(items, last);
            Select();
            waiting = TimeSpan.FromSeconds(settings.LastSeconds);
            Changed?.Invoke();
        }

        public void Toggle()
        {
            if (Current == null) return;
            if (searching != null && wanted) Pause();
            else if (source == null || Failed) Start(Position);
            else if (Playing) Pause();
            else Resume();
        }

        public void Pause()
        {
            wanted = false;
            if (source != null) media.Pause();
            Show(false);
            Remember();
        }

        public void Next() => Go(at + 1);

        /// <summary>Back to the start first, and to the one before when it had only just begun.</summary>
        public void Previous()
        {
            if (Position.TotalSeconds > 4) Position = TimeSpan.Zero;
            else Go(at - 1);
        }

        public void Skip(double seconds) => Position += TimeSpan.FromSeconds(seconds);

        public void Stop()
        {
            Remember();
            wanted = false;
            searching = null;
            Close();
            SetSleep(0);
            if (Current != null) Current.Current = Current.Playing = false;
            Current = null;
            waiting = null;
            Failed = false;
            Playing = false;
            list = queue = new Recitation[0];
            Changed?.Invoke();
        }

        public void ToggleShuffle()
        {
            settings.Shuffle = !settings.Shuffle;
            if (Current != null) Line(list, Current);
            Keep();
        }

        public void NextRepeat()
        {
            settings.Repeat = (RepeatMode)(((int)settings.Repeat + 1) % 3);
            Keep();
        }

        public void NextSpeed()
        {
            settings.Speed = Speeds[(Array.IndexOf(Speeds, settings.Speed) + 1) % Speeds.Length];
            if (source != null && waiting == null) media.PlaybackSession.PlaybackRate = settings.Speed;
            Keep();
        }

        public void NextSleep()
        {
            SetSleep(SleepSteps[(Array.IndexOf(SleepSteps, SleepMinutes) + 1) % SleepSteps.Length]);
            Changed?.Invoke();
        }

        /// <summary>The names are in another language now, also for Windows.</summary>
        public void Rename()
        {
            if (Current == null) return;
            if (source != null && media.Source is MediaPlaybackItem item) Describe(item);
            Changed?.Invoke();
        }

        /// <summary>Saves what is playing and where, to go on from there another day.</summary>
        public void Remember()
        {
            if (Current != null)
            {
                settings.Last = Current.Id;
                settings.LastSeconds = Math.Round(Position.TotalSeconds);
            }
            settings.Save();
        }

        private void Line(IEnumerable<Recitation> items, Recitation first)
        {
            list = items.ToArray();
            queue = settings.Shuffle
                ? new[] { first }.Concat(list.Where(item => item != first).OrderBy(item => random.Next())).ToArray()
                : list;
            at = Math.Max(0, Array.IndexOf(queue, first));
        }

        private void Go(int place)
        {
            if (queue.Length == 0) return;
            at = (place + queue.Length) % queue.Length;
            Start(TimeSpan.Zero);
        }

        private void Select()
        {
            if (Current != null) Current.Current = Current.Playing = false;
            Current = queue[at];
            Current.Current = true;
            Failed = false;
        }

        private void Start(TimeSpan start)
        {
            tries = 0;
            Open(start);
        }

        private void Open(TimeSpan start)
        {
            Select();
            wanted = true;
            waiting = heard = start;
            silent = steady = 0;
            watch.Start();
            if (media == null) CreateMedia();
            MediaSource old = source;
            if (Current.Download == DownloadState.Saved && !File.Exists(Current.SavedPath)) Current.Download = DownloadState.None;
            saved = Current.Download == DownloadState.Saved;
            if (Current.Source == null)
            {
                Search();
                return;
            }
            searching = null;
            source = MediaSource.CreateFromUri(Current.Source);
            var item = new MediaPlaybackItem(source);
            Describe(item);
            media.Source = item;
            old?.Dispose();
            Show(true);
            Remember();
        }

        /// <summary>A surah only gets its address once somebody wants to hear it.</summary>
        private async void Search()
        {
            Close(); // the one before does not go on in the meantime
            Recitation item = searching = Current;
            Show(true);
            Remember();
            bool found = await item.Find();
            if (searching != item) return;
            searching = null;
            if (found && wanted) Open(waiting ?? TimeSpan.Zero);
            else if (wanted) Fail(waiting ?? TimeSpan.Zero);
        }

        private void CreateMedia()
        {
            media = new MediaPlayer { AutoPlay = false, AudioCategory = MediaPlayerAudioCategory.Media };
            ApplyVolume();
            media.MediaOpened += (sender, args) => Later(Opened);
            media.MediaEnded += (sender, args) => Later(Ended);
            media.MediaFailed += (sender, args) => Later(Again);
            media.PlaybackSession.PlaybackStateChanged += (sender, args) => Later(StateChanged);

            MediaPlaybackCommandManager keys = media.CommandManager;
            keys.NextBehavior.EnablingRule = MediaCommandEnablingRule.Always;
            keys.PreviousBehavior.EnablingRule = MediaCommandEnablingRule.Always;
            keys.NextReceived += (sender, args) =>
            {
                args.Handled = true;
                Later(Next);
            };
            keys.PreviousReceived += (sender, args) =>
            {
                args.Handled = true;
                Later(Previous);
            };
        }

        private void Opened()
        {
            if (source == null) return;
            Current.Learn(media.PlaybackSession.NaturalDuration);
            media.PlaybackSession.PlaybackRate = settings.Speed;
            if (waiting is TimeSpan start)
            {
                if (start > TimeSpan.Zero) media.PlaybackSession.Position = start;
                waiting = null;
            }
            if (wanted) media.Play();
            CheckLoading();
        }

        private void CheckLoading()
        {
            if (loading == Loading) return;
            loading = !loading;
            Changed?.Invoke();
        }

        private void Ended()
        {
            if (SleepMinutes == SleepAtEnd)
            {
                SetSleep(0);
                Finish();
            }
            else if (Repeat == RepeatMode.One) Resume();
            else if (Following == null) Finish();
            else Go(at + 1);
        }

        private void Finish()
        {
            Position = TimeSpan.Zero;
            Pause();
        }

        private void Resume()
        {
            wanted = true;
            watch.Start();
            media.Play();
            Show(true);
        }

        /// <summary>Follows Windows, where it can also be paused and played.</summary>
        private void StateChanged()
        {
            CheckLoading();
            if (source == null || waiting != null) return;
            MediaPlaybackState state = media.PlaybackSession.PlaybackState;
            if (state == MediaPlaybackState.Playing && !Playing)
            {
                wanted = true;
                Show(true);
            }
            else if (state == MediaPlaybackState.Paused && Playing && (Current.Length == TimeSpan.Zero || Position < Current.Length - TimeSpan.FromSeconds(1)))
            {
                wanted = false;
                Show(false);
                Remember();
            }
        }

        /// <summary>Windows goes on by itself after short cuts. This is for what it does not manage.</summary>
        private void Watch()
        {
            if (!wanted || Current == null) watch.Stop();
            else if (Failed)
            {
                if (DateTime.UtcNow - failedAt > GiveUp) wanted = false;
                else if (++silent % 10 == 0) Again();
            }
            else if (Loading)
            {
                steady = 0;
                if (++silent >= LongWait) Again();
            }
            else
            {
                silent = 0;
                heard = Position;
                if (++steady > 5) tries = 0;
                if (steady % 30 == 0) Remember();
            }
        }

        /// <summary>The connection was lost: opens it once more at the same place.</summary>
        private void Again()
        {
            if (source == null && !Failed) return;
            TimeSpan place = waiting ?? heard;
            if (!wanted)
            {
                Close();
                waiting = place;
            }
            else if (saved)
            {
                // The file is broken or gone.
                Current.Download = DownloadState.None;
                Open(place);
            }
            else if (Failed || ++tries <= Tries) Open(place);
            else Fail(place);
        }

        private void Fail(TimeSpan place)
        {
            if (tries <= Tries + 1) failedAt = DateTime.UtcNow;
            tries = Tries + 2; // the time counts from the first failure
            waiting = place;
            Failed = true;
            Show(false);
        }

        /// <summary>Its file is about to be deleted, so it goes on from the internet.</summary>
        public void LetGo(Recitation item)
        {
            if (item != Current || source == null || !saved) return;
            TimeSpan place = Position;
            if (wanted) Start(place);
            else
            {
                Close();
                waiting = place;
            }
        }

        private void Close()
        {
            if (source == null) return;
            media.Pause();
            media.Source = null;
            source.Dispose();
            source = null;
        }

        private void Show(bool playing)
        {
            Playing = playing;
            if (Current != null) Current.Playing = playing;
            Changed?.Invoke();
        }

        private void SetSleep(int minutes)
        {
            SleepMinutes = minutes;
            sleepAt = DateTime.UtcNow.AddMinutes(minutes);
            sleep.IsEnabled = minutes > 0;
        }

        private void CheckSleep()
        {
            if (DateTime.UtcNow < sleepAt) return;
            SetSleep(0);
            Pause();
        }

        private void Keep()
        {
            settings.Save();
            Changed?.Invoke();
        }

        /// <summary>The ear hears steps and not power, so the lower half of the slider gets more room.</summary>
        private void ApplyVolume()
        {
            if (media != null) media.Volume = settings.Volume * settings.Volume;
        }

        private void Later(Action action) => dispatcher.BeginInvoke(action);

        /// <summary>The name and the cover for the little player of Windows.</summary>
        private async void Describe(MediaPlaybackItem item)
        {
            MediaItemDisplayProperties shown = item.GetDisplayProperties();
            shown.Type = MediaPlaybackType.Music;
            shown.MusicProperties.Title = Current.FullName;
            shown.MusicProperties.Artist = Current.Reciter;
            shown.MusicProperties.AlbumTitle = Current.Credit.Length > 0 ? Current.Credit : Texts.Current.EnglishQuran ? "Quran" : "Kurani";
            item.ApplyDisplayProperties(shown);

            string key = Current.Cover;
            byte[] cover = key == null ? Covers.StarFile() : await Task.Run(() => Covers.Read(key));
            if (cover == null) return;
            var stream = new InMemoryRandomAccessStream();
            using (var writer = new DataWriter(stream.GetOutputStreamAt(0)))
            {
                writer.WriteBytes(cover);
                await writer.StoreAsync();
            }
            shown.Thumbnail = RandomAccessStreamReference.CreateFromStream(stream);
            item.ApplyDisplayProperties(shown);
        }
    }
}
