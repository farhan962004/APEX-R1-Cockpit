using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        internal const float WelcomeDuration = CockpitState.WelcomeLength;

        void WelcomeSequence(VisualElement parent)
        {
            // Use the unaltered three-to-one garage photograph. Both bumpers and the floor shadow stay in frame.
            var frame = Box(parent,0,0,1920,497);
            frame.style.overflow = Overflow.Hidden;
            var hero = Picture(frame,0,-48,1920,640,R1CabinArtwork.Exterior,Color.white);
            hero.name = "APEX R1 garage photograph";
            Drawing(frame,0,0,1920,497,pen => {
                // A quiet paint seam continues the geometry behind the wordmark.
                Shape(pen,A(Base,.46f),P(0,0),P(652,0),P(857,497),P(0,497));
                Stroke(pen,A(Ink,.13f),1.4f,P(652,0),P(856,496));
            });
            Original(frame,76,48,332,53,"a001");
            Text(frame,78,125,590,37,"R1     /     V8",24,Muted,true,TextAnchor.MiddleLeft,true,2);
            var main = Text(frame,74,191,665,104,"Precision",93,Ink,true,TextAnchor.MiddleLeft,true);
            var sub = Text(frame,74,276,689,109,"creates power.",93,Ink,true,TextAnchor.MiddleLeft,true);
            string name = F("guest") || F("valet") ? "" : V("account");
            var welcome = Text(frame,77,217,665,131,string.IsNullOrWhiteSpace(name) ? "Welcome." : "Welcome, "+name+".",79,Ink,true,TextAnchor.MiddleLeft,true);
            var cue = Text(frame,79,389,590,46,F("valet")?"Valet profile":F("guest")?"Guest profile":"Driver profile",27,Muted);

            // The highlight follows registered points on the roof of this exact R1 photograph.
            // It is a transient reflection. Actual lamps and ignition still belong to the car model.
            Vector2 PhotoPoint(float x,float y)=>P(x*1920/2172,y*640/724-48);
            var roof = new[]{PhotoPoint(949,417),PhotoPoint(973,377),PhotoPoint(1015,340),PhotoPoint(1055,322),
                PhotoPoint(1109,312),PhotoPoint(1167,315),PhotoPoint(1201,291),PhotoPoint(1253,253),
                PhotoPoint(1307,230),PhotoPoint(1360,218),PhotoPoint(1425,214),PhotoPoint(1484,220),
                PhotoPoint(1556,234),PhotoPoint(1630,243),PhotoPoint(1724,262),PhotoPoint(1834,281)};
            var sill=new[]{PhotoPoint(1175,483),PhotoPoint(1286,477),PhotoPoint(1414,463),PhotoPoint(1492,437)};
            var trace = Drawing(frame,0,0,1920,497,pen => {
                if(Reduced || state.WelcomePosition<=0) return;
                float t=state.WelcomePosition;
                // Eight narrow shutter leaves echo the rev ribbon. They expose the body from nose to tail.
                for(int bank=0;bank<8;bank++){
                    float x=797+bank*141;
                    float close=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.20f));
                    float lift=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.24f-bank*.115f)/.94f));
                    float depth=close*lift;
                    if(depth<.003f)continue;
                    float bottom=497*depth;
                    Shape(pen,A(Base,.81f*depth),P(x+82,0),P(x+225,0),P(x+225-bottom*.16f,bottom),P(x+82-bottom*.16f,bottom));
                    Stroke(pen,A(Ink,.30f*depth),1.7f,P(x+82-bottom*.16f,bottom),P(x+225-bottom*.16f,bottom));
                }
                float position = Mathf.InverseLerp(.45f,3.65f,state.WelcomePosition) * (roof.Length+4)-2;
                for(int i=1;i<roof.Length;i++){
                    float strength=Mathf.Clamp01(1-Mathf.Abs(position-i)/2.65f);
                    if(strength>.01f)Stroke(pen,A(Ink,.61f*strength),2.6f,roof[i-1],roof[i]);
                }
                float footlight=Mathf.Max(0,1-Mathf.Abs(t-3.5f)/.65f);
                if(footlight>0)Stroke(pen,A(Road,.39f*footlight),2,sill);
            });
            var bench = Panel(parent,0,497,1920,223,C("#11191c"));
            Panel(bench,0,0,1920,2,C("#43504e"));
            Text(bench,76,17,308,42,"Opening sequence",28,Ink,true);
            var chapter = Text(bench,391,17,1100,42,"Ready to play",26,Quiet);
            var time = Text(bench,1489,17,351,42,"",27,Muted,true,TextAnchor.MiddleRight,true,1);
            var seek = Box(bench,77,65,1764,41);
            seek.name = "Opening timeline";
            seek.tooltip = "Drag to seek. Left and right arrows move one second.";
            seek.pickingMode = PickingMode.Position;
            var rail = Drawing(seek,0,0,1764,41,pen => {
                float head=Mathf.Lerp(4,1760,state.WelcomePosition/WelcomeDuration);
                Stroke(pen,C("#455051"),3,P(4,20),P(1760,20));
                if(head>4)Stroke(pen,Road,4,P(4,20),P(head,20));
                foreach(float t in new[]{0f,2.25f,4.45f,WelcomeDuration}){
                    float x=Mathf.Lerp(4,1760,t/WelcomeDuration);
                    Stroke(pen,x<=head?Road:Muted,1.6f,P(x,15),P(x,25));
                }
                Shape(pen,Ink,P(head-6,18),P(head,10),P(head+6,18),P(head,27));
            });
            int drag=-1;
            void Seek(float x) => state.SeekWelcome(WelcomeDuration*Mathf.Clamp01((x-4)/1756));
            seek.RegisterCallback<PointerDownEvent>(e=>{if(e.button!=0 || drag>=0)return;drag=e.pointerId;seek.CapturePointer(drag);Seek(e.localPosition.x);e.StopPropagation();});
            seek.RegisterCallback<PointerMoveEvent>(e=>{if(e.pointerId==drag)Seek(e.localPosition.x);});
            seek.RegisterCallback<PointerUpEvent>(e=>{if(e.pointerId!=drag)return;Seek(e.localPosition.x);drag=-1;seek.ReleasePointer(e.pointerId);});
            seek.RegisterCallback<PointerCaptureOutEvent>(_=>drag=-1);
            var play=Touch(bench,76,118,378,74,"Welcome transport",()=>dispatch("Welcome transport"),Control.Primary);
            var icon=Glyph(play,25,20,34,"play",Base);
            var verb=Text(play,81,0,280,74,"Play opening",28,Base,true);
            var restart=Key(bench,478,118,205,74,"Welcome restart","Restart","reset",Control.Ghost);
            restart.tooltip="Restart the opening • Home";
            Text(bench,730,116,590,76,"Space  play / pause     ← →  seek",24,Quiet);
            var enter=Key(bench,1484,118,358,74,"Skip","Enter cockpit  ↵","right",Control.Soft);
            enter.tooltip="Enter cockpit • Enter";
            float previous=-1;
            WelcomeTransport? transport=null;
            void Paint(){
                float t=state.WelcomePosition;
                if(previous==t && transport==state.WelcomeState)return;
                previous=t;transport=state.WelcomeState;
                float handoff=Reduced?(t>=4.45f?1:0):Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.85f,4.55f,t));
                float inLight=Reduced?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,2.5f,t));
                hero.tintColor=Color.Lerp(C("#aab7be"),Color.white,inLight);
                main.style.opacity=sub.style.opacity=1-handoff;
                welcome.style.opacity=cue.style.opacity=handoff;
                if(!Reduced){welcome.style.translate=new Translate(0,9*(1-handoff));sub.style.translate=new Translate(0,-6*handoff);}
                string label=t<2.25f?"Signature":t<4.45f?"Bodywork":"Driver welcome";
                chapter.text=state.WelcomeState==WelcomeTransport.Ready?"Ready to play":state.WelcomeState==WelcomeTransport.Finished?"Complete":
                    state.WelcomeState==WelcomeTransport.Paused?"Paused   /   "+label:label;
                time.text=t.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+" s    /    6.4 s";
                bool playing=transport==WelcomeTransport.Playing;
                verb.text=playing?"Pause":transport==WelcomeTransport.Paused?"Resume":transport==WelcomeTransport.Finished?"Play again":"Play opening";
                icon.image=Load(playing?"Studio/pause":"Studio/play");
                trace.MarkDirtyRepaint();rail.MarkDirtyRepaint();
            }
            Paint();animation.Add(_=>Paint());
        }
    }
}
