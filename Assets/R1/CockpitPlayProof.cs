using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    // Opt-in visual smoke test for a built desktop player. Normal launches never start this component.
    public sealed class CockpitPlayProof : MonoBehaviour
    {
        private string output;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfRequested()
        {
            string[] args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-r1-verify-output");
            if(i<0 || i+1>=args.Length)return;
            Application.runInBackground=true;
            new GameObject("APEX playback verification").AddComponent<CockpitPlayProof>().output=args[i+1];
        }
        private IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(3);
            yield return new WaitForEndOfFrame();
            var doc=FindFirstObjectByType<UIDocument>();
            var labels=doc?doc.rootVisualElement.Query<Label>().ToList():null;
            if(labels==null || !labels.Exists(l=>l.text=="Ready to start"&&l.resolvedStyle.display!=DisplayStyle.None))
            {
                Debug.LogError("APEX desktop smoke failed to locate the parked Home panel.");Application.Quit(2);yield break;
            }
            var player=FindFirstObjectByType<CockpitPlayer>();
            if(doc.rootVisualElement.Q("Desktop preview controls")!=null){
                foreach(int mode in new[]{1,2,0}){
                    var control=doc.rootVisualElement.Q<Button>("Preview "+mode);
                    using(var ev=NavigationSubmitEvent.GetPooled()){ev.target=control;control.SendEvent(ev);}
                    yield return new WaitForEndOfFrame();
                    bool driver=player.Instruments.Root.resolvedStyle.display!=DisplayStyle.None;
                    bool cabin=player.Cabin.Root.resolvedStyle.display!=DisplayStyle.None;
                    if(driver!=(mode!=2)||cabin!=(mode!=1)){Debug.LogError("Desktop preview focus failed for mode "+mode);Application.Quit(4);yield break;}
                }
            }
            // An explicit panel target can be inspected even when the host hides the player window.
            var outputSurface=new RenderTexture(1920,800,24,RenderTextureFormat.ARGB32);
            outputSurface.Create();doc.panelSettings.targetTexture=outputSurface;
            yield return new WaitForSecondsRealtime(1);
            yield return new WaitForEndOfFrame();
            var previous=RenderTexture.active;RenderTexture.active=outputSurface;
            var image=new Texture2D(outputSurface.width,outputSurface.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,outputSurface.width,outputSurface.height),0,0);image.Apply();
            RenderTexture.active=previous;doc.panelSettings.targetTexture=null;outputSurface.Release();Destroy(outputSurface);
            var colors=new System.Collections.Generic.HashSet<Color32>();
            var pixels=image.GetPixels32();
            for(int i=0;i<pixels.Length;i+=29)colors.Add(pixels[i]);
            File.WriteAllBytes(output,image.EncodeToPNG());Destroy(image);
            if(colors.Count<120){Debug.LogError("APEX desktop smoke captured an empty surface.");Application.Quit(3);yield break;}
            Debug.Log("APEX DESKTOP PLAYBACK VERIFIED");Application.Quit();
        }
    }
}
