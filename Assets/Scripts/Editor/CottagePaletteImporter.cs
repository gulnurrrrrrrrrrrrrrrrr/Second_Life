using System;
using UnityEditor;
using UnityEngine;

namespace SecondLife.EditorTools
{
    // Apply the same fabric and paint palette to the finished and damaged sprites,
    // including their appearances on room cards and in repair levels.
    internal sealed class CottagePaletteImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 3;

        // Outlines in top-left image coordinates on a 480-unit-wide copy of the menu art.
        private static readonly Vector2[] MainRoof = {
            new Vector2(72, 184), new Vector2(182, 49), new Vector2(366, 73),
            new Vector2(451, 186), new Vector2(451, 204), new Vector2(300, 201),
            new Vector2(190, 68), new Vector2(88, 196), new Vector2(72, 192)
        };
        private static readonly Vector2[] DormerFace = {
            new Vector2(321, 129), new Vector2(349, 101), new Vector2(369, 128),
            new Vector2(369, 166), new Vector2(321, 165)
        };
        private static readonly Vector2[] PorchRoof = {
            new Vector2(151, 210), new Vector2(170, 187), new Vector2(243, 187),
            new Vector2(257, 208), new Vector2(256, 214), new Vector2(236, 215),
            new Vector2(227, 220), new Vector2(152, 219)
        };

        private static bool Contains(Vector2[] outline, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = outline[i], b = outline[j];
                if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        private void OnPostprocessTexture(Texture2D texture)
        {
            const string root = "Assets/Sprites/";
            if (!assetPath.StartsWith(root, StringComparison.Ordinal)) return;

            string folder = assetPath.Substring(root.Length).Split('/')[0];
            Vector3 tint;
            switch (folder)
            {
                case "Bedroom":
                case "MainMenu":
                case "Match3":
                    tint = new Vector3(0.18f, -0.18f, 0.70f);
                    break;
                case "LivingRoom":
                    tint = new Vector3(-0.18f, -0.04f, 0.65f);
                    break;
                case "Bathroom":
                    tint = new Vector3(-0.52f, 0.13f, 0.54f);
                    break;
                case "Kitchen":
                    tint = new Vector3(0.32f, 0.03f, -0.66f);
                    break;
                default:
                    return;
            }

            Color32[] pixels = texture.GetPixels32();
            bool menuHouse = assetPath == "Assets/Sprites/MainMenu/MainMenu_Background.png";
            int width = texture.width, height = texture.height;
            float artScale = 480f / width;
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 p = pixels[i];
                int redOverGreen = p.r - p.g;
                if (p.a == 0 || redOverGreen < 3 || p.r < p.b) continue;

                // Taper through peach into the original wood tones.
                float warmth = (p.g - p.b) / (float)redOverGreen;
                float blend = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.33f, 0.68f, warmth));
                Vector3 pixelTint = tint;
                if (menuHouse)
                {
                    float y = (height - 0.5f - i / width) * artScale;
                    float x = (i % width + 0.5f) * artScale;
                    if (y >= 49 && y <= 220 && (Contains(PorchRoof, x, y) ||
                        (Contains(MainRoof, x, y) && !Contains(DormerFace, x, y))))
                    {
                        pixelTint = new Vector3(0.40f, -0.36f, -1.12f);
                        blend = 1f;
                    }
                }
                if (blend == 0f) continue;
                float chroma = p.r - Mathf.Min(p.g, p.b);
                float light = 0.30f * p.r + 0.59f * p.g + 0.11f * p.b;
                pixels[i] = new Color32(Channel(p.r, light + pixelTint.x * chroma, blend),
                    Channel(p.g, light + pixelTint.y * chroma, blend),
                    Channel(p.b, light + pixelTint.z * chroma, blend), p.a);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
        }

        private static byte Channel(byte original, float target, float blend) =>
            (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(original, target, blend)), 0, 255);
    }
}
