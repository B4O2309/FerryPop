using UnityEngine;
using UnityEngine.UI;

namespace FerryPop
{
    [RequireComponent(typeof(RawImage))]
    public sealed class CarView : MonoBehaviour
    {
        [Tooltip("UV rectangles in LevelData.Colors order (R B Y G P O). Origin at bottom left.")]
        public Rect[] frames;
        public Color blockedTint = new Color32(237,235,240,255);
        [Range(.75f,1.5f)] public float heightRatio = 1.1f;
        public RawImage SetPaint(char key)
        {
            var image = GetComponent<RawImage>();
            image.uvRect = frames[LevelData.Colors.IndexOf(key)];
            return image;
        }
    }
}
