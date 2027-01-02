using System;
using System.Linq;
using UnityEngine;

namespace RealmRun
{
    /// <summary>A creature with a skeleton of its own. It plays the clip its Figure asks for, and goes from one to the next without a jump.</summary>
    sealed class Beast : Actor
    {
        const float Supple = 85; // degrees its neck turns at most
        readonly Transform[] bones; // the hips, and all that hangs from them
        readonly Quaternion[] pose;
        readonly Transition transition;
        readonly ClipPlayer player;
        readonly Transform head;
        readonly Transform[] neck; // from the lowest bone up to the head, which share a turn of it
        readonly Vector3 left,
            right,
            ahead, // its eyes, and where they look, as its head has them
            jaws; // which way its open jaws are from between the eyes
        Clip move;
        int cue;

        public Beast(BeastRole role, Doll doll)
            : base(role, doll)
        {
            bones = doll.Bones[role.Skeleton.Hips].GetComponentsInChildren<Transform>();
            pose = new Quaternion[bones.Length];
            transition = new Transition(bones.Length);
            head = doll.Bones[role.Skeleton.Head];
            neck = role.Skeleton.Neck.Select(b => doll.Bones[b]).ToArray();
            var eye = new Vector3((float)role.Eye.X, (float)role.Eye.Y, (float)role.Eye.Z);
            var modelled = doll.Modelled(head);
            right = modelled.MultiplyPoint3x4(eye);
            left = modelled.MultiplyPoint3x4(Vector3.Scale(eye, new Vector3(-1, 1, 1)));
            ahead = modelled.MultiplyVector(Vector3.forward).normalized;
            jaws = modelled.MultiplyVector(new Vector3(0, -1, 0.7f)).normalized;
            player = new ClipPlayer(doll.Animator);
        }

        public override void Dispose()
        {
            player.Dispose();
            base.Dispose();
        }

        protected override void Bend(Figure figure, float dt, ModelDrawer models)
        {
            var f = (Animal)figure;
            Doll.Place(f, out _, out _, out _);
            player.Play(f.Move, f.At);
            for (int i = 0; i < bones.Length; i++)
                pose[i] = bones[i].localRotation;
            var hips = bones[0].localPosition;
            transition.Apply(pose, ref hips, move != f.Move || cue != f.Cue, (float)f.Ease, Fresh, dt <= 0 ? 0 : (float)f.Beat);
            for (int i = 0; i < bones.Length; i++)
                bones[i].localRotation = pose[i];
            bones[0].localPosition = hips;
            Watch(new Vector3((float)f.Watches.X, 0, -(float)f.Watches.Z));
            move = f.Move;
            cue = f.Cue;
            if (Night.On && Role.Eyes is Tint calm && f.Awake)
                models.Eyes(
                    head.TransformPoint(left),
                    head.TransformPoint(right),
                    head.TransformDirection(ahead),
                    (float)f.Size,
                    calm,
                    f.Eclipsed
                );
            if (f.Ablaze > 0.02 && !f.Hidden)
            {
                var teeth = head.TransformPoint((left + right) / 2) + head.TransformDirection(jaws) * (0.1f * (float)f.Size);
                models.Blaze(teeth, teeth + head.TransformDirection(jaws) * (0.4f * (float)f.Size), (float)f.Size * 0.9f, (float)f.Ablaze);
            }
            if (f.Eclipsed > 0 && !f.Hidden) // its weapon is its jaws
                models.Sun(
                    head.TransformPoint((left + right) / 2) + head.TransformDirection(jaws) * (0.36f * (float)f.Size),
                    (float)f.Size * 0.5f,
                    (float)f.Eclipsed
                );
        }

        void Watch(Vector3 way)
        {
            if (way == Vector3.zero)
                return;
            var looks = head.TransformDirection(ahead);
            looks.y = 0;
            float turn = Mathf.Clamp(Vector3.SignedAngle(looks, way, Vector3.up), -Supple, Supple) * way.magnitude / neck.Length;
            foreach (var bone in neck)
                bone.rotation = Quaternion.AngleAxis(turn, Vector3.up) * bone.rotation;
        }
    }
}
