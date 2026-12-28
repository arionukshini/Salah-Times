using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SalahTimes.Core
{
    /// <summary>
    /// Makes a QR code of a short text, up to 106 bytes. It only knows what that needs: bytes, the error correction M
    /// (15 % of it may be covered or dirty) and the sizes 1 to 6. The rules are the ones of ISO/IEC 18004.
    /// </summary>
    internal sealed class QrCode
    {
        // For each size: how many blocks the data is cut into, how much of it is in one, and how much correction it gets.
        private static readonly (int Blocks, int Data, int Correction)[] Sizes = { (1, 16, 10), (1, 28, 16), (1, 44, 26), (2, 32, 18), (2, 43, 24), (4, 27, 16) };

        private readonly bool[,] dark;
        private readonly bool[,] taken; // the parts that are the same in every code, or say something about it

        private QrCode(int version)
        {
            Size = 17 + 4 * version;
            dark = new bool[Size, Size];
            taken = new bool[Size, Size];
        }

        public int Size { get; }

        public bool IsDark(int x, int y) => dark[x, y];

        public static QrCode Make(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            int version = 1 + Array.FindIndex(Sizes, size => size.Blocks * size.Data >= bytes.Length + 2);
            if (version == 0) throw new ArgumentException("The text is too long", nameof(text));
            byte[] data = AddCorrection(Pack(bytes, Sizes[version - 1]), Sizes[version - 1]);

            // Eight patterns can be laid over it. The best one has the fewest places that confuse a camera.
            return Enumerable.Range(0, 8).Select(mask =>
            {
                var code = new QrCode(version);
                code.DrawFrame(version, mask);
                code.DrawData(data, mask);
                return code;
            }).OrderBy(code => code.Trouble()).First();
        }

        /// <summary>What kind of data it is, how long it is, the data, and then the usual filling.</summary>
        private static byte[] Pack(byte[] bytes, (int Blocks, int Data, int Correction) size)
        {
            var packed = new byte[size.Blocks * size.Data];
            // Four bits say "bytes" and eight how many, so everything lies half a byte further.
            var whole = new[] { (byte)4, (byte)(bytes.Length >> 4), (byte)(bytes.Length & 15) }.Concat(bytes.SelectMany(part => new[] { (byte)(part >> 4), (byte)(part & 15) })).ToArray();
            for (int i = 0; i < whole.Length; i++) packed[i / 2] |= (byte)(i % 2 == 0 ? whole[i] << 4 : whole[i]);
            for (int i = (whole.Length + 2) / 2, turn = 0; i < packed.Length; i++, turn++) packed[i] = (byte)(turn % 2 == 0 ? 0xEC : 0x11);
            return packed;
        }

        /// <summary>Adds the correction to each block, and mixes the blocks so that a stain hits a little of each.</summary>
        private static byte[] AddCorrection(byte[] data, (int Blocks, int Data, int Correction) size)
        {
            byte[][] blocks = Enumerable.Range(0, size.Blocks).Select(i => data.Skip(i * size.Data).Take(size.Data).ToArray()).ToArray();
            byte[][] corrections = blocks.Select(block => Correct(block, size.Correction)).ToArray();
            var mixed = new List<byte>();
            for (int i = 0; i < size.Data; i++) mixed.AddRange(blocks.Select(block => block[i]));
            for (int i = 0; i < size.Correction; i++) mixed.AddRange(corrections.Select(correction => correction[i]));
            return mixed.ToArray();
        }

        /// <summary>Reed-Solomon: the rest of a division in the field of 256 numbers.</summary>
        private static byte[] Correct(byte[] data, int length)
        {
            var divisor = new byte[length];
            divisor[length - 1] = 1;
            byte root = 1;
            for (int i = 0; i < length; i++)
            {
                for (int j = 0; j < length; j++) divisor[j] = (byte)(Multiply(divisor[j], root) ^ (j + 1 < length ? divisor[j + 1] : 0));
                root = Multiply(root, 2);
            }
            var rest = new byte[length];
            foreach (byte part in data)
            {
                byte factor = (byte)(part ^ rest[0]);
                for (int j = 0; j < length; j++) rest[j] = (byte)((j + 1 < length ? rest[j + 1] : 0) ^ Multiply(divisor[j], factor));
            }
            return rest;
        }

        private static byte Multiply(byte a, byte b)
        {
            int product = 0;
            for (int bit = 7; bit >= 0; bit--)
            {
                product = (product << 1) ^ ((product >> 7) * 0x11D);
                product ^= ((b >> bit) & 1) * a;
            }
            return (byte)product;
        }

        private void Set(int x, int y, bool value)
        {
            dark[x, y] = value;
            taken[x, y] = true;
        }

        /// <summary>The three big squares, the small one, the dotted lines between them, and which pattern lies over it.</summary>
        private void DrawFrame(int version, int mask)
        {
            for (int i = 0; i < Size; i++)
            {
                Set(6, i, i % 2 == 0);
                Set(i, 6, i % 2 == 0);
            }
            DrawSquare(3, 3, 4);
            DrawSquare(Size - 4, 3, 4);
            DrawSquare(3, Size - 4, 4);
            if (version > 1) DrawSquare(Size - 7, Size - 7, 2);

            // The correction M is 00, then the pattern, and ten bits that protect both.
            int rest = mask;
            for (int i = 0; i < 10; i++) rest = (rest << 1) ^ ((rest >> 9) * 0x537);
            int bits = (mask << 10 | rest) ^ 0x5412;
            bool Bit(int i) => (bits >> i & 1) != 0;
            for (int i = 0; i < 6; i++) Set(8, i, Bit(i));
            Set(8, 7, Bit(6));
            Set(8, 8, Bit(7));
            Set(7, 8, Bit(8));
            for (int i = 9; i < 15; i++) Set(14 - i, 8, Bit(i));
            for (int i = 0; i < 8; i++) Set(Size - 1 - i, 8, Bit(i));
            for (int i = 8; i < 15; i++) Set(8, Size - 15 + i, Bit(i));
            Set(8, Size - 8, true);
        }

        /// <summary>Rings around a middle: dark, but light in the second one from there and in the fourth.</summary>
        private void DrawSquare(int middleX, int middleY, int reach)
        {
            for (int y = Math.Max(0, middleY - reach); y <= Math.Min(Size - 1, middleY + reach); y++)
            {
                for (int x = Math.Max(0, middleX - reach); x <= Math.Min(Size - 1, middleX + reach); x++)
                {
                    int ring = Math.Max(Math.Abs(x - middleX), Math.Abs(y - middleY));
                    Set(x, y, reach == 2 ? ring != 1 : ring != 2 && ring != 4);
                }
            }
        }

        /// <summary>Up and down in columns of two, from the right to the left, around everything that is there already.</summary>
        private void DrawData(byte[] data, int mask)
        {
            int bit = 0;
            for (int right = Size - 1; right >= 1; right -= 2)
            {
                if (right == 6) right = 5; // the dotted line
                for (int step = 0; step < Size; step++)
                {
                    int y = ((right + 1) & 2) == 0 ? Size - 1 - step : step;
                    for (int x = right; x > right - 2; x--)
                    {
                        if (taken[x, y]) continue;
                        bool value = bit < data.Length * 8 && (data[bit / 8] >> (7 - bit % 8) & 1) != 0;
                        bit++;
                        dark[x, y] = value ^ IsTurned(mask, x, y);
                    }
                }
            }
        }

        private static bool IsTurned(int mask, int x, int y)
        {
            switch (mask)
            {
                case 0: return (x + y) % 2 == 0;
                case 1: return y % 2 == 0;
                case 2: return x % 3 == 0;
                case 3: return (x + y) % 3 == 0;
                case 4: return (x / 3 + y / 2) % 2 == 0;
                case 5: return x * y % 2 + x * y % 3 == 0;
                case 6: return (x * y % 2 + x * y % 3) % 2 == 0;
                default: return ((x + y) % 2 + x * y % 3) % 2 == 0;
            }
        }

        /// <summary>Points for long lines, for blocks, for what looks like a big square, and for too much of one color.</summary>
        private int Trouble()
        {
            int points = 0, darks = 0;
            for (int a = 0; a < Size; a++)
            {
                var row = new StringBuilder();
                var column = new StringBuilder();
                for (int b = 0; b < Size; b++)
                {
                    row.Append(dark[b, a] ? '1' : '0');
                    column.Append(dark[a, b] ? '1' : '0');
                    if (dark[b, a]) darks++;
                    if (a > 0 && b > 0 && dark[b, a] == dark[b - 1, a] && dark[b, a] == dark[b, a - 1] && dark[b, a] == dark[b - 1, a - 1]) points += 3;
                }
                points += TroubleIn(row.ToString()) + TroubleIn(column.ToString());
            }
            return points + Math.Abs(darks * 20 - Size * Size * 10) / (Size * Size) * 10;
        }

        private static int TroubleIn(string line)
        {
            int points = 0;
            for (int i = 0, length; i < line.Length; i += length)
            {
                length = 1;
                while (i + length < line.Length && line[i + length] == line[i]) length++;
                if (length >= 5) points += length - 2;
            }
            for (int i = 0; i + 11 <= line.Length; i++)
            {
                string part = line.Substring(i, 11);
                if (part == "10111010000" || part == "00001011101") points += 40;
            }
            return points;
        }
    }
}
