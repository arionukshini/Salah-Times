using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace SalahTimes.Core
{
    internal static class Json
    {
        private static readonly DataContractJsonSerializerSettings Options =
            new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true };

        public static T Read<T>(Stream stream) =>
            (T)new DataContractJsonSerializer(typeof(T), Options).ReadObject(stream);

        public static void Write<T>(Stream stream, T value) =>
            new DataContractJsonSerializer(typeof(T), Options).WriteObject(stream, value);

        public static string Text<T>(T value)
        {
            using (var stream = new MemoryStream())
            {
                Write(stream, value);
                return Encoding.UTF8.GetString(stream.ToArray());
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

        /// <summary>Null when the file is missing or damaged.</summary>
        public static T Load<T>(string path) where T : class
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

        public static void Save<T>(string path, T value)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string draft = path + ".new";
                using (FileStream stream = File.Create(draft)) Write(stream, value);
                if (File.Exists(path)) File.Replace(draft, path, null);
                else File.Move(draft, path);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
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
