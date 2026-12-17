using UnityEngine;

namespace FerryPop
{
    public sealed class FerryView : MonoBehaviour
    {
        [Tooltip("Slot centres in order from left to right, direct children of the ferry.")]
        public RectTransform[] berths;
        [Min(16)] public float parkedWidth = 76;
        [Header("Flight")]
        public RectTransform leftRotor, rightRotor;
        [Min(0)] public float idleDegreesPerSecond = 155;
        [Min(0)] public float takeoffDegreesPerSecond = 630;

        float angle, lift, velocity;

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
