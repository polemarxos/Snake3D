using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Snake3D
{
    /// <summary>
    /// Small animated-GIF writer: fixed 252-colour palette (6 red x 7 green x 6 blue) with ordered dithering and
    /// standard LZW compression. Good enough for short low-res replays and fast on a phone.
    /// </summary>
    public class GifWriter
    {
        readonly MemoryStream ms = new MemoryStream();
        readonly int w, h, delayCs;
        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        byte[] idx;

        public GifWriter(int width, int height, int delayCentis)
        {
            w = width; h = height; delayCs = delayCentis;
            idx = new byte[w * h];
            WriteStr("GIF89a");
            WriteShort(w); WriteShort(h);
            ms.WriteByte(0xF7); ms.WriteByte(0); ms.WriteByte(0); // global table, 256 entries
            for (int i = 0; i < 256; i++)
            {
                if (i < 252) { int r = i / 42, g = (i / 6) % 7, b = i % 6; ms.WriteByte((byte)(r * 51)); ms.WriteByte((byte)(g * 255 / 6)); ms.WriteByte((byte)(b * 51)); }
                else { byte v = (byte)((i - 252) * 85); ms.WriteByte(v); ms.WriteByte(v); ms.WriteByte(v); }
            }
            // loop forever
            ms.WriteByte(0x21); ms.WriteByte(0xFF); ms.WriteByte(11); WriteStr("NETSCAPE2.0"); ms.WriteByte(3); ms.WriteByte(1); WriteShort(0); ms.WriteByte(0);
        }

        /// <summary>Adds a frame. Pixels come bottom row first (as from Texture2D.GetPixels32).</summary>
        public void AddFrame(Color32[] px)
        {
            for (int y = 0; y < h; y++)
            {
                int src = (h - 1 - y) * w, dst = y * w;
                for (int x = 0; x < w; x++)
                {
                    var c = px[src + x];
                    float d = (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f - 0.5f;
                    int r = Mathf.Clamp(Mathf.RoundToInt(c.r / 51f + d), 0, 5);
                    int g = Mathf.Clamp(Mathf.RoundToInt(c.g / 42.5f + d), 0, 6);
                    int b = Mathf.Clamp(Mathf.RoundToInt(c.b / 51f + d), 0, 5);
                    idx[dst + x] = (byte)(r * 42 + g * 6 + b);
                }
            }
            ms.WriteByte(0x21); ms.WriteByte(0xF9); ms.WriteByte(4); ms.WriteByte(0); WriteShort(delayCs); ms.WriteByte(0); ms.WriteByte(0);
            ms.WriteByte(0x2C); WriteShort(0); WriteShort(0); WriteShort(w); WriteShort(h); ms.WriteByte(0);
            Lzw(idx);
        }

        public byte[] Finish()
        {
            ms.WriteByte(0x3B);
            return ms.ToArray();
        }

        void WriteStr(string s) { foreach (char c in s) ms.WriteByte((byte)c); }
        void WriteShort(int v) { ms.WriteByte((byte)(v & 255)); ms.WriteByte((byte)((v >> 8) & 255)); }

        // ---- LZW (min code size 8) ----
        readonly List<byte> block = new List<byte>(255);
        int bitBuf, bitCount;

        void Lzw(byte[] data)
        {
            const int minSize = 8, clear = 256, eoi = 257;
            ms.WriteByte(minSize);
            var dict = new Dictionary<int, int>(4096);
            int codeSize = minSize + 1, next = 258;
            bitBuf = 0; bitCount = 0; block.Clear();
            Emit(clear, codeSize);
            int prefix = data[0];
            for (int i = 1; i < data.Length; i++)
            {
                int c = data[i], key = (prefix << 8) | c;
                if (dict.TryGetValue(key, out int code)) { prefix = code; continue; }
                Emit(prefix, codeSize);
                if (next < 4096)
                {
                    dict[key] = next++;
                    if (next > (1 << codeSize) && codeSize < 12) codeSize++;
                }
                else { Emit(clear, codeSize); dict.Clear(); codeSize = minSize + 1; next = 258; }
                prefix = c;
            }
            Emit(prefix, codeSize);
            Emit(eoi, codeSize);
            if (bitCount > 0) Push((byte)(bitBuf & 255));
            FlushBlock();
            ms.WriteByte(0);
        }

        void Emit(int code, int size)
        {
            bitBuf |= code << bitCount; bitCount += size;
            while (bitCount >= 8) { Push((byte)(bitBuf & 255)); bitBuf >>= 8; bitCount -= 8; }
        }

        void Push(byte b) { block.Add(b); if (block.Count == 255) FlushBlock(); }
        void FlushBlock()
        {
            if (block.Count == 0) return;
            ms.WriteByte((byte)block.Count);
            foreach (var b in block) ms.WriteByte(b);
            block.Clear();
        }
    }
}
