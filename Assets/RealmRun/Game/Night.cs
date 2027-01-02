using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// Lights a run the way its realm asks, and by how the fight goes. The menu keeps the plain light. Night.cginc does the lighting.
    /// </summary>
    public static class Night
    {
        const float AuraReach = 3.2f,
            Pierce = 0.7f;
        const float Sight = 1.66f,
            From = 1.26f,
            To = 2.97f,
            Dark = 0.79f; // see _NightSight in Night.cginc. In seconds ahead of him, so a faster gate gives as much warning. Dark: how thick it is, for every second of it

        static int Id(string name) => Shader.PropertyToID("_Night" + name);

        static readonly int lit = Id(""),
            fill = Id("Fill"),
            moon = Id("Moon"),
            fire = Id("Fire"),
            ember = Id("Ember"),
            glow = Id("Glow"),
            mist = Id("Mist"),
            rift = Id("Rift"),
            wet = Id("Wet"),
            hero = Id("Hero"),
            aura = Id("Aura"),
            sight = Id("Sight"),
            pierce = Id("Pierce"),
            count = Id("Lamps"),
            lampAt = Id("LampAt"),
            lampColor = Id("LampColor");

        static Lighting now; // what the run is lit in, or nothing by plain light

        /// <summary>Anything but the plain light.</summary>
        internal static bool On => now != null;

        /// <summary>Lights this run's hall, or puts the plain light back when there is no run. defeat: how it ended, if he lies on the floor.</summary>
        public static void Falls(Run run, float dt, Defeat defeat)
        {
            var night = run?.Realm.Light(run.Tier);
            lamps.Clear();
            if (night != now)
            {
                now = night;
                Shader.SetGlobalFloat(lit, night == null ? 0 : 1);
            }
            if (night == null)
            {
                was = null;
                return;
            }

            // How the fight goes shows in the hall: the torches sink when the king steps up, gutter when he is hurt, and blaze when the king is down.
            // When you fall they all but go out, and if you never got this far they blaze as well
            if (run != was)
            {
                was = run;
                lives = run.Health.Lives;
                burn = 1;
                wrath = hurt = drunk = 0;
                sinceFlash = 9;
            }
            if (run.Health.Lives < lives)
                hurt = 1;
            lives = run.Health.Lives;
            hurt = Mathf.Max(0, hurt - dt / 0.9f);
            sinceFlash += dt;
            z = (float)run.You.D;
            float pace = (float)run.Gate.Speed;
            seen = Sight * pace;
            bool king = run.Fight?.Boss != null,
                stands = king && !run.Fight.Boss.Dead;
            float want =
                run.Mode == Mode.Win || king && !stands ? 1.6f
                : king ? 0.45f - 0.07f * run.Fight.Boss.Stage
                : run.Fight != null ? 0.75f
                : 1;
            if (defeat != null)
                want = defeat.Record ? 1.6f : 0.25f;
            burn = Mathf.Lerp(burn, want, 1 - Mathf.Exp(-dt * 2.6f));
            wrath = Mathf.Lerp(wrath, stands && run.Fight.Boss.LastStage ? 1 : 0, 1 - Mathf.Exp(-dt * 2));
            bool drinks = run.Fight?.Attack is { Parried: false } a && !a.Now.Kind.CanParry; // a blow you cannot parry, and it takes the light out of the hall until it lands
            drunk = Mathf.Lerp(drunk, drinks ? 1 : 0, 1 - Mathf.Exp(-dt * (drinks ? 7 : 16)));
            burns = burn * (1 - 0.65f * hurt * hurt) * (1 - 0.6f * drunk);
            float dusk = Mathf.Lerp(0.72f, 1, Mathf.InverseLerp(0.4f, 1, burn)) * (1 - 0.3f * drunk);

            Shader.SetGlobalVector(hero, new Vector4((float)run.You.X, (float)run.You.Y + 0.3f, z, 0));
            Shader.SetGlobalVector(sight, new Vector4(seen, Dark / pace, From * pace, Mathf.Min(To * pace, (float)Look.ViewDistance - 4)));
            Shader.SetGlobalFloat(pierce, Pierce); // vectors, so no colour space gets at them
            Shader.SetGlobalVector(fill, ToUnity.Color(night.Fill) * dusk);
            Shader.SetGlobalVector(moon, ToUnity.Color(night.Moon) * dusk);
            Shader.SetGlobalVector(fire, With(ToUnity.Color(night.Fire) * burns, night.Torchlight));
            Shader.SetGlobalVector(ember, ToUnity.Color(night.Ember) * burns);
            Shader.SetGlobalVector(glow, Color.Lerp(ToUnity.Color(night.Glow) * dusk, ToUnity.Color(night.Wrath), wrath));
            Shader.SetGlobalVector(mist, ToUnity.Color(night.Mist));
            Shader.SetGlobalVector(rift, With(ToUnity.Color(night.Rift), night.Abyss));
            Shader.SetGlobalFloat(wet, night.Wet);
            Shader.SetGlobalVector(aura, With(ToUnity.Color(night.Aura), AuraReach));
        }

        static Run was;
        static int lives;
        static float burn,
            burns,
            wrath,
            hurt,
            drunk,
            z,
            seen,
            sinceFlash,
            lastFlash;

        /// <summary>What a flame is drawn in, and the air round it.</summary>
        internal static Vector4 Flame => ToUnity.Color(now.Flame);
        internal static Vector4 Air => With(ToUnity.Color(now.Air), 1);

        /// <summary>How much light there is in the hall while a black blade drinks it, from 0 to 1.</summary>
        internal static float Left => 1 - 0.7f * drunk;

        static Vector4 With(Color c, float reach) => new Vector4(c.r, c.g, c.b, reach);

        /// <summary>How high a torch this far down the hall burns. It is out until he comes near, and flares as it catches.</summary>
        public static float Burns(float at)
        {
            float k = Mathf.Clamp01((seen - (at - z)) / 5);
            k = k * k * (3 - 2 * k);
            return burns * k * (1 + 2.6f * k * (1 - k));
        }

        // ---------- What flares up ----------
        const int Most = 5; // NIGHT_LAMPS in Night.cginc. A phone pays for every one of them on every spot of the floor

        struct Light
        {
            public Vector4 At,
                Color;
            public float Counts;
        }

        static readonly List<Light> lamps = new List<Light>();
        static readonly Vector4[] ats = new Vector4[Most],
            colors = new Vector4[Most];

        /// <summary>A light for this one frame. across: it runs from wall to wall.</summary>
        public static void Lamp(Vector3 at, float reach, Color color, float strength, bool across = false)
        {
            if (!On || strength <= 0.01f || at.z - z > seen + 16)
                return;
            lamps.Add(
                new Light
                {
                    At = new Vector4(at.x, at.y, at.z, reach),
                    Color = With(color * strength, across ? 1 : 0),
                    Counts = strength * reach / (6 + Mathf.Abs(at.z - z)),
                }
            );
        }

        /// <summary>Two blades meet. It lights the hall round it, never the whole screen, and when they come quickly one after another each is dimmer, so nothing strobes.</summary>
        public static void Flash(Vector3 at, bool clean, Color color, float age)
        {
            if (age < lastFlash || sinceFlash > 1)
            {
                dim = sinceFlash < 0.4f ? 0.4f : 1;
                sinceFlash = 0;
            }
            lastFlash = age;
            Lamp(at, clean ? 9.5f : 7, color, (clean ? 2.0f : 1.3f) * dim * (1 - age) * (1 - age));
        }

        static float dim = 1;

        /// <summary>Hands the brightest of them to the shaders, once all of a frame is in.</summary>
        internal static void Shine()
        {
            if (!On)
                return;
            lamps.Sort((a, b) => b.Counts.CompareTo(a.Counts));
            int n = Mathf.Min(Most, lamps.Count);
            for (int i = 0; i < n; i++)
            {
                ats[i] = lamps[i].At;
                colors[i] = lamps[i].Color;
            }
            Shader.SetGlobalFloat(count, n);
            Shader.SetGlobalVectorArray(lampAt, ats);
            Shader.SetGlobalVectorArray(lampColor, colors);
        }
    }
}
