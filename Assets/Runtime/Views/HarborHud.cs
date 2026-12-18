using UnityEngine;
using UnityEngine.UI;

namespace FerryPop
{
    public sealed class HarborHud : MonoBehaviour
    {
        [Header("Portrait canvas")]
        public RectTransform origin, world, spray;
        public RectTransform levels, hint, restart;
        [Header("Boosters")]
        public RectTransform undo, shuffle, reserve, magnet;
        [Header("Status")]
        public RawImage speaker;
        public Texture2D audible, muted;
        public Text heading, count, note, toast;
        public RawImage notePanel, progress;
        [Header("Board")]
        public DockView dock;
        public FerryView ferry;
        public CarView car;
        public ParkingSlotView slot;
        public RawImage obstacle;
        [Header("Dialogs")]
        public LevelPicker picker;
        public ResultView victory, defeat;
        [Header("Effect pool")]
        public RawImage sparkle, puff, ripple, confetti, flare, streamer, balloon;
    }
}
