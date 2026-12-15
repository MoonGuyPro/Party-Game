using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PartyGame
{
    /// <summary>Minimal QR code encoder: byte mode, error correction level M, versions 1–10.</summary>
    public static class QrCode
    {
        static readonly int[] EccPerBlock = { 0, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26 };
        static readonly int[] NumBlocks = { 0, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5 };
        const int EccFormatBits = 0; // level M

        public static Texture2D ToTexture(string text, int quietZone = 4)
        {
            var m = Encode(text);
            int n = m.GetLength(0);
            int size = n + quietZone * 2;
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int mx = x - quietZone, my = y - quietZone;
                bool dark = mx >= 0 && my >= 0 && mx < n && my < n && m[mx, my];
                // Texture rows go bottom-up
                px[(size - 1 - y) * size + x] = dark ? new Color32(0, 0, 0, 255) : new Color32(255, 255, 255, 255);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static bool[,] Encode(string text)
        {
            byte[] data = Encoding.UTF8.GetBytes(text);
            int ver;
            for (ver = 1; ver <= 10; ver++)
            {
                int need = 4 + (ver < 10 ? 8 : 16) + data.Length * 8;
                if (need <= NumDataCodewords(ver) * 8) break;
            }
            if (ver > 10) throw new ArgumentException("Text too long for QR v10");

            var bits = new List<bool>();
            Append(bits, 4, 4);
            Append(bits, data.Length, ver < 10 ? 8 : 16);
            foreach (byte b in data) Append(bits, b, 8);
            int capBits = NumDataCodewords(ver) * 8;
            Append(bits, 0, Math.Min(4, capBits - bits.Count));
            Append(bits, 0, (8 - bits.Count % 8) % 8);
            for (int pad = 0xEC; bits.Count < capBits; pad ^= 0xEC ^ 0x11) Append(bits, pad, 8);

            var dataCw = new byte[bits.Count / 8];
            for (int i = 0; i < bits.Count; i++)
                if (bits[i]) dataCw[i >> 3] |= (byte)(1 << (7 - (i & 7)));

            var q = new Builder(ver);
            q.DrawFunctionPatterns();
            q.DrawCodewords(AddEccAndInterleave(dataCw, ver));

            int best = 0, bestPenalty = int.MaxValue;
            for (int mask = 0; mask < 8; mask++)
            {
                q.ApplyMask(mask);
                q.DrawFormatBits(mask);
                int p = q.Penalty();
                if (p < bestPenalty) { best = mask; bestPenalty = p; }
                q.ApplyMask(mask); // undo
            }
            q.ApplyMask(best);
            q.DrawFormatBits(best);
            return q.modules;
        }

        static void Append(List<bool> bits, int val, int len)
        {
            for (int i = len - 1; i >= 0; i--) bits.Add(((val >> i) & 1) != 0);
        }

        static int NumRawDataModules(int ver)
        {
            int result = (16 * ver + 128) * ver + 64;
            if (ver >= 2)
            {
                int numAlign = ver / 7 + 2;
                result -= (25 * numAlign - 10) * numAlign - 55;
                if (ver >= 7) result -= 36;
            }
            return result;
        }

        static int NumDataCodewords(int ver) => NumRawDataModules(ver) / 8 - EccPerBlock[ver] * NumBlocks[ver];

        static byte[] AddEccAndInterleave(byte[] data, int ver)
        {
            int numBlocks = NumBlocks[ver];
            int blockEccLen = EccPerBlock[ver];
            int rawCodewords = NumRawDataModules(ver) / 8;
            int numShortBlocks = numBlocks - rawCodewords % numBlocks;
            int shortBlockLen = rawCodewords / numBlocks;

            byte[] divisor = RsDivisor(blockEccLen);
            var blocks = new List<byte[]>();
            for (int i = 0, k = 0; i < numBlocks; i++)
            {
                int datLen = shortBlockLen - blockEccLen + (i < numShortBlocks ? 0 : 1);
                var dat = new byte[datLen];
                Array.Copy(data, k, dat, 0, datLen);
                k += datLen;
                byte[] ecc = RsRemainder(dat, divisor);
                var block = new byte[shortBlockLen + 1];
                Array.Copy(dat, 0, block, 0, datLen);
                // Short blocks get a placeholder byte at index datLen that is skipped on interleave
                int eccStart = shortBlockLen + 1 - blockEccLen;
                Array.Copy(ecc, 0, block, eccStart, blockEccLen);
                blocks.Add(block);
            }

            var result = new List<byte>(rawCodewords);
            for (int i = 0; i < blocks[0].Length; i++)
            for (int j = 0; j < blocks.Count; j++)
                if (i != shortBlockLen - blockEccLen || j >= numShortBlocks)
                    result.Add(blocks[j][i]);
            return result.ToArray();
        }

        static byte[] RsDivisor(int degree)
        {
            var result = new byte[degree];
            result[degree - 1] = 1;
            int root = 1;
            for (int i = 0; i < degree; i++)
            {
                for (int j = 0; j < degree; j++)
                {
                    result[j] = Mul(result[j], root);
                    if (j + 1 < degree) result[j] ^= result[j + 1];
                }
                root = Mul(root, 0x02);
            }
            return result;
        }

        static byte[] RsRemainder(byte[] data, byte[] divisor)
        {
            var result = new byte[divisor.Length];
            foreach (byte b in data)
            {
                int factor = b ^ result[0];
                Array.Copy(result, 1, result, 0, result.Length - 1);
                result[result.Length - 1] = 0;
                for (int i = 0; i < result.Length; i++) result[i] ^= Mul(divisor[i], factor);
            }
            return result;
        }

        static byte Mul(int x, int y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--)
            {
                z = (z << 1) ^ ((z >> 7) * 0x11D);
                z ^= ((y >> i) & 1) * x;
            }
            return (byte)z;
        }

        class Builder
        {
            public readonly bool[,] modules;
            readonly bool[,] isFunction;
            readonly int size;
            readonly int ver;

            public Builder(int ver)
            {
                this.ver = ver;
                size = ver * 4 + 17;
                modules = new bool[size, size];
                isFunction = new bool[size, size];
            }

            void SetF(int x, int y, bool dark)
            {
                modules[x, y] = dark;
                isFunction[x, y] = true;
            }

            static bool Bit(int x, int i) => ((x >> i) & 1) != 0;

            public void DrawFunctionPatterns()
            {
                for (int i = 0; i < size; i++)
                {
                    SetF(6, i, i % 2 == 0);
                    SetF(i, 6, i % 2 == 0);
                }
                DrawFinder(3, 3);
                DrawFinder(size - 4, 3);
                DrawFinder(3, size - 4);

                int[] pos = AlignmentPositions();
                int n = pos.Length;
                for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    if (!(i == 0 && j == 0 || i == 0 && j == n - 1 || i == n - 1 && j == 0))
                        DrawAlignment(pos[i], pos[j]);

                DrawFormatBits(0);
                DrawVersion();
            }

            void DrawFinder(int x, int y)
            {
                for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int dist = Math.Max(Math.Abs(dx), Math.Abs(dy));
                    int xx = x + dx, yy = y + dy;
                    if (xx >= 0 && xx < size && yy >= 0 && yy < size)
                        SetF(xx, yy, dist != 2 && dist != 4);
                }
            }

            void DrawAlignment(int x, int y)
            {
                for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                    SetF(x + dx, y + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
            }

            int[] AlignmentPositions()
            {
                if (ver == 1) return Array.Empty<int>();
                int numAlign = ver / 7 + 2;
                int step = (ver * 8 + numAlign * 3 + 5) / (numAlign * 4 - 4) * 2;
                var result = new int[numAlign];
                result[0] = 6;
                for (int i = numAlign - 1, pos = size - 7; i >= 1; i--, pos -= step) result[i] = pos;
                return result;
            }

            public void DrawFormatBits(int mask)
            {
                int data = EccFormatBits << 3 | mask;
                int rem = data;
                for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
                int bits = (data << 10 | rem) ^ 0x5412;

                for (int i = 0; i <= 5; i++) SetF(8, i, Bit(bits, i));
                SetF(8, 7, Bit(bits, 6));
                SetF(8, 8, Bit(bits, 7));
                SetF(7, 8, Bit(bits, 8));
                for (int i = 9; i < 15; i++) SetF(14 - i, 8, Bit(bits, i));

                for (int i = 0; i < 8; i++) SetF(size - 1 - i, 8, Bit(bits, i));
                for (int i = 8; i < 15; i++) SetF(8, size - 15 + i, Bit(bits, i));
                SetF(8, size - 8, true);
            }

            void DrawVersion()
            {
                if (ver < 7) return;
                int rem = ver;
                for (int i = 0; i < 12; i++) rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
                int bits = ver << 12 | rem;
                for (int i = 0; i < 18; i++)
                {
                    bool bit = Bit(bits, i);
                    int a = size - 11 + i % 3, b = i / 3;
                    SetF(a, b, bit);
                    SetF(b, a, bit);
                }
            }

            public void DrawCodewords(byte[] data)
            {
                int i = 0;
                for (int right = size - 1; right >= 1; right -= 2)
                {
                    if (right == 6) right = 5;
                    for (int vert = 0; vert < size; vert++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = right - j;
                        bool upward = ((right + 1) & 2) == 0;
                        int y = upward ? size - 1 - vert : vert;
                        if (!isFunction[x, y] && i < data.Length * 8)
                        {
                            modules[x, y] = Bit(data[i >> 3], 7 - (i & 7));
                            i++;
                        }
                    }
                }
            }

            public void ApplyMask(int mask)
            {
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool invert = mask switch
                    {
                        0 => (x + y) % 2 == 0,
                        1 => y % 2 == 0,
                        2 => x % 3 == 0,
                        3 => (x + y) % 3 == 0,
                        4 => (x / 3 + y / 2) % 2 == 0,
                        5 => x * y % 2 + x * y % 3 == 0,
                        6 => (x * y % 2 + x * y % 3) % 2 == 0,
                        _ => ((x + y) % 2 + x * y % 3) % 2 == 0,
                    };
                    if (invert && !isFunction[x, y]) modules[x, y] = !modules[x, y];
                }
            }

            public int Penalty()
            {
                const int N1 = 3, N2 = 3, N3 = 40, N4 = 10;
                int result = 0;
                var hist = new int[7];

                for (int pass = 0; pass < 2; pass++)
                for (int a = 0; a < size; a++)
                {
                    bool runColor = false;
                    int run = 0;
                    Array.Clear(hist, 0, 7);
                    for (int b = 0; b < size; b++)
                    {
                        bool c = pass == 0 ? modules[b, a] : modules[a, b];
                        if (c == runColor)
                        {
                            run++;
                            if (run == 5) result += N1;
                            else if (run > 5) result++;
                        }
                        else
                        {
                            AddHistory(run, hist);
                            if (!runColor) result += CountPatterns(hist) * N3;
                            runColor = c;
                            run = 1;
                        }
                    }
                    if (runColor) { AddHistory(run, hist); run = 0; }
                    run += size;
                    AddHistory(run, hist);
                    result += CountPatterns(hist) * N3;
                }

                for (int y = 0; y < size - 1; y++)
                for (int x = 0; x < size - 1; x++)
                {
                    bool c = modules[x, y];
                    if (c == modules[x + 1, y] && c == modules[x, y + 1] && c == modules[x + 1, y + 1]) result += N2;
                }

                int dark = 0;
                foreach (bool c in modules) if (c) dark++;
                int total = size * size;
                int k = (Math.Abs(dark * 20 - total * 10) + total - 1) / total - 1;
                result += k * N4;
                return result;
            }

            void AddHistory(int run, int[] hist)
            {
                if (hist[0] == 0) run += size;
                Array.Copy(hist, 0, hist, 1, 6);
                hist[0] = run;
            }

            static int CountPatterns(int[] h)
            {
                int n = h[1];
                bool core = n > 0 && h[2] == n && h[3] == n * 3 && h[4] == n && h[5] == n;
                return (core && h[0] >= n * 4 && h[6] >= n ? 1 : 0) + (core && h[6] >= n * 4 && h[0] >= n ? 1 : 0);
            }
        }
    }
}
