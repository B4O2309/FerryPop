using UnityEngine;
using UnityEngine.UI;

namespace FerryPop
{
    public sealed class ParkingSlotView : MonoBehaviour
    {
        public RawImage pad;
        public Texture2D available;
        public Texture2D inactive;
        public RawImage hint;
        public void SetAccess(bool open, bool empty)
        {
            pad.enabled = open || empty;
            pad.texture = open ? available : inactive;
            hint.enabled = false;
        }
    }
}
