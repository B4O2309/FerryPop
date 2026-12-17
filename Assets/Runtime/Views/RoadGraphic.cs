using UnityEngine;
using UnityEngine.UI;

namespace FerryPop
{
    // A short-lived cloud wake, never a fixed link to any of the seven berths.
    internal sealed class RoadGraphic : MaskableGraphic
    {
        DeckPath path;
        bool hint;

        public static RoadGraphic Create(RectTransform parent)
        {
            var rect = Ui.Group(parent, "Cloud guide", 450, 800, 900, 1600);
            var graphic = rect.gameObject.AddComponent<RoadGraphic>();
            graphic.raycastTarget = false;
            return graphic;
        }

        public void Draw(DeckPath curve, bool isHint)
        {
            if (curve == path && hint == isHint) return;
            path = curve;
            hint = isHint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            if (path == null) return;
            int count = Mathf.Max(1, Mathf.RoundToInt(path.Length / 34));
            Color32 core = hint ? new Color32(255,226,100,255) : new Color32(243,255,255,255);
            Color32 aura = hint ? new Color32(255,198,66,152) : new Color32(117,234,255,160);
            for (int i = 1; i <= count; i++)
            {
                float t = (float)i / count;
                Vector2 p = path.Sample(t * path.Length, out _);
                var center = new Vector2(p.x-450, 800-p.y);
                float size = 7 + 3 * t;
                Disk(vertices, center, size*2.2f, aura, 0);
                Disk(vertices, center, size, core, 215);
                if (i != count) continue;
                // Scalloped cloud at the edge of the shared loading area.
                Disk(vertices, center + new Vector2(-13, 0), 10, core, 230);
                Disk(vertices, center + new Vector2(13, 0), 10, core, 230);
                Disk(vertices, center + new Vector2(0, 5), 15, core, 230);
            }
        }

        static void Disk(VertexHelper v, Vector2 center, float radius, Color32 color, byte edge)
        {
            const int steps = 16;
            int k = v.currentVertCount;
            v.AddVert(center, color, Vector2.zero);
            color.a = edge;
            for (int j = 0; j < steps; j++)
            {
                float angle = j * (2 * Mathf.PI / steps);
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                v.AddVert(center + offset * radius, color, Vector2.zero);
                v.AddTriangle(k, k + j + 1, k + (j + 1) % steps + 1);
            }
        }
    }
}
