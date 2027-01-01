using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The music and sound switches.</summary>
    public sealed partial class Hud
    {
        sealed class Switch
        {
            public Forged Face;
            public Image Picture;
            public GameObject Off;
            public Held Held;

            public void Stand(float fromRight, bool bare)
            {
                Face.color = bare ? Ui.Clear : Ui.Stone;
                var r = Face.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(bare && fromRight > 0 ? 0 : 1, 1);
                r.anchoredPosition = new Vector2(bare ? 0 : -fromRight, 0);
            }

            public void Show(bool on)
            {
                Picture.color = Ui.Hex(on ? 0xeef2ff : 0x6b7599);
                Off.SetActive(!on);
            }
        }

        RectTransform switches;
        Switch musicSwitch,
            soundSwitch;

        // ---------- The two switches, side by side on a plate each in the pause. On the menu only their pictures, one in each corner, clear of the name ----------
        void MakeSwitches()
        {
            switches = Ui.Group("Switches", stage.Area);
            switchGroup = switches.gameObject.AddComponent<CanvasGroup>();
            musicSwitch = MakeSwitch(
                "Music",
                46,
                () =>
                {
                    if (Woken(musicSwitch))
                        return;
                    session.Save.musicOff = !session.Save.musicOff;
                    session.Keep();
                    ShowPage();
                }
            );
            soundSwitch = MakeSwitch(
                "Sound",
                0,
                () =>
                {
                    if (Woken(soundSwitch))
                        return;
                    session.Save.soundOff = !session.Save.soundOff;
                    session.Keep();
                    ShowPage();
                }
            );
        }

        // A small plate with a picture on it. When it is off the picture is dim and struck through
        Switch MakeSwitch(string icon, float fromRight, UnityEngine.Events.UnityAction click)
        {
            var s = new Switch { Face = Ui.Plate(icon + " switch", switches, Ui.Stone) };
            var r = s.Face.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = Vector2.one;
            r.sizeDelta = new Vector2(40, 40);
            r.anchoredPosition = new Vector2(-fromRight, 0);
            s.Picture = Ui.Picture("Picture", s.Face.transform, Ui.Ink, Resources.Load<Sprite>("Icons/" + icon)).Fill(9, 9, 9, 9);
            var dark = s.Picture.gameObject.AddComponent<Shadow>();
            dark.effectColor = Ui.Hex(0x080a16, 0.9f);
            dark.effectDistance = new Vector2(0, -2);
            var bar = Ui.Block("Off", s.Face.transform, Ui.Red).rectTransform;
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0.5f);
            bar.sizeDelta = new Vector2(3, 30);
            bar.localRotation = Quaternion.Euler(0, 0, 45);
            s.Off = bar.gameObject;
            s.Held = s.Face.gameObject.AddComponent<Held>();
            Ui.Pressable(s.Face, click);
            return s;
        }

        // A browser lets no sound out until the first touch, so until then both switches look off: nothing can be heard. If that first touch is
        // on a switch, it only lets the sound in. Turning it straight off again would leave the game silent with the switch saying it is on
        bool heard;
        float heardAt = float.MaxValue;

        bool Woken(Switch s)
        {
            if (!heard)
                return true;
            if (heardAt >= s.Held.At - 0.1f)
            {
                heardAt = float.MinValue;
                return true;
            }
            return false;
        }

        void Listen()
        {
            bool now = Sounds.Audible();
            if (now == heard)
                return;
            heard = now;
            heardAt = now ? Time.unscaledTime : float.MaxValue;
            ShowSwitches();
        }

        void ShowSwitches()
        {
            musicSwitch.Show(heard && !session.Save.musicOff);
            soundSwitch.Show(heard && !session.Save.soundOff);
        }
    }
}
