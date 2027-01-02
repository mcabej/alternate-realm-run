using UnityEngine;

namespace RealmRun
{
    /// <summary>Makes the materials everything is drawn with. Whoever asks for one destroys it.</summary>
    static class Materials
    {
        /// <summary>A finish with a picture from Textures on it, or with none.</summary>
        public static Material Of(Finish finish, string picture)
        {
            var m = Copy("Figure");
            if (picture != null)
            {
                m.mainTexture = Resources.Load<Texture2D>("Textures/" + picture);
                if (m.mainTexture == null)
                    Debug.LogError($"There is no picture called {picture} in Textures");
            }
            m.SetFloat("_Alpha", (float)finish.Alpha);
            m.SetFloat("_Rim", finish.Rim);
            m.SetFloat("_Fire", finish.Fire);
            m.SetFloat("_Lift", finish.Lift);
            m.SetFloat("_Beacon", finish.Beacon);
            m.SetColor("_Shade", ToUnity.Color(finish.Shade));
            m.SetColor("_Edge", ToUnity.Color(finish.Edge));
            return m;
        }

        /// <summary>One of the pictures in Light.shader.</summary>
        public static Material Light(LightKind kind, int queue)
        {
            var m = Copy("Light");
            m.SetFloat("_Kind", (int)kind);
            m.renderQueue = queue;
            return m;
        }

        /// <summary>What anything leaves on the floor.</summary>
        public static Material Shadow()
        {
            var m = new Material(Resources.Load<Material>("Shadow")) { enableInstancing = true };
            m.SetVector("_FogRange", new Vector4((float)Look.FogStart, (float)Look.ViewDistance));
            return m;
        }

        /// <summary>For a picture of somebody by himself: the plain light without the mist, and no torch near. picture: from Textures.</summary>
        public static Material Studio(string picture)
        {
            var m = Copy("Figure");
            m.enableInstancing = false;
            m.mainTexture = Resources.Load<Texture2D>("Textures/" + picture);
            m.SetColor("_Shade", new Color(0.96f, 0.98f, 1.08f));
            m.SetFloat("_Fire", 0.45f);
            m.SetVector("_FogRange", new Vector4(900, 1000));
            m.SetVector("_Torch", new Vector4(50, 50, 10));
            return m;
        }

        // Of a saved material, or a build leaves out the shader for many at once. It knows about the mist and the torches
        static Material Copy(string look)
        {
            var m = new Material(Resources.Load<Material>(look)) { enableInstancing = true };
            m.SetVector("_FogColor", ToUnity.Color(Palette.Mist));
            m.SetVector("_FogRange", new Vector4((float)Look.FogStart, (float)Look.ViewDistance));
            m.SetVector("_Torch", new Vector4((float)Torches.Out, (float)Torches.Up, (float)Torches.Apart));
            return m;
        }
    }
}
