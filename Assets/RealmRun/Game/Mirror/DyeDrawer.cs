using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>A tray of stones, one for each colour of a dye. Where two parts go together, they stand over it on their chain.</summary>
    sealed class DyeDrawer : Drawer
    {
        const float Least = 44, // a thumb needs this much
            Across = 50.5f;
        readonly SideRow row;
        readonly Dye dye;
        readonly PairSwitch pair;
        readonly Jewel[] gems;
        readonly RectTransform[] cells;

        Dye Now => pair?.Dye ?? dye;

        public DyeDrawer(Mirror mirror, Dye dye, Transform parent)
            : base(mirror, dye.Name, parent)
        {
            this.dye = dye;
            foreach (var p in Pairs.All)
                if (p.One == dye)
                    pair = new PairSwitch(mirror, p, Box, () => Show(false));
            row = SideRow.Make("Colours", Box);
            row.Fill(0, pair != null ? PairSwitch.High + 6 : 0);
            gems = new Jewel[dye.Colours.Length];
            cells = new RectTransform[gems.Length];
            for (int i = 0; i < gems.Length; i++)
            {
                int colour = dye.Colours[i];
                cells[i] = (RectTransform)Ui.Bare("Colour", row.Content, () => mirror.Colour(Now, colour)).transform;
                var g = gems[i] = Ui.Group("Stone", cells[i]).gameObject.AddComponent<Jewel>();
                g.raycastTarget = false;
                g.color = ToUnity.Color(colour);
                g.rectTransform.sizeDelta = Vector2.one * 36;
            }
        }

        public override void Fit(float high)
        {
            if (pair != null)
                high -= PairSwitch.High + 6;
            int across = (int)((Hud.Points - 30) / Across),
                rows = Mathf.Clamp((gems.Length + across - 1) / across, 1, Mathf.Max(1, (int)(high / Least)));
            across = (gems.Length + rows - 1) / rows;
            float tall = Mathf.Min(52, high / rows),
                x = row.Fit(across * Across),
                y = (high - tall * rows) / 2;
            for (int i = 0; i < gems.Length; i++)
                cells[i].Put(x + i % across * Across, y + i / across * tall, Across, tall);
        }

        public override void Show(bool fresh)
        {
            pair?.Show();
            int have = Mirror.Looks[Now];
            for (int i = 0; i < gems.Length; i++)
            {
                bool on = Now.Colours[i] == have;
                gems[i].Picked = on;
                if (on)
                    row.Reach(cells[i].anchoredPosition.x, cells[i].anchoredPosition.x + Across, !fresh);
            }
        }
    }
}
