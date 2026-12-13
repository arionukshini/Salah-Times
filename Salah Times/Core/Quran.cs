using System.Runtime.Serialization;

namespace SalahTimes.Core
{
    [DataContract]
    public sealed class Surah
    {
        [DataMember(Name = "number")] public int Number { get; private set; }
        [DataMember(Name = "name")] public string Name { get; private set; }
        [DataMember(Name = "arabic")] public string Arabic { get; private set; }
        [DataMember(Name = "ayahs")] public int Ayahs { get; private set; }
        [DataMember(Name = "place")] public string Place { get; private set; }

        public string Note => $"{Ayahs} ajete, {Place}";
    }

    [DataContract]
    public sealed class Reciter
    {
        [DataMember(Name = "id")] public string Id { get; private set; }
        [DataMember(Name = "name")] public string Name { get; private set; }
        [DataMember(Name = "arabic")] public string Arabic { get; private set; }
        [DataMember(Name = "country")] public string Country { get; private set; }
    }

    public static class Quran
    {
        public static readonly Surah[] Surahs = Json.Embedded<Surah[]>("surahs.json");
        public static readonly Reciter[] Reciters = Json.Embedded<Reciter[]>("reciters.json");
    }
}
