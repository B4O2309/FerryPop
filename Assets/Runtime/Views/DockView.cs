using UnityEngine;

namespace FerryPop
{
    public sealed class DockView : MonoBehaviour
    {
        [Tooltip("The centre and extent of the playable area, relative to the dock centre.")]
        public RectTransform grid;
        [Tooltip("Centre of the common road that connects all exits to the ferry.")]
        public RectTransform exit;
        [Range(52f,96f)] public float roadWidth = 82;
        public Vector2 maxCell = new Vector2(220,238);
        [Range(.65f,1.2f)] public float vehicleScale = 1f;
    }
}
