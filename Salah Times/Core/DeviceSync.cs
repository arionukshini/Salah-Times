using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace SalahTimes.Core
{
    internal enum SyncState { Done, Working, Offline, Refused }

    /// <summary>
    /// Keeps the reading of the Quran and the daily duas the same on all devices that share a code, and nothing else of
    /// the app. It is off until the user turns it on. Everything is saved here first, so it also works without internet and is sent
    /// later. See server/sync for what the server does with it.
    /// </summary>
    internal sealed class DeviceSync
    {
        // Without the letters that look like a number: I, L, O and U.
        private const string Signs = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
        private const int CodeLength = 20;

        private const string PlanKey = "plan";

        private static readonly string FilePath = Folders.File("sync.json");
        private static DeviceSync current;

        private static readonly TimeSpan Moment = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan AfterTrouble = TimeSpan.FromMinutes(2);

        private readonly DispatcherTimer timer = new DispatcherTimer();
        private readonly Saved saved;
        private bool again; // something changed while it was on its way
        private Task sending = Task.CompletedTask;

        private DeviceSync()
        {
            saved = Json.Load<Saved>(FilePath) ?? new Saved();
            if (saved.Code?.Length != CodeLength) saved.Code = null;
            timer.Tick += (sender, args) => Go();
        }

        /// <summary>On, off, or how it went.</summary>
        public event Action Changed;

        /// <summary>Another device has read or changed something.</summary>
        public event Action Arrived;

        public static DeviceSync Current => current ?? (current = new DeviceSync());

        public bool IsOn => saved.Code != null;
        public SyncState State { get; private set; }

        /// <summary>The code was deleted from another device, so it is off here as well.</summary>
        public bool WasDeleted { get; private set; }

        /// <summary>In four parts, so it is easier to type.</summary>
        public string Code => string.Join("-", Enumerable.Range(0, CodeLength / 5).Select(part => saved.Code.Substring(part * 5, 5)));

        public DateTime? Last => saved.Last == 0 ? (DateTime?)null : new DateTime(saved.Last, DateTimeKind.Utc);

        /// <summary>With a new code.</summary>
        public void TurnOn()
        {
            var random = new byte[CodeLength];
            using (var generator = RandomNumberGenerator.Create()) generator.GetBytes(random);
            Begin(string.Concat(random.Select(part => Signs[part % Signs.Length])), true);
            Go();
        }

        /// <summary>With the code of another device. Null when it worked, or else why not.</summary>
        public async Task<string> Join(string typed)
        {
            string code = new string(typed.ToUpperInvariant().Replace('O', '0').Replace('I', '1').Replace('L', '1').Where(char.IsLetterOrDigit).ToArray());
            if (code.Length != CodeLength || code.Any(sign => Signs.IndexOf(sign) < 0)) return Texts.Say("Kodi ka 20 shenja, si në pajisjen tjetër.", "The code has 20 characters, as on your other device.");
            Begin(code, false);
            await Send();
            if (IsOn && State == SyncState.Done) return null;
            string reason = State == SyncState.Offline ? Texts.Say("Nuk ka internet. Provo përsëri.", "There is no internet. Try again.")
                : WasDeleted ? Texts.Say("Ky kod nuk u gjet.", "This code was not found.")
                : Texts.Say("Nuk u lidh. Provo përsëri.", "It could not connect. Try again.");
            TurnOff();
            return reason;
        }

        /// <summary>Only here. The other devices go on, and what they have read stays in the numbers.</summary>
        public void TurnOff() => End(false);

        /// <summary>From the server, so it ends on all devices. False without internet.</summary>
        public async Task<bool> Delete()
        {
            string code = saved.Code;
            (HttpStatusCode? status, _) = await Task.Run(() => Ask("DELETE", code, null));
            if (status != HttpStatusCode.NoContent) return false;
            TurnOff();
            return true;
        }

        /// <summary>The address in the QR code. The code is after the #, so it does not go to the server when it is opened.</summary>
        public string Address => Cloud.Sync + "join#" + saved.Code;

        /// <summary>In a moment, together with what else changes until then.</summary>
        public void Soon() => Wait(Moment);

        /// <summary>A page is opened that shows what the other devices may have changed in the meantime.</summary>
        public void Refresh()
        {
            if (Last is DateTime last && DateTime.UtcNow - last > TimeSpan.FromSeconds(20)) Go();
        }

        /// <summary>Now.</summary>
        public void Go()
        {
            if (!IsOn) return;
            if (State == SyncState.Working) again = true;
            else sending = Send();
        }

        /// <summary>Before the app closes: sends what was not sent yet, but does not keep the user waiting for long.</summary>
        public Task Finish()
        {
            if (timer.IsEnabled) Go();
            return Task.WhenAny(sending, Task.Delay(4000));
        }

        private void Wait(TimeSpan time)
        {
            if (!IsOn || (timer.IsEnabled && timer.Interval <= time)) return;
            timer.Interval = time;
            timer.Start();
        }

        private void End(bool deleted)
        {
            timer.Stop();
            saved.Code = null;
            Save();
            Save(); // so the spare forgets the code as well
            WasDeleted = deleted;
            State = SyncState.Done;
            Changed?.Invoke();
        }

        private void Begin(string code, bool start)
        {
            saved.Code = code;
            saved.Start = start;
            saved.Version = 0;
            saved.Sent = "";
            saved.Last = 0;
            // It stays the same, also after it was off. Or else what was read here would count as another device.
            saved.Device = saved.Device ?? Guid.NewGuid().ToString("N").Substring(0, 16);
            WasDeleted = false;
            State = SyncState.Done;
            Save();
        }

        private async Task Send()
        {
            timer.Stop();
            Show(SyncState.Working);
            await QuranText.Load(); // the places are checked with it
            do
            {
                again = false;
                string code = saved.Code, today = ReadingLog.Key(ReadingLog.Date);
                ReaderSettings settings = ReaderSettings.Current;
                DailyDuas daily = DailyDuas.Current;
                daily.Turn(DateTime.UtcNow);
                var question = new Question
                {
                    Device = saved.Device,
                    Version = saved.Version,
                    Start = saved.Start,
                    Days = ReadingLog.Current.Own(saved.Sent).ToDictionary(day => day.Key, day => day.Value.Copy()),
                    Duas = daily.Share,
                    Values = settings.Stamps.Concat(new[] { new KeyValuePair<string, Stamp>(PlanKey, daily.Plan) }).ToDictionary(item => item.Key, item => item.Value)
                };
                (HttpStatusCode? status, Answer answer) = await Task.Run(() => Ask("POST", code, question));
                if (saved.Code != code) // it was turned off in the meantime
                {
                    State = SyncState.Done;
                    return;
                }
                if (status == HttpStatusCode.NotFound)
                {
                    End(true);
                    return;
                }
                if (status != HttpStatusCode.OK || answer == null)
                {
                    Show(status == null ? SyncState.Offline : SyncState.Refused);
                    Wait(AfterTrouble);
                    return;
                }
                saved.Version = answer.Version;
                saved.Start = false;
                saved.Sent = today;
                saved.Last = DateTime.UtcNow.Ticks;
                Save();
                if (answer.Others == null) continue;
                ReadingLog.Current.SetOthers(answer.Others);
                Dictionary<string, Stamp> values = answer.Values ?? new Dictionary<string, Stamp>();
                settings.Take(values);
                values.TryGetValue(PlanKey, out Stamp plan);
                if (!daily.Take(plan, answer.Duas))
                {
                    saved.Version = 0; // so everything is answered again the next time
                    Save();
                }
                Arrived?.Invoke();
            }
            while (again);
            Show(SyncState.Done);
        }

        private void Show(SyncState state)
        {
            State = state;
            Changed?.Invoke();
        }

        private void Save() => Json.SaveSafely(FilePath, saved);

        /// <summary>What the server says, or no status when it cannot be reached. It waits, so not on the window's thread.</summary>
        private static (HttpStatusCode? Status, Answer Answer) Ask(string method, string code, Question question)
        {
            try
            {
                var request = (HttpWebRequest)WebRequest.Create(Cloud.Sync + "v1/reading");
                request.Method = method;
                request.UserAgent = "SalahTimes/" + App.VersionText;
                request.Timeout = request.ReadWriteTimeout = 15000;
                request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                request.Headers[HttpRequestHeader.Authorization] = "Bearer " + code;
                if (question != null)
                {
                    request.ContentType = "application/json";
                    using (Stream body = request.GetRequestStream()) Json.Write(body, question);
                }
                using (var response = (HttpWebResponse)request.GetResponse())
                using (Stream body = response.GetResponseStream())
                {
                    return (response.StatusCode, response.StatusCode == HttpStatusCode.OK ? Json.Read<Answer>(body) : null);
                }
            }
            catch (WebException error)
            {
                using (var response = error.Response as HttpWebResponse) return (response?.StatusCode, null);
            }
            catch (Exception error) when (error is IOException || error is SerializationException)
            {
                return (null, null);
            }
        }

        [DataContract]
        private sealed class Saved
        {
            [DataMember(Name = "code")] public string Code;
            [DataMember(Name = "device")] public string Device;
            [DataMember(Name = "version")] public long Version; // of the last answer
            [DataMember(Name = "start")] public bool Start; // the server does not know the code yet
            [DataMember(Name = "sent")] public string Sent; // the day of it. Older days do not change any more
            [DataMember(Name = "last")] public long Last;
        }

        [DataContract]
        private sealed class Question
        {
            [DataMember(Name = "device")] public string Device;
            [DataMember(Name = "version")] public long Version;
            [DataMember(Name = "start")] public bool Start;
            [DataMember(Name = "days")] public Dictionary<string, ReadingDay> Days;
            [DataMember(Name = "duas")] public DuaShare Duas;
            [DataMember(Name = "values")] public Dictionary<string, Stamp> Values;
        }

        [DataContract]
        private sealed class Answer
        {
            [DataMember(Name = "version")] public long Version { get; private set; }
            [DataMember(Name = "others")] public Dictionary<string, ReadingDay> Others { get; private set; }
            [DataMember(Name = "duas")] public List<DuaShare> Duas { get; private set; }
            [DataMember(Name = "values")] public Dictionary<string, Stamp> Values { get; private set; }
        }
    }
}
