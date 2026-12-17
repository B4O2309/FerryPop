using UnityEngine;

namespace FerryPop
{
    public sealed class DockView : MonoBehaviour
    {
        [Tooltip("The centre and extent of the playable area, relative to the dock centre.")]
        public RectTransform grid;
        [Tooltip("Centreline of the open space below all seven berths.")]
        public RectTransform exit;
        [Range(.1f,.49f)] public float turnRadius = .44f;
        public Vector2 maxCell = new Vector2(220,238);
        [Range(.65f,1.2f)] public float vehicleScale = 1f;
    }
}
