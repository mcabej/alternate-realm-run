using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// How far an old floor has sunk, as a picture: 0 is high and 1 is low. It never changes, so it is worked out once and not for every dot on
    /// the screen, and the water on it has the same shape on every phone.
    /// </summary>
    static class SunkenFloor
    {
        const int Wide = 96,
            Long = 184;
        static readonly Vector2 chosen = new Vector2(49.7f, 48.8f); // of a few hundred spots, the one with a wide puddle right where he waits

        /// <summary>area: which part of the floor, in metres from where he waits.</summary>
        public static Texture2D Picture(Rect area)
        {
            var dots = new byte[Wide * Long];
            for (int y = 0; y < Long; y++)
            for (int x = 0; x < Wide; x++)
            {
                var at = area.min + Vector2.Scale(area.size, new Vector2((x + 0.5f) / Wide, (y + 0.5f) / Long));
                dots[y * Wide + x] = (byte)Mathf.RoundToInt(Mathf.Clamp01(Low(at, area.yMax)) * 255);
            }
            var picture = new Texture2D(Wide, Long, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp };
            picture.SetPixelData(dots, 0);
            picture.Apply(false, true);
            return picture;
        }

        static float Low(Vector2 at, float gate)
        {
            float stood = Mathf.Exp(-at.x * at.x * 0.16f - (at.y + 0.3f) * (at.y + 0.3f) * 0.13f), // it has sunk most where everybody stands
                built = Mathf.SmoothStep(0, 1, 1 - (gate - at.y) / 4); // and least under the gate
            return Waves(new Vector2(at.x * 0.62f, at.y * 0.80f) + chosen) + 0.10f * stood - 0.05f * built;
        }

        // Four sizes of them on top of each other, each turned a little, so no squares show
        static float Waves(Vector2 p)
        {
            float sum = 0,
                high = 0.5f;
            for (int i = 0; i < 4; i++)
            {
                sum += high * Noise(p);
                p = new Vector2(p.x * 1.6f - p.y * 1.2f + 3.7f, p.x * 1.2f + p.y * 1.6f + 3.7f);
                high /= 2;
            }
            return sum;
        }

        static float Noise(Vector2 p)
        {
            int x = Mathf.FloorToInt(p.x),
                y = Mathf.FloorToInt(p.y);
            float u = Mathf.SmoothStep(0, 1, p.x - x),
                v = Mathf.SmoothStep(0, 1, p.y - y);
            return Mathf.Lerp(Mathf.Lerp(Dice(x, y), Dice(x + 1, y), u), Mathf.Lerp(Dice(x, y + 1), Dice(x + 1, y + 1), u), v);
        }

        // Always the same number between 0 and 1 for these two
        static float Dice(int x, int y) => (float)GateRoom.Drift(1, x * 127.1 + y * 311.7);
    }
}
