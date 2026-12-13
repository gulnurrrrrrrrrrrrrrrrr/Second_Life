using System.IO;
using UnityEngine;

namespace SecondLife.EditorTools
{
    /// <summary>
    /// Tiny pixel canvas used by the builder to draw placeholder art (backgrounds, doors, UI bits)
    /// and to derive "_Broken" sprites from "_Restored" ones. (0,0) is the bottom-left pixel.
    /// </summary>
    internal class PixelArt
    {
        public readonly int W, H;
        public readonly Color32[] P;

        public PixelArt(int w, int h)
        {
            W = w; H = h;
            P = new Color32[w * h];
        }

        public PixelArt(Texture2D tex)
        {
            W = tex.width; H = tex.height;
            P = tex.GetPixels32();
        }

        public static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

        public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        public Color32 Get(int x, int y) => P[y * W + x];
        public void Set(int x, int y, Color32 c) { if (In(x, y)) P[y * W + x] = c; }

        public void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++)
                    Set(i, j, c);
        }

        public void Outline(int x, int y, int w, int h, Color32 c)
        {
            Rect(x, y, w, 1, c); Rect(x, y + h - 1, w, 1, c);
            Rect(x, y, 1, h, c); Rect(x + w - 1, y, 1, h, c);
        }

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            t.SetPixels32(P);
            t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }

        public static PixelArt Load(string path)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(File.ReadAllBytes(path));
            var art = new PixelArt(t);
            Object.DestroyImmediate(t);
            return art;
        }

        public static Color32 Scale(Color32 c, float k) =>
            new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);

        public static Color32 Lerp(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, t);

        /// <summary>Stable string hash (string.GetHashCode differs between runtimes).</summary>
        public static int Hash(string s)
        {
            unchecked
            {
                int h = 23;
                foreach (char ch in s) h = h * 31 + ch;
                return h;
            }
        }
    }
}
