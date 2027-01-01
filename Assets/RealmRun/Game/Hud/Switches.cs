using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RealmRun
{
    enum SwitchPlace
    {
        Nowhere,

        // only the pictures, one in each corner, clear of the name
        Corners,

        // side by side, on a plate each
        Plates,
    }

    /// <summary>The music and sound switches at the top of the screen.</summary>
    sealed class Switches
    {
        // A small plate with a picture on it. When it is off the picture is dim and struck through
        sealed class Switch
        {
            readonly Forged face;
            readonly Image picture;
            readonly GameObject off;
            readonly Held held;
            readonly float fromRight;

            public Switch(string icon, Transform parent, float fromRight, UnityAction click)
            {
                this.fromRight = fromRight;
                face = Ui.Plate(icon + " switch", parent, Ui.Stone);
                face.rectTransform.sizeDelta = new Vector2(40, 40);
                picture = Ui.Picture("Picture", face.transform, Ui.Ink, Resources.Load<Sprite>("Icons/" + icon)).Fill(9, 9, 9, 9);
                var dark = picture.gameObject.AddComponent<Shadow>();
                dark.effectColor = Ui.Hex(0x080a16, 0.9f);
                dark.effectDistance = new Vector2(0, -2);
                var bar = Ui.Block("Off", face.transform, Ui.Red).rectTransform;
                bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0.5f);
                bar.sizeDelta = new Vector2(3, 30);
                bar.localRotation = Quaternion.Euler(0, 0, 45);
                off = bar.gameObject;
                held = face.gameObject.AddComponent<Held>();
                Ui.Pressable(face, click);
            }

            /// <summary>When the last press on it began.</summary>
            public float PressedAt => held.At;

            public void Stand(bool bare)
            {
                face.color = bare ? Ui.Clear : Ui.Stone;
                var r = face.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(bare && fromRight > 0 ? 0 : 1, 1);
                r.anchoredPosition = new Vector2(bare ? 0 : -fromRight, 0);
            }

            public void Show(bool on)
            {
                picture.color = Ui.Hex(on ? 0xeef2ff : 0x6b7599);
                off.SetActive(!on);
            }
        }

        readonly Stage stage;
        readonly Session session;
        readonly GateRoom room;
        readonly RectTransform row;
        readonly CanvasGroup group;
        readonly Switch music,
            sound;

        // A browser lets no sound out until the first touch, so until then both switches look off: nothing can be heard. If that first touch is
        // on a switch, it only lets the sound in. Turning it straight off again would leave the game silent with the switch saying it is on
        bool heard;
        float heardAt = float.MaxValue;

        public Switches(Stage stage, Session session, GateRoom room)
        {
            this.stage = stage;
            this.session = session;
            this.room = room;
            row = Ui.Group("Switches", stage.Area);
            group = row.gameObject.AddComponent<CanvasGroup>();
            music = new Switch("Music", row, 46, () => Flick(music, ref session.Save.musicOff));
            sound = new Switch("Sound", row, 0, () => Flick(sound, ref session.Save.soundOff));
        }

        void Flick(Switch s, ref bool off)
        {
            if (Woken(s))
                return;
            off = !off;
            session.Keep();
            Show();
        }

        bool Woken(Switch s)
        {
            if (!heard)
                return true;
            if (heardAt >= s.PressedAt - 0.1f)
            {
                heardAt = float.MinValue;
                return true;
            }
            return false;
        }

        public void Fit() => row.Row(stage.Top, 40, 16, 16);

        public void Stand(SwitchPlace place)
        {
            Ui.On(row, place != SwitchPlace.Nowhere);
            music.Stand(place == SwitchPlace.Corners);
            sound.Stand(place == SwitchPlace.Corners);
            Show();
        }

        void Show()
        {
            music.Show(heard && !session.Save.musicOff);
            sound.Show(heard && !session.Save.soundOff);
        }

        public void Frame()
        {
            group.alpha = 1 - Mathf.Clamp01(room.Going * 3);
            bool now = Sounds.Audible();
            if (now == heard)
                return;
            heard = now;
            heardAt = now ? Time.unscaledTime : float.MaxValue;
            Show();
        }
    }
}
