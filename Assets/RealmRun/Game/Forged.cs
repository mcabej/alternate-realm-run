using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>A piece of the screens drawn by Forged.shader: a steel plate, a slanted bar, a life, or the main button.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class Forged : MaskableGraphic
    {
        public enum Shape
        {
            Plate,
            Bar,
            Life,
            Gate,
        }

        static Material forged;
        static Texture grain;
        Shape shape;
        float part = 1,
            was,
            bright;
        Color shine = Color.white;
        int marks;

        public Shape Kind
        {
            set
            {
                shape = value;
                SetVerticesDirty();
            }
        }

        /// <summary>How full it is, 0 to 1.</summary>
        public float Part
        {
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Abs(part - value) < 0.0005f)
                    return;
                part = value;
                SetVerticesDirty();
            }
        }

        /// <summary>How full it was a moment ago. What is between the two shows pale.</summary>
        public float Was
        {
            set
            {
                if (Mathf.Abs(was - value) < 0.0005f)
                    return;
                was = value;
                SetVerticesDirty();
            }
        }

        /// <summary>How strongly its seam glows.</summary>
        public float Bright
        {
            set
            {
                if (Mathf.Abs(bright - value) < 0.005f)
                    return;
                bright = value;
                SetVerticesDirty();
            }
        }
        public Color Light
        {
            set
            {
                if (shine == value)
                    return;
                shine = value;
                SetVerticesDirty();
            }
        }

        /// <summary>Into how many parts a bar is split.</summary>
        public int Marks
        {
            set
            {
                marks = value;
                SetVerticesDirty();
            }
        }

        public override Material defaultMaterial =>
            forged != null ? forged : forged = new Material(Resources.Load<Shader>("Forged")) { hideFlags = HideFlags.HideAndDontSave };
        public override Texture mainTexture => grain != null ? grain : grain = Resources.Load<Texture2D>("Textures/Tiles/Deck");

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var box = rectTransform.rect;
            Vector2 middle = box.center,
                half = box.size / 2;
            float room =
                shape == Shape.Bar ? 6
                : shape == Shape.Life ? 9
                : 14; // for the shadow and the glow around it
            var how = new Vector4(part, was, bright, (int)shape);
            var lit = new Vector4(shine.r, shine.g, shine.b, marks);
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector2(i == 0 || i == 3 ? -1 : 1, i < 2 ? -1 : 1) * (half + Vector2.one * room);
                mesh.AddVert(
                    new UIVertex
                    {
                        position = middle + at,
                        color = color,
                        uv0 = new Vector4(at.x, at.y, half.x, half.y),
                        uv1 = how,
                        uv2 = lit,
                    }
                );
            }
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
        }
    }

    /// <summary>Gives words a sheen from top to bottom and leans them forwards.</summary>
    sealed class Etch : BaseMeshEffect
    {
        public Color Low = Color.white;
        public float Lean;

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount == 0)
                return;
            var v = new UIVertex();
            float size = ((Text)graphic).fontSize * 0.7f;
            for (int i = 0; i + 3 < mesh.currentVertCount; i += 4) // one letter at a time, so each line has its own sheen
            {
                float low = float.MaxValue;
                for (int k = 0; k < 4; k++)
                {
                    mesh.PopulateUIVertex(ref v, i + k);
                    low = Mathf.Min(low, v.position.y);
                }
                for (int k = 0; k < 4; k++)
                {
                    mesh.PopulateUIVertex(ref v, i + k);
                    float up = v.position.y - low;
                    v.color = Color.Lerp(Low, Color.white, Mathf.Clamp01(up / size)) * (Color)v.color;
                    v.position.x += up * Lean;
                    mesh.SetUIVertex(v, i + k);
                }
            }
        }
    }
}
