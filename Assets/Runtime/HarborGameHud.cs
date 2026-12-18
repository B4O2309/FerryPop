using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;
using static FerryPop.HarborStyle;

namespace FerryPop
{
    public sealed partial class HarborGame
    {
        const string HudInk="19375A", HudPaper="FFFEF8", HudTeal="087E80";
        Text stageNumber;
        RawImage volumeMark;

        // Keep the prefab hit targets and draw smaller symbols inside them. The
        // button rectangles are also the destinations of the flying rewards.
        void BuildHud()
        {
            BuildManifest();
            BuildToolbar();
            SetSpeakerIcon();
        }

        void BuildManifest()
        {
            var header=(RectTransform)heading.transform.parent;
            Place(header,450,74,900,148);
            header.Find("Crest").gameObject.SetActive(false);
            var paper=Panel(header,"Manifest",0,0,900,148,0,HudPaper);
            paper.transform.SetAsFirstSibling();
            Panel(paper.transform,"Edge",0,75,900,3,0,HudInk,.18f);
            Panel(paper.transform,"Left divider",-317,0,2,70,0,"D0DFE3");
            Panel(paper.transform,"Right divider",317,0,2,70,0,"D0DFE3");

            Place(hud.levels,-375,0,110,112);
            hud.levels.GetComponent<RawImage>().enabled=false;
            for (int row=0;row<2;row++)
                for (int column=0;column<2;column++)
                    Panel(hud.levels,"Pier",column*27-13.5f,row*27-13.5f,21,21,6,HudInk);

            Place(speaker.rectTransform,375,0,110,112);
            speaker.enabled=false;
            volumeMark=Symbol(speaker.transform,"Volume",Mark.Sound,HudInk);

            // Align the pier name and the progress track to separate columns.
            stageNumber=Label(header,"Stage number","",heading.font,-119,-33,336,40,26,HudTeal,
                TextAnchor.MiddleLeft);
            Place(heading.rectTransform,-119,20,336,67);
            Type(heading,45,HudInk,TextAnchor.MiddleLeft);
            Place(count.rectTransform,181,-15,208,60);
            Type(count,37,HudInk);
            var track=header.Find("Progress").GetComponent<RawImage>();
            Place(track.rectTransform,181,27,202,16);
            Skin(track,8,"D5E5E9");
            progressWidth=track.rectTransform.sizeDelta.x;
            Place(progress.rectTransform,181-progressWidth*.5f,27,progressWidth,16);
            progress.rectTransform.pivot=new Vector2(0,.5f);
            Skin(progress,8,HudTeal);
            // Combo text is the only text drawn directly over the painted scene.
            popup.fontSize=popup.resizeTextMaxSize=46;
            foreach (var effect in popup.GetComponents<Shadow>())
            {
                effect.enabled=effect is Outline;
                effect.effectColor=Hex(HudInk);
                effect.effectDistance=new Vector2(2,-2);
            }
        }

        void SetHudDestination()
        {
            stageNumber.text=testing ? $"THỬ MÀN {Level.id:00}" : $"MÀN {Level.id:00}";
            heading.text=Level.title;
        }

        void SetSpeakerIcon()
        {
            volumeMark.texture=Glyph(sound.Enabled ? Mark.Sound : Mark.Muted);
            volumeMark.color=Hex(sound.Enabled ? HudInk : "667B8C");
        }

        void BuildToolbar()
        {
            // The last row of the largest board extends down to y=1270.
            // Use the existing control layer, above the board and below HUD text.
            var toolbar=hud.origin.Find("Cloud controls").GetComponent<RawImage>();
            Place(toolbar.rectTransform,450,1480,900,240);
            Skin(toolbar,0,HudPaper);
            var strip=Panel(toolbar.transform,"Guidance",0,-162,900,84,0,HudInk);
            Panel(strip.transform,"Left divider",-322,0,2,38,0,"FFFFFF",.24f);
            Panel(strip.transform,"Right divider",322,0,2,38,0,"FFFFFF",.24f);
            notePanel.enabled=false;
            Place(notePanel.rectTransform,450,1318,630,80);
            Place(note.rectTransform,0,0,604,67);
            note.font=Resources.Load<Font>("Fonts/NunitoBold") ?? heading.font;
            Type(note,31,"FFFFFF");

            hud.hint.GetComponentInChildren<RawImage>().enabled=false;
            hud.restart.GetComponentInChildren<RawImage>().enabled=false;
            Symbol(hud.hint,"Hint mark",Mark.Hint,"FFCF54");
            Symbol(hud.restart,"Replay mark",Mark.Restart,"FFFFFF");

            StyleBooster(hud.undo);
            StyleBooster(hud.shuffle);
            StyleBooster(hud.reserve);
            StyleBooster(hud.magnet);
        }

