using UnityEngine;
using UnityEngine.UI;

namespace FerryPop
{
    [RequireComponent(typeof(RawImage))]
    public sealed class CarView : MonoBehaviour
    {
        [Tooltip("Nose up, UVs in LevelData.Colors order (R B Y G P O). Origin at bottom left.")]
        public Rect[] frames;
        public Color blockedTint = new Color32(237,235,240,255);
        [Range(.75f,1.5f)] public float heightRatio = 1.07f;
        [Tooltip("Fraction of the tightest board cell or ferry berth used by a car.")]
        [Range(.65f,1f)] public float footprint = .98f;

        public Vector2 Fit(Vector2 available)
        {
            float width = Mathf.Min(available.x, available.y / heightRatio) * footprint;
            return new Vector2(width, width * heightRatio);
        }

        // One size for the entire turn, including restored tray cars on undo.
        public Vector2 SizeFor(Vector2 cellSize, FerryView ferry)
        {
            var limit = cellSize;
            var bays = ferry.berths;
            for (int i = 0; i < bays.Length; i++)
            {
                if (!bays[i].gameObject.activeSelf) continue;
                limit = Vector2.Min(limit, bays[i].rect.size);
                if (i > 0) limit.x = Mathf.Min(limit.x, ferry.LocalBay(i).x - ferry.LocalBay(i - 1).x);
            }
            return Fit(limit);
        }

        public RawImage SetPaint(char key)
        {
            var image = GetComponent<RawImage>();
            image.uvRect = frames[LevelData.Colors.IndexOf(key)];
            return image;
        }
    }
}
