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
            var player = FindAnyObjectByType<CockpitPlayer>();
            float deadline = Time.realtimeSinceStartup + 12;
            while (player && player.State?.Scene != "home" && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return new WaitForEndOfFrame();
            var doc = player ? player.GetComponentInChildren<UIDocument>() : null;
            var labels = player?.Cabin?.Root.Query<Label>().ToList();
            if (!doc || labels == null || !labels.Exists(l => l.text == "Ready to start"))
            {
                Debug.LogError($"APEX desktop smoke failed to locate parked Home. Scene: {player?.State?.Scene}.");
                Application.Quit(2);
                yield break;
            }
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
            bool Submit(string name)
            {
                var button = player.Cabin.Root.Q<Button>(name);
                if (button == null || !button.enabledInHierarchy) return false;
                using var input = NavigationSubmitEvent.GetPooled();
                input.target = button;
                button.SendEvent(input);
                return true;
            }
            bool Has(StudioSurface surface, string value) =>
                surface.Root.Query<Label>().ToList().Exists(label => label.text == value);
            var steps = new (string button, string scene)[]
            {
                ("Engine control", "home"), ("Plan route", "nav"), ("Start route", "navActive"),
                ("Home","home"), ("Engine control","stop"), ("Keep engine running","home"), ("Navigation","navActive"), ("End route", "endRoute"), ("Keep route", "navActive"),
                ("End route", "endRoute"), ("End route", "nav"), ("Home", "home"),
                ("Engine control","stop"), ("Stop engine","home"),
                ("Dock · Open climate", "climate"), ("Warmer", "climate"), ("Home", "home"),
                ("Dock · Play or pause", "home"), ("Dock · Open media", "media")
            };
            foreach (var (button, scene) in steps)
            {
                bool submitted = Submit(button);
                yield return new WaitForSecondsRealtime(button=="Engine control"?.85f:.18f);
                var model = player.State;
                bool valid = button switch
                {
                    "Engine control" => model.Flag("engine"),
                    "Stop engine" => !model.Flag("engine") && Has(player.Cabin,"Start engine"),
                    "Start route" => model.Flag("driverNav") &&
                        Has(player.Instruments, model.Get("nextTurn")) && Has(player.Cabin, "APEX Test Circuit"),
                    "End route" when scene == "nav" => !model.Flag("guide") &&
                        !model.Flag("driverNav") && !Has(player.Instruments, "Right in 900 m"),
                    "Warmer" => model.Get("tempDisplay") == "22°C" && Has(player.Cabin, "22°C"),
                    "Home" when model.Get("cabin") == "22" => player.Cabin.Root.Query<Label>().ToList().Exists(label => label.text.Contains("22°C")),
                    "Dock · Open media" => model.Flag("playing") && Has(player.Cabin, model.Get("song")),
                    _ => true
                };
                if (!submitted || model.Scene != scene || !valid)
                {
                    Debug.LogError($"APEX interaction failed at {button}: expected {scene}, got {model.Scene}, submitted {submitted}.");
                    Application.Quit(5);
                    yield break;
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
