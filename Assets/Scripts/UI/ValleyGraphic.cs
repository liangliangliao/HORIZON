using UnityEngine;
using UnityEngine.UI;

namespace Horizon.UI
{
    // Crop the sides on tall phones. Fade into the foreground without
    // stretching the traveller or drawing the diorama through the image.
    public sealed class ValleyGraphic : MaskableGraphic
    {
        public const float Ledge=.195f;
        public float SafeFraction=1;
        public Texture2D Landscape;
        public override Texture mainTexture { get { return Landscape != null ? Landscape : base.mainTexture; } }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (Landscape == null) return;
            Rect r = rectTransform.rect;
            float aspect = r.width / Mathf.Max(1, r.height) * Landscape.height / Landscape.width;
            float width = Mathf.Min(1, aspect), height = Mathf.Min(1, 1 / Mathf.Max(aspect, 0.01f));
            float[] stops = { 0, 0.09f, 0.19f, 0.6f, 1 };
            float[] opacity = { 0, 0.36f, 1, 1, 0.86f };
            for (int i = 0; i < stops.Length; i++)
            {
                float v = stops[i], y = r.yMin + r.height * v;
                Color tint = color;
                tint.a *= opacity[i];
                for (int j = 0; j < 2; j++)
                    mesh.AddVert(new Vector2(j == 0 ? r.xMin : r.xMax, y), tint,
                        new Vector2(0.5f + (j - 0.5f) * width, Mathf.Clamp01(Ledge + (v - Ledge*SafeFraction) * height)));
                if (i == 0) continue;
                int n = i * 2;
                mesh.AddTriangle(n - 2, n, n + 1);
                mesh.AddTriangle(n - 2, n + 1, n - 1);
            }
        }
    }
}
