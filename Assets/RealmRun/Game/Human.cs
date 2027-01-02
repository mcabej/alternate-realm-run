using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// Tells Unity which bone of ours is which part of a human, so a clip made on one skeleton plays on all of them. Unity compares every pose
    /// with a T-pose, and our models were made with their arms down, so this works out how each of them would stand in one.
    /// </summary>
    public static class Human
    {
        static readonly Dictionary<object, Avatar> known = new Dictionary<object, Avatar>();
        static readonly (string ours, string theirs)[] parts =
        {
            ("hips", "Hips"),
            ("spine", "Spine"),
            ("chest", "Chest"),
            ("neck", "Neck"),
            ("head", "Head"),
            ("clavL", "LeftShoulder"),
            ("armL", "LeftUpperArm"),
            ("foreL", "LeftLowerArm"),
            ("handL", "LeftHand"),
            ("clavR", "RightShoulder"),
            ("armR", "RightUpperArm"),
            ("foreR", "RightLowerArm"),
            ("handR", "RightHand"),
            ("thighL", "LeftUpperLeg"),
            ("shinL", "LeftLowerLeg"),
            ("footL", "LeftFoot"),
            ("thighR", "RightUpperLeg"),
            ("shinR", "RightLowerLeg"),
            ("footR", "RightFoot"),
        };

        /// <summary>The body has to be fresh from its model: standing in the middle, unturned and at size 1.</summary>
        internal static Avatar Of(Doll doll, Quaternion facing)
        {
            GameObject body = doll.Body;
            var bones = doll.Bones;
            if (known.TryGetValue(doll.Mould, out var avatar) && avatar != null)
                return avatar;
            var all = body.GetComponentsInChildren<Transform>(true);
            var was = new (Vector3 at, Quaternion turn)[all.Length];
            for (int i = 0; i < all.Length; i++)
                was[i] = (all[i].localPosition, all[i].localRotation);

            bones["hips"].rotation = Quaternion.Inverse(facing) * bones["hips"].rotation; // he has to look along +Z
            foreach (var (side, x) in new[] { ("L", -1f), ("R", 1f) })
            {
                Straighten(bones["arm" + side], bones["fore" + side], Vector3.right * x);
                Straighten(bones["fore" + side], bones["hand" + side], Vector3.right * x);
                Straighten(bones["hand" + side], bones["grip" + side], Vector3.right * x);
                var foot = bones["foot" + side].rotation;
                Straighten(bones["thigh" + side], bones["shin" + side], Vector3.down);
                Straighten(bones["shin" + side], bones["foot" + side], Vector3.down);
                bones["foot" + side].rotation = foot;
            }

            var skeleton = new SkeletonBone[all.Length];
            for (int i = 0; i < all.Length; i++)
                skeleton[i] = new SkeletonBone
                {
                    name = all[i].name,
                    position = all[i].localPosition,
                    rotation = all[i].localRotation,
                    scale = all[i].localScale,
                };
            var human = new HumanBone[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                human[i] = new HumanBone
                {
                    boneName = parts[i].ours,
                    humanName = parts[i].theirs,
                    limit = new HumanLimit { useDefaultValues = true },
                };
            avatar = AvatarBuilder.BuildHumanAvatar(
                body,
                new HumanDescription
                {
                    skeleton = skeleton,
                    human = human,
                    upperArmTwist = 0.5f,
                    lowerArmTwist = 0.5f,
                    upperLegTwist = 0.5f,
                    lowerLegTwist = 0.5f,
                    armStretch = 0.05f,
                    legStretch = 0.05f,
                }
            );
            avatar.name = body.name;
            for (int i = 0; i < all.Length; i++)
                all[i].SetLocalPositionAndRotation(was[i].at, was[i].turn);
            return known[doll.Mould] = avatar;
        }

        /// <summary>Nobody will be made from this any more.</summary>
        internal static void Forget(object mould)
        {
            if (!known.TryGetValue(mould, out var avatar))
                return;
            Object.Destroy(avatar);
            known.Remove(mould);
        }

        // Points a bone somewhere, and keeps the side of it that looked forward looking forward
        static void Straighten(Transform bone, Transform next, Vector3 to)
        {
            var way = (next.position - bone.position).normalized;
            bone.rotation =
                Quaternion.LookRotation(to, Vector3.forward)
                * Quaternion.Inverse(Quaternion.LookRotation(way, Vector3.forward))
                * bone.rotation;
        }
    }
}
