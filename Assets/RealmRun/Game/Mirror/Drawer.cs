using UnityEngine;

namespace RealmRun
{
    /// <summary>What lies open under one word of the mirror's page: a row of things, colours or slides.</summary>
    abstract class Drawer
    {
        protected readonly Mirror Mirror;
        public readonly RectTransform Box;

        protected Drawer(Mirror mirror, string name, Transform parent)
        {
            Mirror = mirror;
            Box = Ui.Group(name, parent).Fill();
        }

        /// <summary>Lays it out for this much room from top to bottom.</summary>
        public abstract void Fit(float high);

        /// <summary>Shows how he looks now. Fresh: it has only just been opened.</summary>
        public abstract void Show(bool fresh);
    }
}
