using System;
using System.Collections.Generic;
using UnityEngine;

namespace FirstResponse
{
    // Draw the already-shaped presentation glyphs directly. This keeps IMGUI's
    // text engine from changing joins or glyph ordering in visual Arabic text.
    public sealed class ArabicGlyphRenderer
    {
        [Serializable]
        sealed class Glyph
        {
            public int code, x, y, w, h, left, top;
            public float advance;
        }

        [Serializable]
        sealed class AtlasData
        {
            public int size;
            public Glyph[] glyphs;
        }

        readonly Texture2D texture;
        readonly Dictionary<char, Glyph> glyphs = new();
        readonly float rasterSize;

        public ArabicGlyphRenderer()
        {
            var data = JsonUtility.FromJson<AtlasData>(Resources.Load<TextAsset>("ArabicGlyphMetrics").text);
            rasterSize = data.size;
            foreach (var glyph in data.glyphs) glyphs.Add((char)glyph.code, glyph);
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "Arabic interface glyphs", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.LoadImage(Resources.Load<TextAsset>("ArabicGlyphs").bytes, true);
        }

        Glyph Lookup(char character) => glyphs.TryGetValue(character, out var glyph) ? glyph : glyphs['?'];

        static bool Mark(char character) => (character >= '\u064b' && character <= '\u065f') ||
            (character >= '\ufe70' && character <= '\ufe7f');

        public float Measure(string text, int size)
        {
            float width = 0;
            foreach (char character in text) if (!Mark(character)) width += Lookup(character).advance;
            return width * size / rasterSize;
        }

        public void Draw(Rect rect, string visual, int size, Color color, bool center, bool middle)
        {
            if (Event.current.type != EventType.Repaint) return;
            float scale = size / rasterSize;
            float height = size * 1.59f;
            string[] lines = visual.Split('\n');
            float baseline = rect.y + size + (middle ? Mathf.Max(0, (rect.height - height * lines.Length) * .5f) : 0);
            Color previous = GUI.color;
            GUI.color = color;
            foreach (string line in lines)
            {
                if (baseline - size >= rect.yMax) break;
                float width = Measure(line, size);
                float x = center ? rect.center.x - width * .5f : rect.xMax - width;
                float preceding = 0;
                foreach (char character in line)
                {
                    Glyph glyph = Lookup(character);
                    bool mark = Mark(character);
                    if (glyph.w != 0 && glyph.h != 0)
                    {
                        float left = mark ? x - (preceding + glyph.w * scale) * .5f : x + glyph.left * scale;
                        var destination = new Rect(left, baseline + glyph.top * scale, glyph.w * scale, glyph.h * scale);
                        var uv = new Rect(glyph.x / (float)texture.width, 1 - (glyph.y + glyph.h) / (float)texture.height,
                            glyph.w / (float)texture.width, glyph.h / (float)texture.height);
                        GUI.DrawTextureWithTexCoords(destination, texture, uv, true);
                    }
                    if (mark) continue;
                    preceding = glyph.advance * scale;
                    x += preceding;
                }
                baseline += height;
            }
            GUI.color = previous;
        }
    }
}
