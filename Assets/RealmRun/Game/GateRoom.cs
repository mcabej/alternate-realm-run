using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// What stands behind the menu: he waits in front of the gate you picked, with the weapon you picked. The gate burns in its rank's
    /// colour. It is built from the game's own parts, and whoever draws the hall draws them.
    /// </summary>
    public sealed class GateRoom : IDisposable
    {
        static readonly int[] ranks = { 0x7fc4ff, 0x35e0b4, 0x4d8bff, 0xa866ff, 0xff4a3c, 0xffb52e, 0xff5ad0 };
        /// <summary>The colour of a gate, from ice for D to blood for S.</summary>
        public static Color ColorOf(int gate) => ShapeDrawer.ToColor(ranks[Mathf.Clamp(gate, 0, ranks.Length - 1)]);

        const double Gate = 10.5, Turned = 0.32; const float Through = 0.55f; // metres behind him, how far he is turned, and seconds to go in
        public readonly Pen Pen = new Pen(); public readonly List<Figure> Cast = new List<Figure>();
        readonly Figure hero = new Figure { Role = Role.Hero, Away = true }; double time, raised = 1, flare = 1; float going = -1; int gate = -1, weapon = -1; Action then; readonly GameObject whirl; readonly Material water; static readonly int color = Shader.PropertyToID("_Color"), flares = Shader.PropertyToID("_Flare");

        public GateRoom(Transform parent)
        {
            whirl = GameObject.CreatePrimitive(PrimitiveType.Quad); whirl.name = "Whirl"; UnityEngine.Object.Destroy(whirl.GetComponent<Collider>()); whirl.transform.SetParent(parent, false); whirl.transform.localPosition = new Vector3(0, 3.1f, (float)Gate - 0.82f); whirl.transform.localScale = Vector3.one * 5.3f;
            water = new Material(Resources.Load<Shader>("Whirl")); var r = whirl.GetComponent<MeshRenderer>(); r.sharedMaterial = water; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; Show(false);
        }
        public void Dispose() => UnityEngine.Object.Destroy(water);
        /// <summary>Whether he is there at all.</summary>
        public void Show(bool on) { if (whirl.activeSelf != on) whirl.SetActive(on); }

        /// <summary>The colour everything is lit in right now. It flows from one gate's to the next.</summary>
        public Color Light { get; private set; } = Color.white;
        /// <summary>From 0 to 1 while he goes in.</summary>
        public float Going => Mathf.Clamp01(going / Through);

        /// <summary>The camera runs into the gate, and then this happens.</summary>
        public void Enter(Action then) { if (going >= 0) return; going = 0; this.then = then; }

        public void Draw(SaveData save, float dt)
        {
            time += dt; if (going >= 0 && (going += dt) >= Through) { going = -1; var now = then; then = null; now(); return; }
            var to = ColorOf(save.gate); if (gate < 0) Light = to; if (gate != save.gate) { gate = save.gate; flare = 0; } if (weapon != save.weapon) { weapon = save.weapon; raised = 0; }
            Light = Color.Lerp(Light, to, 1 - Mathf.Exp(-dt * 7)); flare = Math.Min(1, flare + dt / 0.7); raised = Math.Min(1, raised + dt / 0.55);
            Show(true); water.SetColor(color, Light); water.SetFloat(flares, (float)((1 - flare) * (1 - flare)) + Going * 0.8f); Pen.Clear(); Room(); Stand();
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
            Pen.Put(Part.Sigil, 0, 0.03, -0.2, 4.6, 4.6, 1, -Math.PI / 2, 0, 0, light, 1.1 * pulse); if (flare < 1) Pen.Put(Part.Ring, 0, 3.1, -Gate + 1.2, 3 + flare * 11, 2 + flare * 11, 1, 0, 0, 0, light, (1 - flare) * 0.22);
            for (int n = 0; n < 34; n++) // sparks that drift out of the gate
            {
                double life = (time * (0.10 + 0.10 * Drift(n, 3.1)) + Drift(n, 7.7)) % 1, a = Drift(n, 1.3) * 6.28 + time * 0.2, far = 0.4 + life * 2.6, size = (0.05 + 0.07 * Drift(n, 5.9)) * Math.Sin(life * Math.PI);
                Pen.Put(Part.Puff, Math.Sin(a) * far, 0.6 + Drift(n, 9.2) * 3.4 + life * 1.1, -Gate + 0.6 + life * (Gate + 1.6), size * 2.2, size * 2.2, 1, 0, 0, 0, light, 1);
            }
        }

        // He faces you, side on to the gate. When you hand him something else he lifts it for a look, then lets it down
        void Stand()
        {
            double breath = Math.Sin(time * 1.7), lift = Math.Sin(Math.Min(1, raised) * Math.PI); var body = Mat.Of(0, -0.01 + breath * 0.006, 0, 0, Math.PI + Turned, 0, 1, 1, 1);
            Vec At(double x, double y, double z) => body.Apply(x, y, z); Vec Way(double x, double y, double z) => (body.Apply(x, y, z) - body.Apply(0, 0, 0)).Normal; double Mix(double a, double b) => a + (b - a) * lift;
            var f = hero; f.Who = this; f.Body = body; f.Floor = 0; f.Bow = 0.02 - breath * 0.012; f.Twist = -0.12 - lift * 0.2; f.Face = Way(0, 0, -1); f.FootLeft = At(-0.20, 0.01, -0.10); f.FootRight = At(0.22, 0.01, 0.12);
            f.Left = Part.None; f.AimLeft = default; f.HandLeft = At(-0.37, 0.84 + breath * 0.008, -0.04); double b = breath * 0.01;
            switch ((Weapon)weapon)
            {
                case Weapon.Hammer: f.Right = Part.Hammer; f.HandRight = At(Mix(0.33, 0.44), Mix(1.10, 1.30) + b, Mix(-0.27, -0.40)); f.AimRight = Way(Mix(0.02, -0.1), Mix(0.70, 1), Mix(0.70, 0.1)); break; // over his shoulder
                case Weapon.Hook: f.Right = Part.Hook; f.HandRight = At(Mix(0.46, 0.40), Mix(1.02, 1.36) + b, Mix(-0.26, -0.42)); f.AimRight = Way(Mix(0.45, 0.2), Mix(0.80, 0.9), Mix(-0.10, -0.5)); break;
                default: f.Right = Part.Sword; f.HandRight = At(Mix(0.42, 0.40), Mix(0.98, 1.28) + b, Mix(-0.24, -0.40)); f.AimRight = Way(Mix(0.30, 0.05), Mix(0.85, 0.95), Mix(0.34, -0.2)); break;
            }
            Cast.Clear(); Cast.Add(f);
        }

        // Pictures from here on are in Unity's space, where the hall runs along +Z
        public static Vector3 Eye = new Vector3(0.12f, 1.35f, -3.4f), Aim = new Vector3(0.06f, 0.95f, 0); public static float Fov = 50;
        public void See(Camera camera)
        {
            float t = (float)time, k = Going; k = k * k; var eye = Eye + new Vector3(Mathf.Sin(t * 0.31f) * 0.10f, Mathf.Sin(t * 0.43f) * 0.04f, 0); var at = Aim;
            eye = Vector3.Lerp(eye, new Vector3(0, 3.0f, (float)Gate - 0.6f), k) + Vector3.up * (0.7f * Mathf.Sin(k * Mathf.PI)); /* over his head */ at = Vector3.Lerp(at, new Vector3(0, 3.1f, (float)Gate + 4), Mathf.Clamp01(k * 3)); camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); camera.fieldOfView = Mathf.Lerp(Fov, 78, k);
        }
    }
}