        static void StyleBooster(RectTransform button)
        {
            var icon=button.GetChild(0) as RectTransform;
            Place(icon,0,-15,146,125);
            var title=button.Find("Label").GetComponent<Text>();
            Place(title.rectTransform,0,68,200,48);
            Type(title,30,HudInk);

            var badge=button.Find("Uses").GetComponent<RawImage>();
            var rim=Panel(button,"Badge rim",49,-58,62,62,31,HudPaper);
            rim.transform.SetSiblingIndex(badge.transform.GetSiblingIndex());
            Place(badge.rectTransform,49,-58,54,54);
            Skin(badge,27,HudInk);
        }

        // Single-colour utility symbols distinguish navigation from the four
        // painted boosters. Rasterize only once, at twice their display size.
        enum Mark { Sound, Muted, Hint, Restart }
        static readonly Texture2D[] marks=new Texture2D[4];

        static RawImage Symbol(Transform button,string name,Mark mark,string ink)
        {
            var graphic=Group(button,name,0,0,64,64).gameObject.AddComponent<RawImage>();
            graphic.texture=Glyph(mark);
            graphic.color=Hex(ink);
            graphic.raycastTarget=false;
            return graphic;
        }

        static Texture2D Glyph(Mark mark)
        {
            int index=(int)mark;
            if (marks[index]) return marks[index];
            const int side=128;
            var map=new Texture2D(side,side,TextureFormat.RGBA32,true)
            {
                name=mark.ToString(), wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Trilinear
            };
            var pixels=new Color32[side*side];
            for (int i=0;i<pixels.Length;i++)
            {
                float x=(i%side+.5f)*.5f-32, y=32-(i/side+.5f)*.5f;
                float distance=SymbolDistance(mark,mark==Mark.Hint ? Mathf.Abs(x) : x,y);
                byte alpha=(byte)(255*Mathf.Clamp01(.5f-distance));
                pixels[i]=new Color32(255,255,255,alpha);
            }
            map.SetPixels32(pixels);
            map.Apply(true,true);
            return marks[index]=map;
        }

        static float SymbolDistance(Mark mark,float x,float y)
        {
            float Stroke(float ax,float ay,float bx,float by,float width)
            {
                var v=new Vector2(bx-ax,by-ay);
                var p=new Vector2(x-ax,y-ay);
                return (p-v*Mathf.Clamp01(Vector2.Dot(p,v)/v.sqrMagnitude)).magnitude-width*.5f;
            }
            if (mark==Mark.Restart)
            {
                float arc=Mathf.Abs(new Vector2(x,y).magnitude-20)-3.25f;
                if (x<0 && y>-7 && y<10) arc=20;
                float head=Mathf.Min(Stroke(-19,-21,-19,-6,6),Stroke(-19,-6,-5,-6,6));
                return Mathf.Min(head,Mathf.Min(arc,Stroke(-17,10,-16,12,6)));
            }
            if (mark==Mark.Hint)
            {
                float bulb=new Vector2(x,y+4).magnitude-13;
                bulb=Mathf.Min(bulb,Stroke(0,4,0,8,14));
                bulb=Mathf.Min(bulb,Stroke(-5,20,5,20,4.5f));
                bulb=Mathf.Min(bulb,Stroke(-2,26,2,26,3.5f));
                float rays=Mathf.Min(Stroke(0,-24,0,-29,4.5f),Stroke(20,-4,25,-4,4.5f));
                return Mathf.Min(bulb,Mathf.Min(rays,Stroke(14,-18,18,-22,4.5f)));
            }
            float cone=Mathf.Max(Mathf.Abs(y)-21-x*.78f,Mathf.Max(x+3,-19-x));
            float body=Mathf.Min(cone,Stroke(-18,-4,-18,4,12));
            if (mark==Mark.Muted)
                return Mathf.Min(body,Mathf.Min(Stroke(7,-8,23,8,5.5f),Stroke(7,8,23,-8,5.5f)));
            float radius=new Vector2(x+4,y).magnitude;
            float waves=Mathf.Min(Mathf.Abs(radius-15),Mathf.Abs(radius-26))-2.9f;
            return Mathf.Min(body,Mathf.Max(waves,Mathf.Abs(y)-(x+4)*1.08f));
        }
    }
}
