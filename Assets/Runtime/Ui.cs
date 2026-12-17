using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FerryPop
{
    // Positions are relative to the parent's centre, with positive Y down.
    internal sealed class Ui
    {
        public static readonly Color Navy = Hex("133b63");
        public static readonly Color Cream = Hex("fff9dc");
        public static readonly Color Gold = Hex("ffdb3c");
        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.white;
        public readonly RectTransform Root;
        readonly Font title = Resources.Load<Font>("Fonts/NunitoBlack");
        readonly Font text = Resources.Load<Font>("Fonts/NunitoBold");
        readonly Dictionary<string, Texture2D> art = new Dictionary<string, Texture2D>();
        readonly Sprite frame;

        public Ui(Transform host)
        {
            var canvas = new GameObject("Portrait", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(host, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(900, 1600);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Root = Group(canvas.transform, "Harbor", -450, -800);
            const int s = 64;
            var mask = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i=0; i<s; i++)
                for (int j=0; j<s; j++)
                {
                    float alpha = Mathf.Clamp01(31.5f - new Vector2(i-31.5f, j-31.5f).magnitude);
                    mask.SetPixel(i, j, new Color(1,1,1,alpha));
                }
            mask.Apply(false,true);
            frame = Sprite.Create(mask, new Rect(0,0,s,s), Vector2.one*.5f, 100, 0,
                SpriteMeshType.FullRect, new Vector4(31,31,31,31));
        }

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

        public Texture2D Texture(string name)
        {
            if (!art.TryGetValue(name,out var t))
            {
                t = Resources.Load<Texture2D>("Art/" + (name.Length == 1 ? "Cars/" : "Harbor/") + name);
                if (!t) throw new System.InvalidOperationException("Missing art: " + name);
                art.Add(name,t);
            }
            return t;
        }

        public RawImage Picture(Transform parent, string name, float x, float y, float w, float h)
        {
            var img = Group(parent,name,x,y,w,h).gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            img.texture = Texture(name);
            return img;
        }

        public Image Box(Transform parent, float x, float y, float w, float h, Color color, float radius=31)
        {
            var img = Group(parent,"Panel",x,y,w,h).gameObject.AddComponent<Image>();
            img.sprite = frame;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 31 / radius;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public Text Label(Transform parent, string value, float x, float y, float width, int size,
                          Color color, bool border=false, bool heavy=true)
        {
            var label = Group(parent,"Label",x,y,width,size*1.75f).gameObject.AddComponent<Text>();
            label.font = heavy ? title : text;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.fontSize = size;
            label.color = color;
            label.resizeTextForBestFit = true;
            label.resizeTextMaxSize = size;
            label.resizeTextMinSize = Mathf.Min(size,22);
            label.alignByGeometry = true;
            label.supportRichText = false;
            label.text = value;
            if (border)
            {
                var outline = label.gameObject.AddComponent<Outline>();
                outline.effectColor = Navy;
                outline.effectDistance = new Vector2(3.2f,-3.2f);
                var shadow = label.gameObject.AddComponent<Shadow>();
                shadow.effectColor = Navy;
                shadow.effectDistance = new Vector2(0,-3);
            }
            return label;
        }
    }
}
