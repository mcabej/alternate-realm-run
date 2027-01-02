using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// The menu itself: he waits in front of the gate you picked, with the weapon you picked. The gate burns in its rank's colour and has
    /// its letter in it, and one that is still closed is dark. It is built from the game's own parts, and whoever draws the hall draws them.
    /// </summary>
    public sealed partial class GateRoom : IDisposable
    {
        static readonly int[] ranks = { 0x7fc4ff, 0x35e0b4, 0x4d8bff, 0xa866ff, 0xff4a3c, 0xffb52e, 0xff5ad0 };

        /// <summary>The colour of a gate, from ice for D to blood for S.</summary>
        public static Color ColorOf(int gate) => ToUnity.Color(ranks[Mathf.Clamp(gate, 0, ranks.Length - 1)]);

        // metres behind him, how far he is turned, and seconds to go in
        const double Gate = 10.5,
            Turned = 0.24;
        const float Through = 0.86f;
        public readonly Pen Pen = new Pen();
        public readonly List<Figure> Cast = new List<Figure>();
        readonly Person hero = new Person();
        double time,
            step,
            landed = 9,
            flare = 1,
            ahead; // the way to the gate, as an angle to turn to
        float going = -1,
            dark,
            swing;
        int gate = -1,
            weapon = -1;
        Action then;
        readonly MirrorCamera mirror = new MirrorCamera();
        readonly Shine shine;
        bool wasMirrored;

        /// <summary>From the floor to the middle of his head, in metres.</summary>
        public float HeadHeight = 1.6f;

        public Bearing Bearing = Bearing.Of(Starts.Hunter.Looks);

        /// <summary>He stands in the mirror: the camera comes to him, his weapon goes up out of the way, and he can be turned round.</summary>
        public bool Mirrored;

        public readonly Turntable Turning = new Turntable();
        readonly GameObject whirl;
        readonly Material water;
        static readonly int color = Shader.PropertyToID("_Color"),
            flares = Shader.PropertyToID("_Flare"),
            rank = Shader.PropertyToID("_Rank"),
            closed = Shader.PropertyToID("_Shut"),
            blank = Shader.PropertyToID("_Blank");

        public GateRoom(Transform parent)
        {
            shine = new Shine(Pen);
            whirl = GameObject.CreatePrimitive(PrimitiveType.Quad);
            whirl.name = "Whirl";
            UnityEngine.Object.Destroy(whirl.GetComponent<Collider>());
            whirl.transform.SetParent(parent, false);
            whirl.transform.localPosition = new Vector3(0, 3.1f, (float)Gate - 0.82f);
            whirl.transform.localScale = Vector3.one * 5.3f;
            water = new Material(Resources.Load<Shader>("Whirl")) { mainTexture = Resources.Load<Texture2D>("Textures/Ranks") };
            var r = whirl.GetComponent<MeshRenderer>();
            r.sharedMaterial = water;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            Show(false);
        }

        public void Dispose() => UnityEngine.Object.Destroy(water);

        /// <summary>Whether he is there at all.</summary>
        public void Show(bool on)
        {
            if (whirl.activeSelf != on)
                whirl.SetActive(on);
        }

        /// <summary>The colour everything is lit in right now. It flows from one gate's to the next.</summary>
        public Color Light { get; private set; } = Color.white;

        /// <summary>From 0 to 1 while he goes in.</summary>
        public float Going => Mathf.Clamp01(going / Through);

        /// <summary>He runs into the gate with the camera after him, and then this happens.</summary>
        public void Enter(Action then)
        {
            if (going >= 0)
                return;
            going = 0;
            ahead = Facing < Math.PI ? 0 : Math.PI * 2; // the shorter way round
            this.then = then;
        }

        /// <summary>shut: this gate is not open yet. seen: nothing covers him, so he can show what you gave him.</summary>
        public void Draw(int held, int shown, bool shut, bool seen, float dt)
        {
            time += dt;
            step = dt;
            if (going >= 0 && (going += dt) >= Through)
            {
                going = -1;
                var now = then;
                then = null;
                now();
                return;
            }
            var to = ColorOf(shown);
            if (shut)
                to = Color.Lerp(to, new Color(0.45f, 0.5f, 0.65f), 0.4f) * 0.42f;
            if (gate < 0)
                Light = to;
            if (gate != shown)
            {
                if (gate >= 0)
                    swing = Mathf.Sign(shown - gate);
                gate = shown;
                flare = 0;
            }
            if (weapon != held && (seen || weapon < 0))
            {
                landed = weapon < 0 ? 9 : -Falls;
                weapon = held;
            }
            dark = Mathf.MoveTowards(dark, shut ? 1 : 0, dt * 4);
            swing *= Mathf.Exp(-dt * 6);
            Light = Color.Lerp(Light, to, 1 - Mathf.Exp(-dt * 7));
            flare = Math.Min(1, flare + dt / 0.7);
            landed += dt;
            Show(true);
            water.SetColor(color, Light);
            water.SetFloat(flares, (float)((1 - flare) * (1 - flare)) * (shut ? 0.3f : 1) + Going * 0.8f);
            water.SetFloat(rank, gate);
            water.SetFloat(closed, dark);
            water.SetFloat(blank, mirror.Here); // half a letter over his head says nothing
            Pen.Clear();
            Reflect(dt);
            Room();
            Broken();
            Stand();
        }

        /// <summary>The part of the screen nothing flat is in, from the bottom to the top of it, 0 to 1.</summary>
        public Vector2 Free
        {
            set => mirror.Free = value;
        }

        /// <summary>The camera glides to this, and he turns so many degrees to show it.</summary>
        public void Present(MirrorView at, float turn)
        {
            mirror.Look(at);
            Turning.Face(turn);
        }

        /// <summary>So many times as large as now, as far as it goes.</summary>
        public void Closer(float times) => mirror.Closer(times);

        /// <summary>He is different. 1: all of him.</summary>
        public void Flash(float much)
        {
            shine.Start(much);
            if (much > 0.9f)
                flare = Math.Min(flare, 0.45);
        }

        void Reflect(float dt)
        {
            if (Mirrored && !wasMirrored)
                Turning.Reset();
            if (!Mirrored && wasMirrored)
            {
                Turning.Face(0);
                landed = -Falls - 0.45; // and his weapon comes down again
            }
            wasMirrored = Mirrored;
            mirror.Move(Mirrored, HeadHeight, dt);
            Turning.Frame(dt);
            shine.Frame(dt);
        }

        // How far he is turned, in the hall's own space
        double Facing => Maths.Lerp(Math.PI + Turned, Math.PI, mirror.Here) + Mathf.DeltaAngle(0, Turning.Angle) * Math.PI / 180;

        // How high his weapon is pulled up, out of sight
        double Lifted => Mirrored ? mirror.Here * mirror.Here * Top : 0;
        bool Armed => !Mirrored || mirror.Here < 0.9f;

        internal static int Hex(Color c) =>
            Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255) << 16
            | Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255) << 8
            | Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255);

        internal static double Drift(int n, double k)
        {
            double s = Math.Sin(n * k) * 43758.5453;
            return s - Math.Floor(s);
        }

        void Room()
        {
            int light = Hex(Light);
            double pulse = 1 + 0.08 * Math.Sin(time * 2.1) + (1 - flare) * 0.9;
            const double wide = Edges.Room;
            Pen.Put(StoneParts.Ground, 0, -1.5, -8, wide * 2, 3, 40);
            for (int side = -1; side < 2; side += 2)
            {
                double x = side * wide,
                    turn = side > 0 ? 0 : Math.PI;
                for (int n = -1; n < 4; n++)
                {
                    double z = -n * 5;
                    Pen.Put(StoneParts.Wall, x, 0, z, 1, 1, 1, 0, turn);
                    Pen.Put(StoneParts.Cornice, x, 0, z, 1, 1, 1, 0, turn);
                    Pen.Put(StoneParts.Skirting, x, 0, z, 1, 1, 1, 0, turn);
                    Pen.Put(StoneParts.Pillar, x, 0, z - 2.5, 1, 1, 1, 0, turn);
                    double flick = 1 + Math.Sin(time * 13 + n * 2.1 + side) * 0.1 + Math.Sin(time * 21 + n) * 0.06;
                    Pen.Put(StoneParts.Torch, x - side * 0.18, 3.3, z - 2.5, 1, 1, 1, 0, turn);
                    Pen.Put(Parts.Flame, x - side * 0.498, 3.74, z - 2.5, 1.05, flick * 1.1, 1.05, 0, time * 2 + n, 0, 0xffffff, 1);
                }
                Pen.Put(Parts.Statue, side * 3.0, 0, -Gate + 1.9, 1.05, 1.05, 1.05, 0, side * -0.35);
                Pen.Put(Parts.Crystals, side * 2.15, 0, -Gate + 2.5, 1.1, 1.1, 1.1, 0, side * 0.8, 0, light, 0.8);
                Pen.Put(Parts.Crystals, side * 3.9, 0, -Gate + 3.2, 0.8, 0.8, 0.8, 0, side * 2, 0, light, 0.8);
            }
            Pen.Put(Parts.Portal, 0, 0, -Gate, 1, 1, 1);
            double sign = Maths.Lerp(4.6, 3.2, mirror.Here);
            Pen.Put(
                Parts.Sigil,
                0,
                0.03,
                Maths.Lerp(-0.2, 0, mirror.Here),
                sign,
                sign,
                1,
                -Math.PI / 2,
                0,
                Turning.Angle * Math.PI / 180,
                light,
                1.1 * pulse
            );
            for (int n = 0; n < 34; n++) // sparks that drift out of the gate
            {
                double life = (time * (0.10 + 0.10 * Drift(n, 3.1)) + Drift(n, 7.7)) % 1,
                    a = Drift(n, 1.3) * 6.28 + time * 0.2,
                    far = 0.4 + life * 2.6,
                    size = (0.05 + 0.07 * Drift(n, 5.9)) * Math.Sin(life * Math.PI);
                Pen.Put(
                    Parts.Puff,
                    Math.Sin(a) * far,
                    0.6 + Drift(n, 9.2) * 3.4 + life * 1.1,
                    -Gate + 0.6 + life * (Gate + 1.6),
                    size * 2.2,
                    size * 2.2,
                    1,
                    0,
                    0,
                    0,
                    light,
                    1
                );
            }
        }
    }
}
