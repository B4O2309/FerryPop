using UnityEngine;
using UnityEngine.UI;

namespace FerryPop
{
    public sealed class LevelPicker : MonoBehaviour
    {
        public RectTransform card, close, previous, next;
        public Text footer;
        public RawImage[] destinations;
        public Text[] titles;
        public RawImage[] stars;
        public Texture2D regular, selected;
        public int PageSize => destinations.Length;
    }
}
