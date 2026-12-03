using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        IEnumerator ClusterMaterialJourney()
        {
            // Freeze the live clock and render exact production timestamps on the two native 1920×720 targets.
            player.enabled=false;
            var m=player.State;var driver=player.Instruments;var cabin=player.Cabin;var light=driver.Illumination;
            Check(ReferenceEquals(light,cabin.Illumination),"Both physical displays share the same illumination clock");
            void Sample(float seconds=0)
            {
                m.Refresh();driver.Refresh();cabin.Refresh();
                light.Advance(m,seconds);driver.Animate(seconds);cabin.Animate(seconds);
            }
            string LabelOn(StudioSurface surface,string name)=>surface.Root.Q<Label>(name)?.text;
            bool Visible(StudioSurface surface,string name)=>surface.Root.Q(name) is VisualElement item && OnGlass(item);
            Color Pixel(int display,int x,int y)
            {
                var texture=Read(displayTargets[display]);
                var pixel=texture.GetPixel(x,texture.height-1-y);
                Destroy(texture);return pixel;
            }
            void Pair(string name){Shot(0,name+" - driver");Shot(1,name+" - companion");}
            void CheckReadings()
            {
                Check(LabelOn(driver,"Cluster road speed")==(m.Flag("core")?m.Get("speed"):"—") &&
                    LabelOn(driver,"Cluster selected gear")==(m.Flag("core")?m.Get("gear"):"—"),
                    "Speed and gear always follow the reported instrument sample");
            }
            void SetMode(bool track)
            {
                Tap("Drive modes");Tap(track?"Apply Track":"Apply Road");
                Check(m.Flag("trackMode")==track,"Vehicle accepted the requested drive mode in Park");
            }

            m.Reset();m.Ready();m.PrepareWelcome(false);
            Sample();yield return null;yield return new WaitForEndOfFrame();
            CheckReadings();
            Check(Visible(driver,"Opening driver ignition") && LabelOn(driver,"Opening engine truth")=="Engine off" &&
                Visible(cabin,"Companion opening artwork") && cabin.Root.Q("Opening timeline")==null && cabin.Root.Q<Button>("Skip")==null,
                "The cold presentation opens on two complete product surfaces with no workshop transport");
            Check(Visible(driver,"Eight machined intake runners") && !Visible(driver,"Opening driver greeting") &&
                LabelOn(driver,"Opening road speed")==m.Get("speed") && LabelOn(driver,"Opening selected gear")==m.Get("gear"),
                "The parked V8 curtain presents the two real compact readings and keeps the later greeting hidden");
            for(var element=cabin.Root.Q("Companion opening artwork");element!=null;element=element.parent)
                Check(element.resolvedStyle.opacity>=.99f,"The companion film is fully opaque over the prior app");
            Pair("01 Opening ready");
            m.ToggleWelcome();m.AdvanceWelcome(1.55f);Sample();
            yield return new WaitForEndOfFrame();Pair("02 Opening signature");
            m.ToggleWelcome();m.SeekWelcome(5.28f);Sample();
            yield return new WaitForEndOfFrame();
            Check(m.WelcomeState==WelcomeTransport.Paused && Visible(driver,"Opening driver greeting") &&
                LabelOn(driver,"Opening driver greeting")==m.Get("account")+"." &&
                LabelOn(cabin,"Companion opening profile")==m.Get("account")+".","Both parked displays use the active profile on seek");
            Pair("03 Opening driver welcome");CheckReadings();
            m.SeekWelcome(5.96f);Sample();yield return new WaitForEndOfFrame();
            Check(driver.Root.Q("Opening intake assembly").worldBound.height is >120 and <600,"The mechanical reveal is controlled by the welcome timeline");
            Check(Visible(driver,"Opening road speed")!=Visible(driver,"Cluster road speed") &&
                Visible(driver,"Opening selected gear")!=Visible(driver,"Cluster selected gear"),
                "The reveal always presents one complete live speed and selector pair");
            Shot(0,"03b Instruments reveal");
            m.SeekWelcome(CockpitState.WelcomeLength);Sample();yield return new WaitForEndOfFrame();
            Check(!Visible(driver,"Opening intake assembly") && Visible(driver,"Cluster road speed"),"The last opening frame hands off to the real instruments");
            m.SeekWelcome(1.55f);Sample();yield return new WaitForEndOfFrame();
            Check(Visible(driver,"Opening intake assembly") && !Visible(driver,"Opening driver greeting"),"Seeking back restores the engine signature on the cluster");
            m.Set("brake","true");Sample();
            yield return new WaitForEndOfFrame();
            Check(!m.CanShowWelcome && !Visible(driver,"Opening driver ignition") && Visible(driver,"Driver warning") &&
                Visible(driver,"Cluster telltale brake") && LabelOn(driver,"Cluster warning headline")=="Brake system warning",
                "A real brake fault immediately owns the driver display and blocks the opening");
            m.LeaveWelcome();m.Set("brake","false");m.AuditPage("home");Sample();

            Check(m.Operate("Stage cold start") && m.Operate("Start"),"Cold-soaked parked fixture accepts ignition");
            Sample();m.Advance(.38);Sample(.38f);
            yield return new WaitForEndOfFrame();
            Check(m.Starting && light.StarterLight>.35f && Visible(driver,"Cluster telltale oil") && !Visible(driver,"Driver warning"),
                "Ignition lifts the glass edges while the actual bulb check stays distinct from a fault");
            CheckReadings();Pair("04 Ignition proof");
            m.Advance(.33);Sample(.04f);m.Advance(.70);Sample(.7f);
            Check(m.Flag("engine") && m.OilWarming && light.StarterLight==0,"The warm-up advisory outlives the single ignition pulse");
            m.AuditPage("view");m.Press("Powertrain");Sample();
            yield return new WaitForEndOfFrame();
            Check(Visible(driver,"Driver powertrain temperatures") && LabelOn(driver,"Driver measured oil")==m.Get("oilTemp") &&
                LabelOn(driver,"Driver measured coolant")==m.Get("coolant"),"Powertrain uses the real cold oil and coolant samples");
            Shot(0,"05 Powertrain warming");
            m.AuditPage("home");Sample();yield return null;
            SetMode(true);Sample(.42f);yield return new WaitForEndOfFrame();
            Check(light.ModeLight>.95f && light.Mix>.93f && light.Mix<1,"The warm Track reveal reaches one crest already carrying its new orange palette");
            var driverPeak=Pixel(0,22,398);var cabinPeak=Pixel(1,8,398);
            var centerLip=Pixel(0,700,283);var headerLip=Pixel(1,500,67);
            CheckReadings();Pair("06 Track crest");
            Sample(.8f);yield return new WaitForEndOfFrame();
            var driverRest=Pixel(0,22,398);var cabinRest=Pixel(1,8,398);
            Check(light.ModeLight==0 && light.Mix==1 && driverPeak.r>driverRest.r+.12f && cabinPeak.r>cabinRest.r+.12f &&
                driverPeak.r>driverPeak.b+.10f && cabinPeak.r>cabinPeak.b+.10f,"Both real glass edges brighten warm, then return to steady trim");
            Check(centerLip.r>Pixel(0,700,283).r+.12f && headerLip.r>Pixel(1,500,67).r+.12f,
                "The new orange light reaches the central gauge casting and companion fascia on the same recorded frame");
            Pair("07 Track settled");
            SetMode(false);Sample(.42f);yield return new WaitForEndOfFrame();
            Check(light.ModeLight>.95f && light.Mix>0 && light.Mix<1,"Road returns through the same single breath");
            Pair("08 Road return");Sample(1.1f);
            m.Set("motion","Reduced");SetMode(true);Sample(.01f);
            Check(light.ModeLight==0 && light.Mix==1 && light.StarterLight==0,"Reduced motion applies Track immediately");
            SetMode(false);Sample(.01f);
            m.AuditPage("home");m.Press("Plan route");m.Press("Start route");Sample();
            yield return new WaitForEndOfFrame();
            Check(m.ShowRoadGuidance && LabelOn(driver,"Driver context value")==m.Get("nextTurn") && Visible(driver,"Driver route progress"),
                "Navigate hands off the same turn and route progress with the fixed instrumentation intact");
            Shot(0,"09 Navigate");CheckReadings();
            m.Operate("Oil pressure low");Sample();
            yield return new WaitForEndOfFrame();
            Check(Visible(driver,"Driver warning") && Visible(driver,"Cluster telltale oil") && !Visible(driver,"Driver route progress"),
                "The urgent powertrain warning displaces the optional right-hand module");
            Shot(0,"10 Priority warning");
            Check(m.ApplyPresenterInput("Core data lost"),"The presenter can disconnect the actual simulated feed");
            Sample();CheckReadings();
            Check(!m.Flag("core") && light.ModeLight==0,"Unavailable data cancels theatrical motion and removes the readings");
            player.enabled=true;
            Debug.Log("APEX CLUSTER MATERIAL AND MOTION VERIFIED");
        }

        IEnumerator PairedCockpitFilm()
        {
            const int fps=24, frames=300, panelWidth=1280, frameHeight=480, bezel=8;
            const float dt=1f/fps;
            var m=player.State;
            var illumination=player.Instruments.Illumination;
            string path=Path.Combine(directory,"cockpit-film-24fps");
            Directory.CreateDirectory(path);
            player.enabled=false;
            m.Reset();m.Ready();m.PrepareWelcome(false);
            var small=new RenderTexture(panelWidth,frameHeight,0,RenderTextureFormat.ARGB32);
            var pair=new RenderTexture(2*panelWidth+bezel,frameHeight,0,RenderTextureFormat.ARGB32);
            var reader=new Texture2D(pair.width,pair.height,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            small.Create();pair.Create();RenderTexture.active=pair;GL.Clear(false,true,new Color32(8,11,12,255));
            RenderTexture.active=previous;
            try
            {
                for(int index=0;index<frames;index++)
                {
                    if(index==12)m.ToggleWelcome();
                    if(index==180)
                    {
                        Check(m.WelcomeState==WelcomeTransport.Finished,"The native opening reached its final frame");
                        m.LeaveWelcome();
                    }
                    if(index==192)Tap("Engine control");
                    if(index==224)Tap("Drive modes");
                    if(index==244)Tap("Apply Track");
                    if(m.Scene=="startup")m.AdvanceWelcome(dt);
                    m.Advance(dt);m.Refresh();
                    // A fixed readout clock makes successive captures comparable. Vehicle, mode and opening all run normally.
                    m.Set("time","10:18");
                    player.Instruments.Refresh();player.Cabin.Refresh();
                    illumination.Advance(m,dt);player.Instruments.Animate(dt);player.Cabin.Animate(dt);
                    yield return new WaitForEndOfFrame();

                    for(int display=0;display<2;display++)
                    {
                        Graphics.Blit(displayTargets[display],small);
                        Graphics.CopyTexture(small,0,0,0,0,panelWidth,frameHeight,pair,0,0,display*(panelWidth+bezel),0);
                    }
                    RenderTexture.active=pair;
                    reader.ReadPixels(new Rect(0,0,pair.width,pair.height),0,0,false);
                    reader.Apply(false,false);RenderTexture.active=previous;
                    if(index==1 || index==254)
                    {
                        for(int display=0;display<2;display++)
                        {
                            float peak=0;
                            for(int y=9;y<frameHeight;y+=16)for(int x=11;x<panelWidth;x+=19)
                                peak=Mathf.Max(peak,reader.GetPixel(x+display*(panelWidth+bezel),y).maxColorComponent);
                            Check(peak>.48f,"Both native HMI surfaces appear in the film at frame "+index);
                        }
                        Check(reader.GetPixel(panelWidth+bezel/2,frameHeight/2).maxColorComponent<.16f,"The recorded native panels keep their physical separator");
                    }
                    File.WriteAllBytes(Path.Combine(path,"Cockpit-"+index.ToString("0000")+".jpg"),reader.EncodeToJPG(87));
                }
                Check(m.VerifiedPark && m.Flag("engine") && m.Flag("trackMode") && illumination.ModeLight==0 &&
                    m.Get("speed")=="0" && File.Exists(Path.Combine(path,"Cockpit-0299.jpg")),
                    "The paired film ends in settled Track mode, with a running engine safely in Park");
            }
            finally
            {
                RenderTexture.active=previous;
                small.Release();pair.Release();Destroy(small);Destroy(pair);Destroy(reader);
                player.enabled=true;
            }
            Debug.Log("APEX PAIRED COCKPIT FILM VERIFIED · 300 frames at 24 fps, 2568×480");
        }
    }
}
