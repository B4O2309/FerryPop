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
        RawImage toolbar;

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
            toolbar=hud.origin.Find("Cloud controls").GetComponent<RawImage>();
            Place(toolbar.rectTransform,450,1470,900,260);
            Face(toolbar,"Console");
            // Only an urgent warning or short-lived action feedback uses this space.
            Place(notePanel.rectTransform,450,1324,620,66);
            Skin(notePanel,33,HudInk,.96f);
            notePanel.gameObject.SetActive(false);
            Place(note.rectTransform,0,0,580,60);
            note.font=Resources.Load<Font>("Fonts/NunitoBold") ?? heading.font;
            Type(note,31,"FFFFFF");
            var replay=hud.restart;
            var icon=replay.GetComponentInChildren<RawImage>();
            Place(icon.rectTransform,0,-15,120,120);
            Face(icon,"Restart");
            Label(replay,"Label","Chơi lại",heading.font,0,68,150,47,30,HudInk);

            StyleBooster(hud.undo);
            StyleBooster(hud.shuffle);
            StyleBooster(hud.reserve);
            StyleBooster(hud.magnet);
        }

        static void StyleBooster(RectTransform button)
        {
            var icon=button.GetChild(0) as RectTransform;
            Place(icon,0,-15,150,129);
            var title=button.Find("Label").GetComponent<Text>();
            Place(title.rectTransform,0,68,164,47);
            Type(title,30,HudInk);
            var badge=button.Find("Uses").GetComponent<RawImage>();
            Place(badge.rectTransform,50,-58,66,66);
        }
    }
}
