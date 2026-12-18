using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;
using static FerryPop.HarborStyle;

namespace FerryPop
{
    public sealed partial class HarborGame
    {
        const string HudInk="193867";
        Text stageNumber;

        // Keep the prefab hit targets and the award destinations independent
        // of the painted padding on the instrument panel.
        void BuildHud()
        {
            BuildManifest();
            BuildToolbar();
            SetSpeakerIcon();
        }

        void BuildManifest()
        {
            var header=(RectTransform)heading.transform.parent;
            Place(header,450,80,900,152);
            var manifest=header.Find("Crest").GetComponent<RawImage>();
            Place(manifest.rectTransform,0,0,624,148);
            Face(manifest,"Manifest");
            manifest.transform.SetAsFirstSibling();

            Place(hud.levels,-372,0,116,116);
            Face(hud.levels.GetComponent<RawImage>(),"Levels");
            Place(speaker.rectTransform,372,0,116,116);
            speaker.raycastTarget=false;

            // The porthole and the recessed gauge are baked into Manifest.
            Label(header,"Stage","MÀN",heading.font,-235,-23,70,32,21,"DEFFFF");
            stageNumber=Label(header,"Number","",heading.font,-235,10,77,54,42,"FFFFFF");
            Place(heading.rectTransform,-55,-4,239,76);
            Type(heading,42,HudInk);
            Place(count.rectTransform,170,-20,178,52);
            Type(count,33,HudInk);
            header.Find("Progress").GetComponent<RawImage>().enabled=false;
            progressWidth=154;
            progress.rectTransform.pivot=new Vector2(0,.5f);
            Place(progress.rectTransform,93,20,progressWidth,15);
            Face(progress,"Altitude");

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
            stageNumber.text=$"{Level.id:00}";
            heading.text=testing ? "Thử · "+Level.title : Level.title;
        }

        void SetSpeakerIcon()
        {
            speaker.texture=sound.Enabled?hud.audible:hud.muted;
            speaker.color=Color.white;
        }

        void BuildToolbar()
        {
            // The last car row reaches y=1270. Only the shadow may touch it.
            var toolbar=hud.origin.Find("Cloud controls").GetComponent<RawImage>();
            Place(toolbar.rectTransform,450,1435,900,328);
            Face(toolbar,"Console");
            notePanel.enabled=false;
            Place(notePanel.rectTransform,450,1328,615,70);
            Place(note.rectTransform,0,0,579,62);
            note.font=Resources.Load<Font>("Fonts/NunitoBold") ?? heading.font;
            Type(note,31,"FFFFFF");
            Utility(hud.hint,75,"Hint");
            Utility(hud.restart,825,"Restart");

            StyleBooster(hud.undo);
            StyleBooster(hud.shuffle);
            StyleBooster(hud.reserve);
            StyleBooster(hud.magnet);
        }

        static void Utility(RectTransform button,float x,string asset)
        {
            Place(button,x,1326,117,106);
            var face=button.GetComponentInChildren<RawImage>();
            Place(face.rectTransform,0,0,100,100);
            Face(face,asset);
        }

        static void StyleBooster(RectTransform button)
        {
            Place(button,button.anchoredPosition.x,1478,204,198);
            var icon=button.GetChild(0) as RectTransform;
            Place(icon,0,-15,162,139);
            var title=button.Find("Label").GetComponent<Text>();
            Place(title.rectTransform,0,66,187,46);
            Type(title,31,HudInk);
            var badge=button.Find("Uses").GetComponent<RawImage>();
            Place(badge.rectTransform,56,-59,69,69);
        }
    }
}
