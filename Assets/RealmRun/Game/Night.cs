using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// How a gate is lit. The order of what you see first is the point of it: what can hurt you, then people, then the way ahead, and the
    /// stone last. The menu keeps the plain light. Night.cginc does the lighting.
    /// </summary>
    public sealed class Night
    {
        Color Fill,
            Moon,
            Glow,
            Mist,
            Rift,
            Aura = new Color(0.16f, 0.30f, 0.42f),
            Wrath = new Color(0.40f, 0.07f, 0.16f); // Wrath: what the far glow turns to when the king goes wild
        Color Fire = new Color(2.5f, 1.55f, 0.24f),
            Ember = new Color(1.9f, 0.86f, 0.02f); // torchlight up close, and where it runs out

        /// <summary>The flame itself: its own orange, unless the gate burns something else. And the air round it.</summary>
        public Color Flame = Color.clear,
            Air = new Color(1, 0.50f, 0.16f);

        // Each hall has the colour its gate has on the menu (GateRoom.ranks). The dark hides who is coming, and never that somebody is
        static readonly Night[] gates =
        {
            new Night // D: a cold, wet hall. Only the torches are warm
            {
                Fill = new Color(0.05f, 0.085f, 0.165f),
                Moon = new Color(0.115f, 0.19f, 0.33f),
                Glow = new Color(0.17f, 0.26f, 0.38f),
                Mist = new Color(0.022f, 0.033f, 0.072f),
                Rift = new Color(0.45f, 0.62f, 1.25f),
            },
            new Night // C: something rots down here
            {
                Fill = new Color(0.022f, 0.092f, 0.110f),
                Moon = new Color(0.045f, 0.205f, 0.225f),
                Glow = new Color(0.07f, 0.38f, 0.31f),
                Mist = new Color(0.010f, 0.046f, 0.052f),
                Rift = new Color(0.35f, 1.20f, 0.45f),
                Ember = new Color(1.75f, 0.62f, 0.10f),
            },
            new Night // B: frozen through, and even the fire is cold
            {
                Fill = new Color(0.040f, 0.060f, 0.150f),
                Moon = new Color(0.085f, 0.130f, 0.29f),
                Glow = new Color(0.10f, 0.22f, 0.58f),
                Mist = new Color(0.012f, 0.022f, 0.090f),
                Rift = new Color(0.35f, 0.95f, 1.40f),
                Fire = new Color(1.45f, 1.95f, 2.5f),
                Ember = new Color(0.42f, 0.80f, 1.55f),
                Flame = new Color(0.55f, 1.05f, 1.6f, 0.92f),
                Air = new Color(0.22f, 0.55f, 1),
            },
            new Night // A: the shadow folk's own colour
            {
                Fill = new Color(0.085f, 0.050f, 0.175f),
                Moon = new Color(0.185f, 0.115f, 0.36f),
                Glow = new Color(0.34f, 0.17f, 0.58f),
                Mist = new Color(0.042f, 0.020f, 0.090f),
                Rift = new Color(0.85f, 0.40f, 1.45f),
            },
            new Night // S: a red gate. Red is what hurts, so the stone stays grey under white fire, and only the far end and the pits are red
            {
                Fill = new Color(0.070f, 0.070f, 0.085f),
                Moon = new Color(0.165f, 0.165f, 0.20f),
                Glow = new Color(0.38f, 0.050f, 0.045f),
                Mist = new Color(0.050f, 0.010f, 0.016f),
                Rift = new Color(1.40f, 0.42f, 0.12f),
                Fire = new Color(1.9f, 1.75f, 1.5f),
                Ember = new Color(1.0f, 0.92f, 0.86f),
                Flame = new Color(1.45f, 1.35f, 1.20f, 0.92f),
                Air = new Color(0.75f, 0.68f, 0.60f),
                Wrath = new Color(0.80f, 0.17f, 0.05f),
            },
            new Night // Legendary: a dead king's gold
            {
                Fill = new Color(0.050f, 0.046f, 0.105f),
                Moon = new Color(0.115f, 0.105f, 0.20f),
                Glow = new Color(0.62f, 0.40f, 0.12f),
                Mist = new Color(0.040f, 0.027f, 0.030f),
                Rift = new Color(1.35f, 0.85f, 0.18f),
                Fire = new Color(2.8f, 2.05f, 0.95f),
                Ember = new Color(1.75f, 0.98f, 0.34f),
            },
            new Night // Mythical: nothing here is of this world
            {
                Fill = new Color(0.115f, 0.040f, 0.140f),
                Moon = new Color(0.25f, 0.085f, 0.28f),
                Glow = new Color(0.58f, 0.15f, 0.47f),
                Mist = new Color(0.060f, 0.014f, 0.075f),
                Rift = new Color(0.20f, 1.15f, 1.25f),
                Fire = new Color(0.55f, 2.2f, 2.3f),
                Ember = new Color(0.04f, 1.05f, 1.25f),
                Flame = new Color(0.50f, 1.40f, 1.45f, 0.92f),
                Air = new Color(0.16f, 0.80f, 0.85f),
            },
        };

        const float FireReach = 6.9f,
            AuraReach = 3.2f,
            Pierce = 0.7f;
        const float Sight = 1.66f,
            From = 1.26f,
            To = 2.97f,
            Dark = 0.79f; // see _NightSight in Night.cginc. In seconds ahead of him, so a faster gate gives as much warning. Dark: how thick it is, for every second of it

        static int Id(string name) => Shader.PropertyToID("_Night" + name);

        static readonly int on = Id(""),
            fill = Id("Fill"),
            moon = Id("Moon"),
            fire = Id("Fire"),
            ember = Id("Ember"),
            glow = Id("Glow"),
            mist = Id("Mist"),
            rift = Id("Rift"),
            hero = Id("Hero"),
            aura = Id("Aura"),
            sight = Id("Sight"),
            pierce = Id("Pierce"),
            count = Id("Lamps"),
            lampAt = Id("LampAt"),
            lampColor = Id("LampColor");

        /// <summary>The night that is on right now, or nothing.</summary>
        public static Night Now { get; private set; }

        /// <summary>Lights this run's hall, or puts the plain light back when there is no run.</summary>
        public static void Falls(Run run, float dt)
        {
            int gate = run == null ? -1 : Array.IndexOf(Tuning.Gates, run.Gate);
            var night = gate >= 0 && gate < gates.Length ? gates[gate] : null;
            lamps.Clear();
            if (night != Now)
            {
                Now = night;
                Shader.SetGlobalFloat(on, night == null ? 0 : 1);
            }
            if (night == null)
            {
                was = null;
                return;
            }

            // How the fight goes shows in the hall: the torches sink when the king steps up, gutter when he is hurt, and blaze when the king is down
            if (run != was)
            {
                was = run;
                lives = run.Health.Lives;
                burn = 1;
                wrath = hurt = 0;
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
            bool king = run.Fight != null && run.Fight.Boss,
                stands = king && run.Fight.Foes.Exists(f => f.Kind == FoeKind.King && !f.Dead);
            float want =
                run.Mode == Mode.Win || king && !stands ? 1.6f
                : king ? 0.45f - 0.07f * run.Fight.Stage
                : run.Fight != null ? 0.75f
                : 1;
            burn = Mathf.Lerp(burn, want, 1 - Mathf.Exp(-dt * 2.6f));
            wrath = Mathf.Lerp(wrath, stands && run.Fight.Stage > 1 ? 1 : 0, 1 - Mathf.Exp(-dt * 2));
            burns = burn * (1 - 0.65f * hurt * hurt);
            float dusk = Mathf.Lerp(0.72f, 1, Mathf.InverseLerp(0.4f, 1, burn));

            Shader.SetGlobalVector(hero, new Vector4((float)run.You.X, (float)run.You.Y + 0.3f, z, 0));
            Shader.SetGlobalVector(sight, new Vector4(seen, Dark / pace, From * pace, Mathf.Min(To * pace, (float)Look.ViewDistance - 4)));
            Shader.SetGlobalFloat(pierce, Pierce); // vectors, so no colour space gets at them
            Shader.SetGlobalVector(fill, night.Fill * dusk);
            Shader.SetGlobalVector(moon, night.Moon * dusk);
            Shader.SetGlobalVector(fire, With(night.Fire * burns, FireReach));
            Shader.SetGlobalVector(ember, night.Ember * burns);
            Shader.SetGlobalVector(glow, Color.Lerp(night.Glow * dusk, night.Wrath, wrath));
            Shader.SetGlobalVector(mist, night.Mist);
            Shader.SetGlobalVector(rift, night.Rift);
            Shader.SetGlobalVector(aura, With(night.Aura, AuraReach));
        }

        static Run was;
        static int lives;
        static float burn,
            burns,
            wrath,
            hurt,
            z,
            seen,
            sinceFlash,
            lastFlash;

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
            if (Now == null || strength <= 0.01f || at.z - z > seen + 16)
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
            if (Now == null)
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

        /// <summary>A warning on the floor. By plain light the part that is still to fill is the paler one. In the dark it has to be the dimmer one, and the full part the brightest thing on the floor.</summary>
        public static int Warns(int color) =>
            Now == null ? color
            : color == Palette.Red ? 0xff3a1e
            : color == Palette.Pale ? 0x94261c
            : color;
    }
}
