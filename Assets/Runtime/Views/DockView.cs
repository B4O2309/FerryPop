using UnityEngine;

namespace FerryPop
{
    public sealed class DockView : MonoBehaviour
    {
        [Tooltip("The centre and extent of the playable area, relative to the dock centre.")]
        public RectTransform grid;
        public RectTransform exit;
        public Vector2 maxCell = new Vector2(220,238);
        [Range(.65f,1.2f)] public float vehicleScale = 1f;
    }
}
