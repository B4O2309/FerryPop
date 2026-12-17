using UnityEngine;
using UnityEngine.UI;

namespace FerryPop
{
    [RequireComponent(typeof(RawImage))]
    public sealed class CarView : MonoBehaviour
    {
        [Tooltip("Same order as LevelData.Colors. R B Y G P O")]
        public Texture2D[] paint;
        public Color blockedTint = new Color32(186,194,217,255);
        public RawImage SetPaint(char key)
        {
            var image = GetComponent<RawImage>();
            image.texture = paint[LevelData.Colors.IndexOf(key)];
            return image;
        }
    }
}
