using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// A small white sign, drawn from a path the first time it is asked for. The path is one of an SVG on a field of 24 by 24, with only M, L, C
    /// and Z in it. Where two shapes lie over each other there is a hole.
    /// </summary>
    sealed class Glyph
    {
        const int Size = 96,
            Fine = 5, // lines through every dot
            Bends = 10; // straight pieces in a curve
        const float Field = 24;
        readonly string path;
        Sprite sprite;

        public Glyph(string path) => this.path = path;

        public Sprite Sprite => sprite != null ? sprite : sprite = Draw();

        static List<List<Vector2>> Shapes(string path)
        {
            var shapes = new List<List<Vector2>>();
            var numbers = new List<float>();
            char what = ' ';
            foreach (string word in path.Split(' '))
            {
                string number = word;
                if (char.IsLetter(word[0]))
                {
                    what = word[0];
                    number = word.Substring(1);
                    if (what == 'M')
                        shapes.Add(new List<Vector2>());
                }
                if (number == "")
                    continue;
                numbers.Add(float.Parse(number, CultureInfo.InvariantCulture));
                if (numbers.Count < (what == 'C' ? 6 : 2))
                    continue;
                var shape = shapes[shapes.Count - 1];
                if (what == 'C')
                {
                    Vector2 a = shape[shape.Count - 1],
                        b = new Vector2(numbers[0], numbers[1]),
                        c = new Vector2(numbers[2], numbers[3]),
                        d = new Vector2(numbers[4], numbers[5]);
                    for (int i = 1; i <= Bends; i++)
                    {
                        float t = i / (float)Bends,
                            u = 1 - t;
                        shape.Add(u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d);
                    }
                }
                else
                    shape.Add(new Vector2(numbers[0], numbers[1]));
                numbers.Clear();
            }
            return shapes;
        }

        Sprite Draw()
        {
            var shapes = Shapes(path);
            var cover = new float[Size * Size];
            var crossings = new List<float>();
            for (int line = 0; line < Size * Fine; line++)
            {
                float y = (line + 0.5f) / Fine * Field / Size;
                crossings.Clear();
                foreach (var shape in shapes)
                    for (int i = 0; i < shape.Count; i++)
                    {
                        Vector2 a = shape[i],
                            b = shape[(i + 1) % shape.Count];
                        if (a.y <= y != b.y <= y)
                            crossings.Add((a.x + (y - a.y) / (b.y - a.y) * (b.x - a.x)) * Size / Field);
                    }
                crossings.Sort();
                int row = (Size - 1 - line / Fine) * Size;
                for (int i = 0; i + 1 < crossings.Count; i += 2)
                for (int x = Math.Max(0, (int)crossings[i]); x < Size && x < crossings[i + 1]; x++)
                    cover[row + x] += (Mathf.Min(x + 1, crossings[i + 1]) - Mathf.Max(x, crossings[i])) / Fine;
            }
            var dots = new Color32[Size * Size];
            for (int i = 0; i < dots.Length; i++)
                dots[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(cover[i])));
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            t.SetPixels32(dots);
            t.Apply(true, true);
            var s = Sprite.Create(t, new Rect(0, 0, Size, Size), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }
    }
}
