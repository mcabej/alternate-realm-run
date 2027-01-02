using System;
using System.Linq;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Put this on one empty object in an empty scene and press Play. It makes its own camera and screens.</summary>
    public sealed partial class GameRoot : MonoBehaviour
    {
        const float WidestShape = 0.62f; // wider screens, such as the editor's, get a portrait strip in the middle

        // held: the game stands still, but is still drawn
        Session session;
        Camera view;
        ModelDrawer models;
        Realm realm; // the one that is ready to be drawn
        Troupe troupe;
        Portrait portrait;
        GateRoom room;
        Fingers fingers;
        Hud hud;
        Sounds sounds;
        Rect area;
        int width,
            height;
        Rect safe;
        bool held;

        // For the dev menu (Dev.cs). In the game people play nobody answers these, so the calls are left out
        partial void Made();

        partial void Fitted();

        partial void Cover(Vector2 at, ref bool yes);

        partial void Return(ref bool done);

        partial void Before(ref double dt);

        partial void After();

        partial void Light(ref Run run);

        void Awake()
        {
#if !UNITY_WEBGL || UNITY_EDITOR // a browser paces the frames itself, and a set rate makes it stutter
            Application.targetFrameRate = Mathf.Clamp(
                (int)Math.Round(UnityEngine.Screen.currentResolution.refreshRateRatio.value),
                60,
                120
            );
#endif
            UnityEngine.Screen.orientation = ScreenOrientation.Portrait;
            UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep;

            var surround = MakeCamera("Surround", -2, 0x10121d);
            surround.cullingMask = 0;
            view = MakeCamera("View", -1, Palette.Mist);
            view.nearClipPlane = 0.1f;
            view.farClipPlane = 120;
            models = new ModelDrawer(view);
            troupe = new Troupe(transform, models);

            Haptics.Warm();
            session = new Session(Storage.Load(), new Look(), () => (uint)UnityEngine.Random.Range(1, int.MaxValue));
            session.Buzz += Haptics.Play;
            session.Saved += () => Storage.Keep(session.Save);
            session.PageChanged += () =>
            {
                PlayerPrefs.Save();
                hud.ShowPage();
            };
            room = new GateRoom(transform);
            portrait = new Portrait();
            hud = new Hud(session, room, portrait.Picture, transform);
            fingers = new Fingers(session, Covers);
            sounds = new Sounds(session, transform);
            Ui.Tapped = sounds.Tapped;
            Made();
            FitScreen();
            session.Arrive();
        }

        Camera MakeCamera(string label, float depth, int background)
        {
            var c = new GameObject(label).AddComponent<Camera>();
            c.transform.SetParent(transform, false);
            c.depth = depth;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = ToUnity.Color(background);
            c.allowHDR = false;
            c.useOcclusionCulling = false;
            return c;
        }

        void FitScreen()
        {
            width = UnityEngine.Screen.width;
            height = UnityEngine.Screen.height;
            safe = UnityEngine.Screen.safeArea;
            float w = Mathf.Min(width, height * WidestShape);
            area = new Rect((width - w) / 2, 0, w, height);
            view.rect = new Rect(area.x / width, 0, w / width, 1);
            session.Controls.Width = w;
            session.Look.Aspect = w / height;
            hud.Fit(area, safe);
            Fitted();
        }

        bool Covers(Vector2 at)
        {
            bool yes = hud.Covers(at);
            Cover(at, ref yes);
            return yes;
        }

        void Update()
        {
            if (width != UnityEngine.Screen.width || height != UnityEngine.Screen.height || safe != UnityEngine.Screen.safeArea)
                FitScreen();
            fingers.Read(height);
            if (fingers.Back)
            {
                bool done = false;
                Return(ref done);
                if (!done)
                    hud.Back();
            }
            double dt = Math.Min(0.05, Time.unscaledDeltaTime);
            Before(ref dt);
            troupe.Wear(session.Home.Mirror.Looks, session.Home.Mirror.Version);
            room.HeadHeight = troupe.HeadHeight;
            if (session.Room != session.Home.Mirror) // in the mirror he changes all the time, and no frame with his face is in sight
                troupe.Sit(portrait);
            Step(dt);
            After();
            sounds.Frame(Math.Min(0.05, Time.unscaledDeltaTime), room.Going);
            hud.Show(Time.unscaledDeltaTime);
        }

        void Step(double dt)
        {
            if (!held)
                session.Frame(dt);
            var lit = session.Run;
            Light(ref lit);
            Night.Falls(lit, session.Paused || held ? 0 : (float)dt, session.Defeat);
            if (session.Run == null)
            {
                Enter(session.Behind); // while he still stands in front of its gate, so the run does not stutter
                room.Mirrored = session.Room == session.Home.Mirror;
                room.Bearing = Bearing.Of(session.Home.Mirror.Looks);
                room.Draw((int)session.Save.Weapon, session.Choice.Shown, session.Choice.Shut, session.Page == Page.Menu, (float)dt);
                if (session.Run == null)
                {
                    room.See(view);
                    arrive = 1;
                    troupe.Draw(room.Cast, (float)dt);
                    models.Draw(room.Pen, 0);
                    return;
                }
            }
            room.Show(false);
            Enter(session.Run.Realm);
            if (session.Paused || held)
                dt = 0;
            if (fell && session.Defeat == null)
                arrive = 1;
            fell = session.Defeat != null;
            var look = session.Look;
            Aim(look.Shot);
            arrive = Mathf.Max(0, arrive - (float)dt / Arrive);
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, 100, arrive * arrive);
            troupe.Draw(look.Cast, (float)dt);
            models.Draw(look.Pen);
        }

        // Gets a realm ready to be drawn
        void Enter(Realm into)
        {
            if (into == realm)
                return;
            realm = into;
            models.Ready(realm.AllParts);
            troupe.Ready(realm.Everybody.Select(c => c.Role));
        }

        void Aim(Shot s)
        {
            view.transform.SetPositionAndRotation(
                ToUnity.Point(s.Position),
                Quaternion.LookRotation(-ToUnity.Point(s.Back), ToUnity.Point(s.Up))
            );
            view.fieldOfView = (float)s.Fov;
        }

        // seconds until the view has settled after he comes through the gate
        const float Arrive = 0.8f;
        float arrive;
        bool fell; // a frame ago

        void OnApplicationPause(bool paused)
        {
            if (paused)
                PlayerPrefs.Save();
            AudioListener.pause = paused;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!Application.isEditor)
                AudioListener.pause = !focused;
            if (focused)
            {
                session?.Return();
                return;
            }
            fingers?.LetGo();
            if (!Application.isEditor)
                session?.Pause();
        }

        void OnDestroy()
        {
            Night.Falls(null, 0, null);
            troupe?.Dispose();
            portrait?.Dispose();
            room?.Dispose();
            models?.Dispose();
        }
    }
}
