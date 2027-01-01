using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace SalahTimes.Core
{
    internal static class Json
    {
        private static readonly DataContractJsonSerializerSettings Options =
            new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true };

        private static readonly Dictionary<string, byte[]> Unwritten = new Dictionary<string, byte[]>(); // the newest of each file
        private static Task writing = Task.CompletedTask;
        private static bool busy;

        /// <summary>Throws a SerializationException for everything that is not what it should be, also when it is no text at all.</summary>
        public static T Read<T>(Stream stream)
        {
            try
            {
                return (T)new DataContractJsonSerializer(typeof(T), Options).ReadObject(stream);
            }
            catch (Exception error) when (error is XmlException || error is FormatException || error is ArgumentException || error is InvalidCastException || error is OverflowException)
            {
                throw new SerializationException(error.Message, error);
            }
        }

        public static void Write<T>(Stream stream, T value) =>
            new DataContractJsonSerializer(typeof(T), Options).WriteObject(stream, value);

        public static string Text<T>(T value) => Encoding.UTF8.GetString(Bytes(value));

        private static byte[] Bytes<T>(T value)
        {
            using (var stream = new MemoryStream())
            {
                Write(stream, value);
                return stream.ToArray();
            }
        }

        /// <summary>Null when it is something else.</summary>
        public static T Parse<T>(string text) where T : class
        {
            try
            {
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(text))) return Read<T>(stream);
            }
            catch (SerializationException)
            {
                return null;
            }
        }

        /// <summary>The file, or its spare when it is missing or damaged, or null when neither can be read.</summary>
        public static T Load<T>(string path) where T : class => LoadOne<T>(path) ?? LoadOne<T>(Spare(path));

        private static T LoadOne<T>(string path) where T : class
        {
            try
            {
                using (FileStream stream = File.OpenRead(path)) return Read<T>(stream);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is SerializationException)
            {
                return null;
            }
        }

        /// <summary>For what can be asked for again, like a list from the internet.</summary>
        public static void Save<T>(string path, T value) => Put(path, Bytes(value), false);

        /// <summary>
        /// For what only the user has. It is on the disk before it takes the place of the last one, because Windows
        /// writes later than it says, and a computer that loses its power in between leaves a file full of zeros.
        /// The last one stays as a spare. To wait for the disk takes a moment, so it happens next to the window and not in it.
        /// </summary>
        public static void SaveSafely<T>(string path, T value)
        {
            byte[] data = Bytes(value);
            lock (Unwritten)
            {
                Unwritten[path] = data;
                if (busy) return;
                busy = true;
                writing = Task.Run(WriteAll);
            }
        }

        /// <summary>Waits for what is not on the disk yet. Called before the app closes.</summary>
        public static void Finish()
        {
            Task last;
            lock (Unwritten) last = writing;
            last.Wait(TimeSpan.FromSeconds(5));
        }

        private static void WriteAll()
        {
            while (true)
            {
                KeyValuePair<string, byte[]> next;
                lock (Unwritten)
                {
                    busy = Unwritten.Count > 0;
                    if (!busy) return;
                    next = Unwritten.First();
                    Unwritten.Remove(next.Key);
                }
                Put(next.Key, next.Value, true);
            }
        }

        private static string Spare(string path) => path + ".old";

        private static void Put(string path, byte[] data, bool safely)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string draft = path + ".new";
                using (FileStream stream = File.Create(draft))
                {
                    stream.Write(data, 0, data.Length);
                    stream.Flush(safely);
                }
                if (File.Exists(path)) File.Replace(draft, path, safely ? Spare(path) : null);
                else File.Move(draft, path);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is NotSupportedException)
            {
                // The choice still holds until the app closes.
            }
        }

        /// <summary>Reads one of the files from shared/data that are built into the app.</summary>
        public static T Embedded<T>(string name)
        {
            using (Stream stream = typeof(Json).Assembly.GetManifestResourceStream(name))
            {
                return Read<T>(stream);
            }
        }
    }
}
