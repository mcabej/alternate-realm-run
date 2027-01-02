using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// The camera in the mirror. It glides between all of him and his face, and keeps what it looks at in the middle of the part of the screen
    /// that is free, however tall he is and whatever shape the screen has.
    /// </summary>
    sealed class MirrorCamera
    {
        const float Fov = 30,
            Usual = 1.62f, // how high the middle of a head is, in metres
            Glide = 0.28f, // seconds
            Comes = 0.9f; // seconds from the menu and back

        // What has to be seen of him, in metres: how high the middle of it is, how tall it is and how wide, and how far from the floor the camera is above that middle for every metre it is away
        struct Frame
        {
            public float Middle,
                Tall,
                Wide,
                Above;
        }

        Frame now,
            pace;
        float way,
            zoom = 1,
            zooms,
            zoomTo = 1;
        bool still = true;
        MirrorView view;

        /// <summary>The part of the screen that is free, from the bottom to the top of it, 0 to 1.</summary>
        public Vector2 Free = new Vector2(0.42f, 0.95f);

        /// <summary>0: at the menu. 1: here.</summary>
        public float Here => Mathf.SmoothStep(0, 1, way);

        public void Look(MirrorView at)
        {
            view = at;
            zoomTo = 1;
        }

        public void Closer(float times) => zoomTo = Mathf.Clamp(zoomTo * times, view == MirrorView.Head ? 0.55f : 0.85f, Nearest);

        float Nearest =>
            view == MirrorView.Whole ? 3.2f
            : view == MirrorView.Bust ? 2
            : 1.6f;

        Frame Of(float head)
        {
            float stands = Mathf.Lerp(Usual, head, 0.4f); // somebody tall has to look tall, so it gives way to him only in part
            switch (view)
            {
                case MirrorView.Head:
                    return new Frame
                    {
                        Middle = head - 0.01f,
                        Tall = 0.56f,
                        Wide = 0.44f,
                        Above = 0.02f,
                    };
                case MirrorView.Bust:
                    return new Frame
                    {
                        Middle = head - 0.30f,
                        Tall = 1.16f,
                        Wide = 0.72f,
                        Above = 0.05f,
                    };
                default:
                    return new Frame
                    {
                        Middle = (stands + 0.16f) / 2,
                        Tall = stands + 0.26f,
                        Wide = 1.0f,
                        Above = 0.09f,
                    };
            }
        }

        public void Move(bool here, float head, float dt)
        {
            way = Mathf.MoveTowards(way, here ? 1 : 0, still ? 1 : dt / Comes); // who starts here has not come from anywhere
            var to = Of(head);
            if (still || way <= 0)
            {
                now = to;
                pace = default;
                zoom = zoomTo = 1;
                still = false;
                return;
            }
            if (dt <= 0)
                return;
            now.Middle = Mathf.SmoothDamp(now.Middle, to.Middle, ref pace.Middle, Glide, 99, dt);
            now.Tall = Mathf.SmoothDamp(now.Tall, to.Tall, ref pace.Tall, Glide, 99, dt);
            now.Wide = Mathf.SmoothDamp(now.Wide, to.Wide, ref pace.Wide, Glide, 99, dt);
            now.Above = Mathf.SmoothDamp(now.Above, to.Above, ref pace.Above, Glide, 99, dt);
            zoom = Mathf.SmoothDamp(zoom, zoomTo, ref zooms, 0.1f, 99, dt);
        }

        /// <summary>Brings the menu's camera over to where this one is. share: how much of a say it has in that, 0 to 1.</summary>
        public void See(float share, float head, float aspect, float time, ref Vector3 eye, ref Quaternion turn, ref float fov)
        {
            if (way <= 0)
                return;
            float half = Mathf.Tan(Fov / 2 * Mathf.Deg2Rad),
                open = Free.y - Free.x,
                far = Mathf.Max(now.Tall / (2 * half * open), now.Wide / (2 * half * aspect)) / zoom,
                middle = Mathf.Lerp(now.Middle, head, Mathf.InverseLerp(1, 2.2f, zoom)); // closer to all of him is closer to his face
            var at = new Vector3(0, middle, 0);
            var from =
                at + new Vector3(Mathf.Sin(time * 0.31f) * 0.012f * far, now.Above * far + Mathf.Sin(time * 0.43f) * 0.005f * far, -far);
            // he is not in the middle of the screen but in the middle of what is free of it, so it looks that much past him
            float up = Mathf.Atan((Free.x + Free.y - 1) * half) * Mathf.Rad2Deg;
            var to = Quaternion.LookRotation(at - from) * Quaternion.Euler(up, 0, 0);
            float k = Here * share;
            eye = Vector3.Lerp(eye, from, k);
            turn = Quaternion.Slerp(turn, to, k);
            fov = Mathf.Lerp(fov, Fov, k);
        }
    }
}
