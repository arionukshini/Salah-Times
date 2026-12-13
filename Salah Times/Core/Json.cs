using System.IO;
using System.Runtime.Serialization.Json;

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
