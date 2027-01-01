using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Put this on one empty object in an empty scene and press Play. It makes its own camera, shapes and screens.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        const string SaveKey = "realm-run-1";
        const float WidestShape = 0.62f; // wider screens, such as the editor's, get a portrait strip in the middle

        Session session; Camera view; ShapeDrawer shapes; ModelDrawer models; Troupe troupe; GateRoom room; Fingers fingers; Hud hud; Sounds sounds; Rect area; int width, height; Rect safe;

        void Awake()
        {
#if !UNITY_WEBGL || UNITY_EDITOR // a browser paces the frames itself, and a set rate makes it stutter
            Application.targetFrameRate = Mathf.Clamp((int)Math.Round(UnityEngine.Screen.currentResolution.refreshRateRatio.value), 60, 120);
#endif
            UnityEngine.Screen.orientation = ScreenOrientation.Portrait; UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep;

            var surround = MakeCamera("Surround", -2, 0x10121d); surround.cullingMask = 0;
            view = MakeCamera("View", -1, Palette.Mist); view.nearClipPlane = 0.1f; view.farClipPlane = 120;
            shapes = new ShapeDrawer(view); models = new ModelDrawer(view); troupe = new Troupe(transform, models);

            session = new Session(Load(), new Look(), () => (uint)UnityEngine.Random.Range(1, int.MaxValue));
            session.Buzz += Haptics.Buzz; session.Saved += Store; session.PageChanged += () => { PlayerPrefs.Save(); hud.ShowPage(); };
            room = new GateRoom(transform); hud = new Hud(session, room, transform); fingers = new Fingers(session, hud.Covers); sounds = new Sounds(session, transform); Ui.Tapped = sounds.Tapped;
            FitScreen(); hud.ShowPage();
        }

        Camera MakeCamera(string label, float depth, int background)
        {
            var c = new GameObject(label).AddComponent<Camera>(); c.transform.SetParent(transform, false); c.depth = depth; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = ShapeDrawer.ToColor(background);
            c.allowHDR = false; c.useOcclusionCulling = false; return c;
        }

        void FitScreen()
        {
            width = UnityEngine.Screen.width; height = UnityEngine.Screen.height; safe = UnityEngine.Screen.safeArea;
            float w = Mathf.Min(width, height * WidestShape); area = new Rect((width - w) / 2, 0, w, height);
            view.rect = new Rect(area.x / width, 0, w / width, 1); session.Width = w; session.Look.Aspect = w / height; hud.Fit(area, safe);
        }

        void Update()
        {
            if (width != UnityEngine.Screen.width || height != UnityEngine.Screen.height || safe != UnityEngine.Screen.safeArea) FitScreen();
            fingers.Read(height); if (fingers.Back) hud.Back();
            Step(Math.Min(0.05, Time.unscaledDeltaTime));
            sounds.Frame(Math.Min(0.05, Time.unscaledDeltaTime), room.Going); hud.Show(Time.unscaledDeltaTime);
        }

        void Step(double dt)
        {
            session.Frame(dt); if (session.Run == null) { room.Draw(session.Save.weapon, session.Shown, session.Shut, session.Page == Page.Menu, (float)dt); if (session.Run == null) { room.See(view); arrive = 1; troupe.Draw(room.Cast, (float)dt); models.Draw(room.Pen, 0); return; } }
            room.Show(false); if (session.Paused) dt = 0; var look = session.Look; shapes.Aim(look.Shot); arrive = Mathf.Max(0, arrive - (float)dt / Arrive); view.fieldOfView = Mathf.Lerp(view.fieldOfView, 100, arrive * arrive); shapes.Draw(look.Pen); troupe.Draw(look.Cast, (float)dt); models.Draw(look.Pen);
        }

        const float Arrive = 0.8f; float arrive; // seconds until the view has settled after he comes through the gate

        void OnApplicationPause(bool paused) { if (paused) PlayerPrefs.Save(); AudioListener.pause = paused; }
        void OnApplicationFocus(bool focused) { if (!Application.isEditor) AudioListener.pause = !focused; if (focused) return; fingers?.LetGo(); if (!Application.isEditor) session?.Pause(); }
        void OnDestroy() { shapes?.Dispose(); troupe?.Dispose(); room?.Dispose(); models?.Dispose(); }

        static SaveData Load()
        {
            try { return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey, "{}")) ?? new SaveData(); }
            catch (ArgumentException) { return new SaveData(); }
        }
        void Store() => PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(session.Save)); // reaches the disk at the next page change or pause
    }
}
