using UnityEngine;

namespace FerryPop
{
    public sealed class FerryView : MonoBehaviour
    {
        [Tooltip("Slot centres in order from left to right, direct children of the ferry.")]
        public RectTransform[] berths;
        [Min(16)] public float parkedWidth = 88;
        public Vector2 LocalBay(int i)
        {
            Vector2 p = berths[i].anchoredPosition;
            return new Vector2(p.x,-p.y);
        }
    }
}
