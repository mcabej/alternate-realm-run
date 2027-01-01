using UnityEngine.UI;

namespace RealmRun
{
    sealed class Pick
    {
        public Forged Face;
        public Image Picture;
        public Text Name;

        /// <summary>Closed: not yours yet. Done: a gate whose king has fallen.</summary>
        public void Mark(bool picked, bool closed = false, bool done = false)
        {
            Face.Bright = picked ? 1 : 0;
            Face.color = picked ? Ui.Lit : Ui.Stone;
            Name.color =
                picked ? Ui.White
                : closed ? Ui.Hex(0x66739f)
                : done ? Ui.Gold
                : Ui.Soft;
            if (Picture != null)
                Picture.color =
                    picked ? Ui.White
                    : closed ? Ui.Hex(0x4a5272)
                    : Ui.Hex(0xb4bacd);
        }
    }
}
