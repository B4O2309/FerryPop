using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;

namespace FerryPop
{
    internal static class HarborStyle
    {
        public static void Place(RectTransform rect,float x,float y,float w,float h)
        {
            Pos(rect,x,y);
            rect.sizeDelta=new Vector2(w,h);
        }

        public static void Face(RawImage image,string name)
        {
            image.texture=Resources.Load<Texture2D>("Art/Harbor/"+name);
            image.uvRect=new Rect(0,0,1,1);
            image.color=Color.white;
            image.raycastTarget=false;
        }

        // A small contact shadow keeps white lettering legible on enamel.
        public static void Emboss(Text label,string color,float depth)
        {
            var shadow=label.GetComponent<Shadow>();
            if (!shadow || shadow is Outline) shadow=label.gameObject.AddComponent<Shadow>();
            shadow.enabled=true;
            Color tint=Hex(color);
            tint.a=.85f;
            shadow.effectColor=tint;
            shadow.effectDistance=new Vector2(0,-depth);
        }

        public static RawImage Panel(Transform parent,string name,float x,float y,float w,float h,
            float radius,string hex,float opacity=1)
        {
            var image=Group(parent,name,x,y,w,h).gameObject.AddComponent<RawImage>();
            Skin(image,radius,hex,opacity);
            return image;
        }

        public static void Skin(RawImage image,float radius,string hex,float opacity=1)
        {
            image.texture=null;
            image.material=null;
            image.raycastTarget=false;
            var color=Hex(hex);
            color.a=opacity;
            image.color=color;
            var edge=image.GetComponent<PanelCorners>();
            if (!edge && radius>0) edge=image.gameObject.AddComponent<PanelCorners>();
            if (edge) edge.Radius=radius;
        }

        public static void Type(Text text,int size,string hex,TextAnchor alignment=TextAnchor.MiddleCenter)
        {
            foreach (var outline in text.GetComponents<Shadow>()) outline.enabled=false;
            text.fontSize=size;
            text.resizeTextForBestFit=true;
            text.resizeTextMinSize=Mathf.Min(16,size);
            text.resizeTextMaxSize=size;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;
            text.verticalOverflow=VerticalWrapMode.Truncate;
            text.alignment=alignment;
            text.alignByGeometry=true;
            text.raycastTarget=false;
            text.color=Hex(hex);
        }

        public static Text Label(Transform parent,string name,string text,Font font,float x,float y,
            float w,float h,int size,string hex,TextAnchor alignment=TextAnchor.MiddleCenter)
        {
            var label=Group(parent,name,x,y,w,h).gameObject.AddComponent<Text>();
            label.font=font;
            label.text=text;
            Type(label,size,hex,alignment);
            return label;
        }
    }
}
