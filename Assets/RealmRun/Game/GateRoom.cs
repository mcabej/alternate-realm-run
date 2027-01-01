using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// The menu itself: he waits in front of the gate you picked, with the weapon you picked. The gate burns in its rank's colour and has
    /// its letter in it, and one that is still closed is dark. It is built from the game's own parts, and whoever draws the hall draws them.
    /// </summary>
    public sealed class GateRoom : IDisposable
    {
        static readonly int[] ranks = { 0x7fc4ff, 0x35e0b4, 0x4d8bff, 0xa866ff, 0xff4a3c, 0xffb52e, 0xff5ad0 };
        /// <summary>The colour of a gate, from ice for D to blood for S.</summary>
        public static Color ColorOf(int gate) => ShapeDrawer.ToColor(ranks[Mathf.Clamp(gate, 0, ranks.Length - 1)]);

        const double Gate = 10.5, Turned = 0.24; const float Through = 0.86f; // metres behind him, how far he is turned, and seconds to go in
        public readonly Pen Pen = new Pen(); public readonly List<Figure> Cast = new List<Figure>();
        readonly Figure hero = new Figure { Role = Role.Hero, Away = true }; double time, step, landed = 9, flare = 1; float going = -1, dark, swing; int gate = -1, weapon = -1; Action then; readonly GameObject whirl; readonly Material water; static readonly int color = Shader.PropertyToID("_Color"), flares = Shader.PropertyToID("_Flare"), rank = Shader.PropertyToID("_Rank"), closed = Shader.PropertyToID("_Shut");

        public GateRoom(Transform parent)
        {
            whirl = GameObject.CreatePrimitive(PrimitiveType.Quad); whirl.name = "Whirl"; UnityEngine.Object.Destroy(whirl.GetComponent<Collider>()); whirl.transform.SetParent(parent, false); whirl.transform.localPosition = new Vector3(0, 3.1f, (float)Gate - 0.82f); whirl.transform.localScale = Vector3.one * 5.3f;
            water = new Material(Resources.Load<Shader>("Whirl")) { mainTexture = Resources.Load<Texture2D>("Textures/Ranks") }; var r = whirl.GetComponent<MeshRenderer>(); r.sharedMaterial = water; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; Show(false);
        }
        public void Dispose() => UnityEngine.Object.Destroy(water);
        /// <summary>Whether he is there at all.</summary>
        public void Show(bool on) { if (whirl.activeSelf != on) whirl.SetActive(on); }

        /// <summary>The colour everything is lit in right now. It flows from one gate's to the next.</summary>
        public Color Light { get; private set; } = Color.white;
        /// <summary>From 0 to 1 while he goes in.</summary>
        public float Going => Mathf.Clamp01(going / Through);

        /// <summary>He runs into the gate with the camera after him, and then this happens.</summary>
        public void Enter(Action then) { if (going >= 0) return; going = 0; this.then = then; }

        /// <summary>shut: this gate is not open yet. seen: nothing covers him, so he can show what you gave him.</summary>
        public void Draw(int held, int shown, bool shut, bool seen, float dt)
        {
            time += dt; step = dt; if (going >= 0 && (going += dt) >= Through) { going = -1; var now = then; then = null; now(); return; }
            var to = ColorOf(shown); if (shut) to = Color.Lerp(to, new Color(0.45f, 0.5f, 0.65f), 0.4f) * 0.42f; if (gate < 0) Light = to; if (gate != shown) { if (gate >= 0) swing = Mathf.Sign(shown - gate); gate = shown; flare = 0; } if (seen && weapon != held) { landed = weapon < 0 ? 9 : -Falls; weapon = held; }
            dark = Mathf.MoveTowards(dark, shut ? 1 : 0, dt * 4); swing *= Mathf.Exp(-dt * 6);
            Light = Color.Lerp(Light, to, 1 - Mathf.Exp(-dt * 7)); flare = Math.Min(1, flare + dt / 0.7); landed += dt;
            Show(true); water.SetColor(color, Light); water.SetFloat(flares, (float)((1 - flare) * (1 - flare)) * (shut ? 0.3f : 1) + Going * 0.8f); water.SetFloat(rank, gate); water.SetFloat(closed, dark); Pen.Clear(); Room(); Broken(); Stand();
        }

        static int Hex(Color c) => Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255) << 16 | Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255) << 8 | Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255);
        static double Drift(int n, double k) { double s = Math.Sin(n * k) * 43758.5453; return s - Math.Floor(s); }

        void Room()
        {
            int light = Hex(Light); double pulse = 1 + 0.08 * Math.Sin(time * 2.1) + (1 - flare) * 0.9; const double wide = Look.Room;
            Pen.Put(Part.Ground, 0, -1.5, -8, wide * 2, 3, 40);
            for (int side = -1; side < 2; side += 2)
            {
                double x = side * wide, turn = side > 0 ? 0 : Math.PI;
                for (int n = -1; n < 4; n++)
                {
                    double z = -n * 5; Pen.Put(Part.Wall, x, 0, z, 1, 1, 1, 0, turn); Pen.Put(Part.Cornice, x, 0, z, 1, 1, 1, 0, turn); Pen.Put(Part.Skirting, x, 0, z, 1, 1, 1, 0, turn); Pen.Put(Part.Pillar, x, 0, z - 2.5, 1, 1, 1, 0, turn);
                    double flick = 1 + Math.Sin(time * 13 + n * 2.1 + side) * 0.1 + Math.Sin(time * 21 + n) * 0.06; Pen.Put(Part.Torch, x - side * 0.18, 3.3, z - 2.5, 1, 1, 1, 0, turn); Pen.Put(Part.Flame, x - side * 0.498, 3.74, z - 2.5, 1.05, flick * 1.1, 1.05, 0, time * 2 + n, 0, 0xffffff, 1);
                }
                Pen.Put(Part.Statue, side * 3.0, 0, -Gate + 1.9, 1.05, 1.05, 1.05, 0, side * -0.35);
                Pen.Put(Part.Crystals, side * 2.15, 0, -Gate + 2.5, 1.1, 1.1, 1.1, 0, side * 0.8, 0, light, 0.8); Pen.Put(Part.Crystals, side * 3.9, 0, -Gate + 3.2, 0.8, 0.8, 0.8, 0, side * 2, 0, light, 0.8);
            }
            Pen.Put(Part.Portal, 0, 0, -Gate, 1, 1, 1);
            Pen.Put(Part.Sigil, 0, 0.03, -0.2, 4.6, 4.6, 1, -Math.PI / 2, 0, 0, light, 1.1 * pulse);
            for (int n = 0; n < 34; n++) // sparks that drift out of the gate
            {
                double life = (time * (0.10 + 0.10 * Drift(n, 3.1)) + Drift(n, 7.7)) % 1, a = Drift(n, 1.3) * 6.28 + time * 0.2, far = 0.4 + life * 2.6, size = (0.05 + 0.07 * Drift(n, 5.9)) * Math.Sin(life * Math.PI);
                Pen.Put(Part.Puff, Math.Sin(a) * far, 0.6 + Drift(n, 9.2) * 3.4 + life * 1.1, -Gate + 0.6 + life * (Gate + 1.6), size * 2.2, size * 2.2, 1, 0, 0, 0, light, 1);
            }
        }

        // ---------- His weapon, next to him: a blade or a hammer stands in the floor, the hook hangs on its chain ----------
        const double Falls = 0.26, Pulls = 0.29, Back = -0.78, Top = 6.2, Hangs = 1.27; // seconds a new one falls, when on his way in he has hold of it, the spot where it is, how high the chain comes from and how high the hook is
        double Side => OnChain ? 0.69 : 0.66;
        bool OnChain => (Weapon)weapon == Weapon.Hook;
        Part InHand => (Weapon)weapon == Weapon.Hammer ? Part.Hammer : OnChain ? Part.Hook : Part.Sword;

        // Where its grip is and which way it points from there. lean: how far from straight down
        (Vec grip, Vec way, double lean, double turn) Waits()
        {
            double left = Maths.Clamp(-landed / Falls, 0, 1), since = Math.Max(0, landed), high = left * (2 - left) * 4.2, turn = (Weapon)weapon == Weapon.Hammer ? 0.5 : Math.PI / 2, lean;
            if (OnChain) { lean = Math.Sin(time * 1.25) * 0.014 + Math.Sin(since * 3.1) * Math.Exp(-since * 1.1) * 0.05; double n = Top - Hangs - high + Math.Sin(since * 17) * Math.Exp(-since * 6) * 0.16; var down = new Vec(Math.Sin(lean), -Math.Cos(lean), 0); return (new Vec(Side, Top, Back) + down * n, down, lean, turn); } // it swings from the top, and the chain gives when it is taut
            bool heavy = (Weapon)weapon == Weapon.Hammer; lean = (heavy ? 0.05 : 0.11) + Math.Sin(since * 46) * Math.Exp(-since * 9) * (landed > 0 ? heavy ? 0.04 : 0.09 : 0); // it hits the stone and shivers
            var way = new Vec(Math.Sin(lean) * Math.Sin(turn), -Math.Cos(lean), Math.Sin(lean) * Math.Cos(turn)); return (new Vec(Side, high, Back) + way * (heavy ? -1.30 : -1.20), way, lean, turn);
        }

        void Chain(Vec from, double up) // from the hook to somewhere over the picture, all of it this much higher
        {
            var way = (new Vec(Side, Top, Back) - from).Normal; const double link = 0.5; for (double n = link / 2; from.Y + n < Top; n += link) { var at = from + way * n; Pen.Put(Part.Chain, at.X, at.Y + up, at.Z, 0.75, 0.75, link, -Math.Asin(way.Y), Math.Atan2(way.X, way.Z), 0, Hex(Light)); }
        }

        void Broken() // the stone gave where it came down, and it stays like that when he has pulled it out
        {
            if (OnChain || landed < 0) return; bool heavy = (Weapon)weapon == Weapon.Hammer; double up = Smooth(landed / 0.07); int n = heavy ? 13 : 8; var (grip, way, _, _) = Waits(); var hit = grip + way * (grip.Y / -way.Y);
            for (int i = 0; i < n; i++)
            {
                double a = (i + 0.5 * Drift(i, 3.3)) * Math.PI * 2 / n, far = heavy ? 0.27 + 0.10 * Drift(i, 5.1) : 0.055 + 0.055 * Drift(i, 5.1), s = (heavy ? 0.12 : 0.065) * (0.6 + 0.8 * Drift(i, 7.9)) * up;
                Pen.Put(Part.Ground, hit.X + Math.Sin(a) * far, s * 0.05, hit.Z + Math.Cos(a) * far, s * (0.9 + 0.5 * Drift(i, 2.2)), s * 0.5, s, 0.25 + 0.45 * Drift(i, 9.4), a + (Drift(i, 6.6) - 0.5) * 0.9, (Drift(i, 4.4) - 0.5) * 0.5, i % 3 == 0 ? 0xc4c4d4 : 0xffffff);
            }
        }

        void Waiting()
        {
            var (grip, _, lean, turn) = Waits(); double size = OnChain ? Hook : 1; Pen.Put(InHand, grip.X, grip.Y, grip.Z, size, size, size, Math.PI / 2 - lean, turn); if (OnChain) { Chain(grip, 0); return; }
            if (landed < 0 || landed > 0.55) return; int light = Hex(Light); double k = landed / 0.55, wide = 1 - (1 - k) * (1 - k) * (1 - k), rest = (1 - k) * (1 - k); // a ring and dust where it hit
            Pen.Put(Part.Ring, Side, 0.04, Back, 0.4 + wide * 2.4, 0.4 + wide * 2.4, 1, -Math.PI / 2, 0, 0, light, rest * 0.16);
            for (int n = 0; n < 14; n++) { double a = n * 0.45 + Drift(n, 2.7), go = wide * (0.30 + 0.60 * Drift(n, 4.1)), s = (0.5 + 0.7 * Drift(n, 8.3)) * (0.5 + wide); Pen.Put(Part.Puff, Side + Math.Cos(a) * go, 0.08 + wide * 0.40 * Drift(n, 6.1), Back + Math.Sin(a) * go, s, s, 1, 0, 0, 0, 0xd8dcec, rest * 0.9); }
        }
        const double Hook = 1.5; // it is a small thing, so next to him it is shown this much bigger
        float Jolt => OnChain || landed < 0 || landed > 0.4 ? 0 : (float)(Math.Sin(landed * 60) * Math.Exp(-landed * 14)) * ((Weapon)weapon == Weapon.Hammer ? 0.035f : 0.014f);

        // He waits with his arms folded, the way the clip has it, and nothing is done to that. Press Run and he turns, sprints, and pulls his weapon out of the floor as he passes it
        void Stand()
        {
            const double Spin = 0.24, Off = 0.10, Push = 36, Stride = 5; // seconds to turn and until he gets going, how hard he sets off, and metres for two steps
            var f = hero; f.Who = this; f.Floor = 0; f.Beat = step; f.Cue = 0; f.HoldRight = 0; f.Right = Part.None; f.Long = 1; f.Gaze = 0.4; f.Planted = going < 0;
            if (going < 0) { f.Body = Mat.Of(0, 0, 0, 0, Math.PI + Turned, 0, 1, 1, 1); f.Move = Clip.Folded; f.At = time % Clips.LengthOf(Clip.Folded); f.Ease = 0.3; Waiting(); }
            else
            {
                double k = Smooth(going / Spin), t = Math.Max(0, going - Off), on = Push / 2 * t * t, steps = on / Stride;
                f.Body = Mat.Of(0, 0, -on, 0, Maths.Lerp(Math.PI + Turned, Math.PI * 2, k), 0, 1, 1, 1); f.Move = Clip.Run; f.At = Clips.RunAt(0.05 + Math.Max(going * 1.1, steps), Stride); f.Ease = 0.2;
                var (grip, way, _, _) = Waits(); double draw = (Weapon)weapon == Weapon.Hammer ? 0.34 : 0.22; // a heavy thing takes longer to get up
                if (going < Pulls) { Waiting(); f.HandRight = grip; f.AimRight = way; f.HoldRight = Smooth((going - 0.06) / (Pulls - 0.08)); } // his hand goes to it
                else
                {
                    f.Right = InHand; double d = Smooth((going - Pulls) / draw); Look.Carry(f, (Weapon)weapon, steps); var with = new Vec(0, 0, -(on - Push / 2 * (Pulls - Off) * (Pulls - Off))); // it comes along with him
                    if (f.HoldRight > 0) { f.HandRight = Mix(grip + with, f.HandRight, d); f.AimRight = Arc(way, f.AimRight, d); f.HoldRight = Maths.Lerp(1, f.HoldRight, d); } else { f.HandRight = grip + with; f.AimRight = way; f.HoldRight = 1 - d; }
                    if (OnChain) { f.Long = Maths.Lerp(Hook, 1, d); Chain(grip, (going - Pulls) * (going - Pulls) * 90); } else f.Long = 1; // the chain goes back up
                }
            }
            Cast.Clear(); Cast.Add(f);
        }
        static double Smooth(double k) { k = Maths.Clamp(k, 0, 1); return k * k * (3 - 2 * k); }
        static Vec Mix(Vec a, Vec b, double k) => a * (1 - k) + b * k;
        static Vec Arc(Vec a, Vec b, double k) { double all = Math.Acos(Maths.Clamp(Vec.Dot(a, b), -1, 1)), s = Math.Sin(all); return s < 1e-4 ? b : a * (Math.Sin((1 - k) * all) / s) + b * (Math.Sin(k * all) / s); } // turns evenly from one way to the other

        // Pictures from here on are in Unity's space, where the hall runs along +Z
        public static Vector3 Eye = new Vector3(0.05f, 1.75f, -4.6f), Aim = new Vector3(0, 1.2f, 0); public static float Fov = 50; // the gate over his head and the floor under his feet, clear of the name and the buttons
        /// <summary>How far down the screen the middle of the gate is, from 0 to 1.</summary>
        public const float Middle = 0.272f;
        public void See(Camera camera)
        {
            float t = (float)time, k = Going; k = k * k * k; var eye = Eye + new Vector3(Mathf.Sin(t * 0.31f) * 0.10f, Mathf.Sin(t * 0.43f) * 0.04f + Jolt, 0) + Vector3.right * (swing * 0.9f); var at = Aim; // it swings in from the side you turn to
            eye = Vector3.Lerp(eye, new Vector3(0, 3.0f, (float)Gate - 0.6f), k) + Vector3.up * (0.25f * Mathf.Sin(k * Mathf.PI)); /* behind him all the way */ at = Vector3.Lerp(at, new Vector3(0, 3.1f, (float)Gate + 4), Mathf.Clamp01(k * 3)); camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); camera.fieldOfView = Mathf.Lerp(Fov, 78, k);
        }
    }
}
