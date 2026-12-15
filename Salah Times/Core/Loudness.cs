using System;
using System.Linq;
using System.Runtime.InteropServices;

namespace SalahTimes.Core
{
    /// <summary>
    /// Listens to short pieces spread over a recording, so its sound can be drawn.
    /// Uses the decoder that comes with Windows.
    /// </summary>
    internal static class Loudness
    {
        private const int Count = 200;
        private const double Piece = 0.35; // seconds
        private const int AudioStream = unchecked((int)0xFFFFFFFD);
        private const int Ended = 2;

        private static Guid majorType = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        private static Guid subtype = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        private static Guid audio = new Guid("73647561-0000-0010-8000-00aa00389b71");
        private static Guid pcm = new Guid("00000001-0000-0010-8000-00aa00389b71");
        private static Guid ticks = Guid.Empty;

        /// <summary>Values from 0 to 1, or null when Windows cannot read the file.</summary>
        public static float[] Read(string path, TimeSpan length)
        {
            try
            {
                return Measure(path, length.TotalSeconds);
            }
            catch (Exception error) when (error is ExternalException || error is DllNotFoundException || error is InvalidCastException
                || error is System.IO.IOException || error is UnauthorizedAccessException)
            {
                return null;
            }
        }

        private static float[] Measure(string path, double length)
        {
            MFStartup(0x20070, 1);
            IMFSourceReader reader = null;
            try
            {
                MFCreateSourceReaderFromURL(path, IntPtr.Zero, out reader);
                MFCreateMediaType(out IMFMediaType type);
                type.SetGUID(ref majorType, ref audio);
                type.SetGUID(ref subtype, ref pcm);
                reader.SetCurrentMediaType(AudioStream, IntPtr.Zero, type);

                var levels = new double[Count];
                double step = length / Count;
                double at = 0; // how far it has been read
                for (int i = 0; i < Count; i++)
                {
                    double start = i * step;
                    if (start - at > 0.5)
                    {
                        var time = new Variant { Type = 20, Value = (long)(start * 1e7) };
                        reader.SetCurrentPosition(ref ticks, ref time);
                    }
                    double sum = 0;
                    long samples = 0;
                    double until = start + Math.Min(Piece, step);
                    do
                    {
                        reader.ReadSample(AudioStream, 0, out _, out int flags, out long stamp, out IMFSample sample);
                        if (sample != null)
                        {
                            at = Add(sample, stamp, ref sum, ref samples);
                            Marshal.ReleaseComObject(sample);
                        }
                        if ((flags & Ended) != 0) break;
                    } while (at < until);
                    levels[i] = samples == 0 ? 0 : Math.Sqrt(sum / samples);
                }

                // The loudest few would push all others down, so they are cut a little.
                double top = Math.Max(1, levels.OrderBy(level => level).ElementAt(Count * 96 / 100));
                return levels.Select(level => (float)Math.Min(1, level / top)).ToArray();
            }
            finally
            {
                if (reader != null) Marshal.ReleaseComObject(reader);
                MFShutdown();
            }
        }

        private static double Add(IMFSample sample, long stamp, ref double sum, ref long samples)
        {
            sample.GetSampleDuration(out long duration);
            sample.ConvertToContiguousBuffer(out IMFMediaBuffer buffer);
            buffer.Lock(out IntPtr data, out _, out int bytes);
            var values = new short[bytes / 2];
            Marshal.Copy(data, values, 0, values.Length);
            buffer.Unlock();
            Marshal.ReleaseComObject(buffer);
            foreach (short value in values) sum += (double)value * value;
            samples += values.Length;
            return (stamp + duration) / 1e7;
        }

        [DllImport("mfplat.dll", PreserveSig = false)]
        private static extern void MFStartup(int version, int flags);

        [DllImport("mfplat.dll")]
        private static extern int MFShutdown();

        [DllImport("mfplat.dll", PreserveSig = false)]
        private static extern void MFCreateMediaType(out IMFMediaType type);

        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        private static extern void MFCreateSourceReaderFromURL(string url, IntPtr attributes, out IMFSourceReader reader);

        [StructLayout(LayoutKind.Sequential)]
        private struct Variant
        {
            public short Type;
            public short A, B, C;
            public long Value;
            public IntPtr Rest;
        }

        // Only the methods with parameters are used. The others hold their places in the list.
        [ComImport, Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFSourceReader
        {
            void GetStreamSelection();
            void SetStreamSelection();
            void GetNativeMediaType();
            void GetCurrentMediaType();
            void SetCurrentMediaType(int stream, IntPtr reserved, IMFMediaType type);
            void SetCurrentPosition(ref Guid format, ref Variant position);
            void ReadSample(int stream, int control, out int actual, out int flags, out long stamp, out IMFSample sample);
        }

        [ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFMediaType
        {
            void A0(); void A1(); void A2(); void A3(); void A4(); void A5(); void A6();
            void A7(); void A8(); void A9(); void A10(); void A11(); void A12(); void A13();
            void A14(); void A15(); void A16(); void A17(); void A18(); void A19(); void A20();
            void SetGUID(ref Guid key, ref Guid value);
        }

        [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFSample
        {
            void A0(); void A1(); void A2(); void A3(); void A4(); void A5(); void A6(); void A7(); void A8(); void A9();
            void A10(); void A11(); void A12(); void A13(); void A14(); void A15(); void A16(); void A17(); void A18(); void A19();
            void A20(); void A21(); void A22(); void A23(); void A24(); void A25(); void A26(); void A27(); void A28(); void A29();
            void GetSampleFlags();
            void SetSampleFlags();
            void GetSampleTime();
            void SetSampleTime();
            void GetSampleDuration(out long duration);
            void SetSampleDuration();
            void GetBufferCount();
            void GetBufferByIndex();
            void ConvertToContiguousBuffer(out IMFMediaBuffer buffer);
        }

        [ComImport, Guid("045fa593-8799-42b8-bc8d-8968c6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFMediaBuffer
        {
            void Lock(out IntPtr data, out int most, out int length);
            void Unlock();
        }
    }
}
