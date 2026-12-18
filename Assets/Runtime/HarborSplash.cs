using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static FerryPop.Ui;
using static FerryPop.HarborStyle;

namespace FerryPop
{
    public sealed class HarborSplash : MonoBehaviour
    {
        IEnumerator Start()
        {
            Application.targetFrameRate=60;
            var canvas=new GameObject("Launch",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(900,1600);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var root=Group(canvas.transform,"Portrait origin",-450,-800);
            var font=Resources.Load<Font>("Fonts/NunitoBlack");
            var sky=new LaunchArt(root,font);
            var label=Label(root,"Loading","Đang mở cảng…",font,450,1161,710,78,42,"193867");
            Panel(root,"Progress rim",450,1251,599,56,28,"FFFCED");
            Panel(root,"Track",450,1251,583,42,21,"173B71");
            var bar=Panel(root,"Progress",163,1251,0,32,16,"16C3AD").rectTransform;
            bar.pivot=new Vector2(0,.5f);
            Debug.Log("[Ferry Pop] Splash");
            yield return null;
            var load=SceneManager.LoadSceneAsync("Harbor",LoadSceneMode.Single);
            load.allowSceneActivation=false;
            // WebGL has already downloaded and initialized the engine. This
            // scene handles the remaining work up to Unity's activation gate.
            float from=Application.platform==RuntimePlatform.WebGLPlayer ? .90f : 0;
            float visible=from;
            while(true)
            {
                float target=Mathf.Lerp(from,1,load.progress/.9f);
                visible=Mathf.MoveTowards(visible,target,Time.unscaledDeltaTime*1.9f);
                bar.sizeDelta=new Vector2(574*visible,32);
                sky.Tick();
                if(load.progress>=.9f && visible>=1) break;
                yield return null;
            }
            label.text="Sẵn sàng lên phà!";
            yield return null;
            load.allowSceneActivation=true;
        }
    }
}
