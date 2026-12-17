using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FerryPop.Editor
{
    public static class PrefabChecks
    {
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("[Ferry Pop] "+message);
        }

        // A missing link should fail here instead of leaving a blank player after the build.
        [MenuItem("Ferry Pop/Tests/Prefab links")]
        public static void Run()
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/GameplayHUD.prefab");
            Require(asset,"Missing GameplayHUD.");
            var hud=asset.GetComponent<HarborHud>();
            Require(hud,"Missing HarborHud component.");
            var links=new Component[] {hud,hud.car,hud.ferry,hud.dock,hud.slot,hud.picker,hud.victory,hud.defeat};
            foreach(var component in links)
            {
                Require(component,"Missing prefab reference.");
                foreach(var field in component.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
                {
                    string owner=component.name+"."+field.Name;
                    var value=field.GetValue(component);
                    if (typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType))
                        Require((UnityEngine.Object)value,"Unassigned "+owner);
                    if (value is UnityEngine.Object[] array)
                        Require(array.All(item=>item),"Missing reference in "+owner);
                }
            }
            Require(hud.car.GetComponent<RawImage>().texture,"Missing fleet atlas.");
            var frames=hud.car.frames;
            Require(frames!=null && frames.Length==LevelData.Colors.Length,"One frame per car required.");
            for (int i=0;i<frames.Length;i++)
            {
                var r=frames[i];
                Require(r.width>0 && r.height>0 && r.xMin>=0 && r.yMin>=0 &&
                    r.xMax<=1 && r.yMax<=1,"Bad fleet UV for "+LevelData.Colors[i]);
                for (int j=0;j<i;j++) Require(!r.Overlaps(frames[j]),"Overlapping fleet UVs.");
            }
            Require(hud.ferry.berths.Length==Puzzle.Capacity,"Seven berths required.");
            Require(hud.ferry.leftRotor != hud.ferry.rightRotor &&
                    hud.ferry.leftRotor.parent==hud.ferry.transform &&
                    hud.ferry.rightRotor.parent==hud.ferry.transform, "Separate airship rotors required.");
            Require(hud.ferry.berths.All(b=>b.parent==hud.ferry.transform),"Berths must be direct children.");
            Require(hud.dock.grid.parent==hud.dock.transform && hud.dock.exit.parent==hud.dock.transform,
                "Grid and exit must be direct children.");
            Require(hud.picker.PageSize>0 && hud.picker.stars.Length==hud.picker.PageSize &&
                hud.picker.titles.Length==hud.picker.PageSize,"Invalid level picker page.");
            Require(hud.victory.stars.Length==3,"Three reward stars required.");
            foreach(var id in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs"}))
            {
                var go=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id));
                foreach (var tr in go.GetComponentsInChildren<Transform>(true))
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject)==0,
                        "Missing script in "+go.name);
                foreach (var text in go.GetComponentsInChildren<Text>(true)) Require(text.font,go.name+" font");
            }
            Debug.Log("[Cloud Port] PASS prefab links, car frames, rotors and ferry anchors.");
        }
    }
}
