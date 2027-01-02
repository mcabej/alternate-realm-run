using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// Makes another body out of a skeleton and a <see cref="Physique"/>: for every bone, where anything that hangs on it goes. Limbs get longer along
    /// themselves and thicker across, so a knee stays a knee. Art/Cast/parts.py (build and fit) does the same to what is made there.
    /// </summary>
    sealed class Stature
    {
        // What a bone points at
        static readonly Dictionary<string, string> next = new Dictionary<string, string>
        {
            ["hips"] = "spine",
            ["spine"] = "chest",
            ["chest"] = "neck",
            ["neck"] = "head",
            ["arm"] = "fore",
            ["fore"] = "hand",
            ["hand"] = "grip",
            ["thigh"] = "shin",
            ["shin"] = "foot",
        };
        readonly Dictionary<string, Matrix4x4> moves = new Dictionary<string, Matrix4x4>();
        readonly IReadOnlyDictionary<string, Transform> was;
        readonly Dictionary<string, Vector3> now = new Dictionary<string, Vector3>();
        readonly Vector3 left;

        /// <summary>Where he looks.</summary>
        public readonly Vector3 Ahead;

        /// <summary>named: a skeleton as it was made, standing at 0 and upright.</summary>
        public Stature(IReadOnlyDictionary<string, Transform> named, Physique p)
        {
            was = named;
            left = At("thighL") - At("thighR");
            left.y = 0;
            left.Normalize();
            Ahead = Vector3.Cross(Vector3.up, left);
            Lengthen(p);
            foreach (string b in new[] { "hips", "spine", "chest", "neck", "head", "tail" })
                moves[b] = Move(b, "", p);
            foreach (string side in new[] { "L", "R" })
            foreach (string b in new[] { "clav", "arm", "fore", "hand", "thigh", "shin", "foot" })
                moves[b + side] = Move(b, side, p);

            // he grows from the floor up, and his soles stay on it
            float sole = (float)p.Of("foot").Along * At("footL").y - now["footL"].y;
            var grow = Matrix4x4.Scale(Vector3.one * (float)p.Tall) * Matrix4x4.Translate(Vector3.up * sole);
            foreach (string b in new List<string>(moves.Keys))
                moves[b] = grow * moves[b];
        }

        Vector3 At(string bone) => was[bone].position;

        /// <summary>From how he was made to how he is now, for whatever follows this bone.</summary>
        public Matrix4x4 this[string bone] => moves[Lead(bone)];

        // The bone that says how big another one gets: a cape is as wide as the chest it hangs from
        static string Lead(string bone)
        {
            foreach (string cloth in new[] { "tail", "gown" })
                if (bone.StartsWith(cloth))
                    return "tail";
            foreach (string cloth in new[] { "cape", "scarf" })
                if (bone.StartsWith(cloth))
                    return "chest";
            if (bone.StartsWith("hair"))
                return "head";
            foreach (string held in new[] { "grip", "hilt", "tip" })
                if (bone.StartsWith(held))
                    return "hand" + bone[bone.Length - 1];
            return bone;
        }

        // Where his joints come to be
        void Lengthen(Physique p)
        {
            void Go(string from, string to, double k) => now[to] = now[from] + (At(to) - At(from)) * (float)k;
            void Beside(string from, string to, double wide, double high)
            {
                var d = At(to) - At(from);
                float x = Vector3.Dot(d, left);
                now[to] = now[from] + d + left * (x * (float)(wide - 1)) + Vector3.up * (d.y * (float)(high - 1));
            }
            now["hips"] = At("hips") + Vector3.up * ((At("thighL").y - At("footL").y) * (float)(p.Legs - 1));
            Go("hips", "spine", p.Torso);
            Go("spine", "chest", p.Torso);
            Go("chest", "neck", p.Torso);
            Go("neck", "head", 1);
            foreach (string s in new[] { "L", "R" })
            {
                Beside("neck", "clav" + s, p.Shoulders, p.Torso);
                Beside("neck", "arm" + s, p.Shoulders, p.Torso);
                Go("arm" + s, "fore" + s, p.Arms);
                Go("fore" + s, "hand" + s, p.Arms);
                Go("hand" + s, "grip" + s, 1);
                Beside("hips", "thigh" + s, p.Hips, 1);
                Go("thigh" + s, "shin" + s, p.Legs);
                Go("shin" + s, "foot" + s, p.Legs);
            }
        }

        Matrix4x4 Move(string bone, string side, Physique p)
        {
            var g = p.Of(bone);
            string at = bone == "tail" ? "hips" : bone + side;
            Vector3 across = left,
                along = Vector3.up,
                front = Ahead;
            float wide = (float)g.Across,
                deep = (float)g.Deep,
                tall = (float)g.Along;
            if (bone == "tail")
                tall *= (now["thighL"].y - now["footL"].y) / (At("thighL").y - At("footL").y);
            else if (bone == "clav")
                wide = Vector3.Dot(now["arm" + side] - now[at], left) / Vector3.Dot(At("arm" + side) - At(at), left);
            else if (next.TryGetValue(bone, out string to))
            {
                var bones = At(to + side) - At(at);
                if (side != "") // along the limb, whichever way it hangs
                {
                    along = bones.normalized;
                    front = Vector3.ProjectOnPlane(Ahead, along).normalized;
                    across = Vector3.Cross(along, front);
                }
                if (bone != "hand")
                    tall = Vector3.Dot(now[to + side] - now[at], along) / Vector3.Dot(bones, along);
            }
            var turn = Matrix4x4.identity;
            turn.SetColumn(0, across);
            turn.SetColumn(1, along);
            turn.SetColumn(2, front);
            return Matrix4x4.Translate(now[at])
                * turn
                * Matrix4x4.Scale(new Vector3(wide, tall, deep))
                * turn.transpose
                * Matrix4x4.Translate(-At(at));
        }
    }
}
