using UnityEngine;

namespace FerryPop
{
    internal static class Ui
    {
        public static readonly Color Gold = Hex("ffdb3c");
        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.white;

        public static void Pos(RectTransform r, float x, float y) => r.anchoredPosition = new Vector2(x,-y);
        public static void Scale(Transform t, float s) => t.localScale = new Vector3(s,s,1);
        public static RectTransform Group(Transform parent, string name, float x=0, float y=0, float w=0, float h=0)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(w,h);
            Pos(rect,x,y);
            return rect;
        }

    }
}
