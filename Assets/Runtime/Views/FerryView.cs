using UnityEngine;
using UnityEngine.UI;

namespace FerryPop
{
    public sealed class FerryView : MonoBehaviour
    {
        [Tooltip("Slot centres in order from left to right, direct children of the ferry.")]
        public RectTransform[] berths;
        public RawImage hull;
        public Texture2D garden;
        [Range(1,1.3f)] public float maxBerthScale = 1.3f;
        [Header("Flight")]
        public RectTransform leftRotor, rightRotor;
        [Min(0)] public float idleDegreesPerSecond = 155;
        [Min(0)] public float takeoffDegreesPerSecond = 630;

        float angle, lift, velocity;

        // Called once on a fresh prefab instance. The seven original anchors
        // supply the reference pitch and size, never the game's capacity.
        internal void Arrange(Puzzle puzzle, bool compact, bool tallGarden)
        {
            int count = puzzle.Capacity;
            // Allow room for the grid plus a transverse lane above row one.
            int span = Mathf.Max(count, Mathf.Max(puzzle.Width, puzzle.Height + 1));
            float scale = Mathf.Clamp((float)berths.Length / span, 1, maxBerthScale);
            Vector2 size = berths[0].sizeDelta * scale;
            float pitch = (LocalBay(1).x - LocalBay(0).x) * scale;
            float y = LocalBay(0).y + (compact ? 20 : berths[0].sizeDelta.y * .5f) * (scale - 1);
            for (int i = 0; i < berths.Length; i++)
            {
                berths[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                berths[i].sizeDelta = size;
                Ui.Pos(berths[i], (i - (count - 1) * .5f) * pitch, y);
            }
            if (!compact) return;

            hull.texture = garden;
            var rect = hull.rectTransform;
            float top = rect.anchoredPosition.y + rect.sizeDelta.y * .5f;
            float height = tallGarden ? 1152 : 1132;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
            rect.anchoredPosition = new Vector2(0, top - height * .5f);
            float socket = top - height * .1225f;
            leftRotor.anchoredPosition = new Vector2(leftRotor.anchoredPosition.x, socket);
            rightRotor.anchoredPosition = new Vector2(rightRotor.anchoredPosition.x, socket);
        }

        public void TouchDown()
        {
            // A toy landing compresses the airship's suspension, then it settles.
            velocity = Mathf.Min(velocity + 195f, 260f);
        }

        public float Fly(float delta, float launch)
        {
            angle = Mathf.Repeat(angle + Mathf.Lerp(idleDegreesPerSecond,
                takeoffDegreesPerSecond, launch) * delta, 360);
            leftRotor.localRotation = Quaternion.Euler(0, 0, angle);
            rightRotor.localRotation = Quaternion.Euler(0, 0, 60 - angle);

            // Analytic damped spring, stable during long mobile frames.
            const float frequency = 18f, damping = 10f;
            float f = Mathf.Exp(-damping * delta);
            float sin = Mathf.Sin(frequency * delta), cos = Mathf.Cos(frequency * delta);
            float b = (velocity + damping * lift) / frequency;
            velocity = f * (velocity * cos - (frequency * lift + damping * b) * sin);
            lift = f * (lift * cos + b * sin);
            return lift;
        }

        public Vector2 LocalBay(int i)
        {
            Vector2 p = berths[i].anchoredPosition;
            return new Vector2(p.x,-p.y);
        }
    }
}
