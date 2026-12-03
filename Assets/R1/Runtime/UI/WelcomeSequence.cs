using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        internal const float WelcomeDuration = CockpitState.WelcomeLength;

        void WelcomeSequence(VisualElement parent)
        {
            // The 3:1 photograph is centred on the car. Cropping the empty wall preserves both bumpers and the floor reflection.
            const float scale=720f/724, origin=-170;
            var frame=Box(parent,0,0,1920,720);
            frame.name="Companion opening artwork";
            frame.style.overflow=Overflow.Hidden;
            var photo=Picture(frame,origin,0,2172*scale,720,R1CabinArtwork.Exterior,Color.white);
            photo.name="APEX R1 garage photograph";
            Vector2 Survey(float x,float y)=>P(origin+x*scale,y*scale);
            var shoulder=new[]{Survey(955,412),Survey(986,373),Survey(1019,349),Survey(1063,323),
                Survey(1104,314),Survey(1166,315),Survey(1201,291),Survey(1253,253),Survey(1306,232),
                Survey(1361,220),Survey(1422,215),Survey(1486,220),Survey(1555,235),Survey(1632,245),Survey(1704,260)};
            var sill=new[]{Survey(1200,482),Survey(1321,468),Survey(1417,461),Survey(1488,441)};

            float shine=-2, sillLight=0, floorLight=0;
            var finish=Drawing(frame,0,0,1920,720,pen=>{
                for(int i=0;i<34;i++)
                {
                    float x=i*28,alpha=.44f*(1-Mathf.SmoothStep(0,1,i/33f));
                    Shape(pen,A(Base,alpha),P(x,0),P(x+28,0),P(x+28,720),P(x,720));
                }
                Stroke(pen,C("#4a5352"),1.4f,P(86,589),P(165,589),P(174,583),P(351,583));
                if(floorLight>.005f)Stroke(pen,A(Road,floorLight*.74f),2.5f,P(87,589),P(163,589),P(173,583),P(219,583));
                if(Reduced)return;
                for(int i=1;i<shoulder.Length;i++)
                {
                    float strength=Mathf.Clamp01(1-Mathf.Abs(shine-i)/2.1f);
                    if(strength>.01f)Stroke(pen,A(Ink,.55f*strength),2.6f,shoulder[i-1],shoulder[i]);
                }
                if(sillLight>.005f)Stroke(pen,A(Ink,.38f*sillLight),2,sill);
            });
            Original(frame,84,75,372,56,"a001");
            Text(frame,88,158,480,46,"R1   /   V8",28,Muted,true,TextAnchor.MiddleLeft,true,2);
            var title=Text(frame,79,257,740,126,"Precision",108,Ink,true,TextAnchor.MiddleLeft,true);
            var subtitle=Text(frame,79,359,748,126,"creates power.",108,Ink,true,TextAnchor.MiddleLeft,true);
            var welcome=Text(frame,79,257,726,123,"Welcome,",94,Ink,true,TextAnchor.MiddleLeft,true);
            var identity=Text(frame,79,356,735,122,"",94,Ink,true,TextAnchor.MiddleLeft,true);
            identity.name="Companion opening profile";
            var profile=Text(frame,88,512,660,43,"",26,Muted);
            float lastPosition=-1;bool lastReduced=!Reduced;string lastIdentity=null;
            void Paint()
            {
                float t=state.WelcomePosition;
                string account=state.VerifiedPark ? F("valet")?"Valet":F("guest")?"Guest":V("account") : "";
                account=account??"";
                if(t==lastPosition && lastReduced==Reduced && lastIdentity==account)return;
                lastPosition=t;lastReduced=Reduced;lastIdentity=account;
                bool anonymous=string.IsNullOrWhiteSpace(account);
                welcome.text=anonymous?"Welcome.":"Welcome,";
                identity.text=anonymous?"":account+".";
                identity.style.fontSize=account.Length>14?64:94;
                profile.text=F("valet")?"Valet profile":F("guest")?"Guest profile":"Driver profile";
                float exchange=Reduced?(t>=4.45f?1:0):Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.78f,4.53f,t));
                float exposure=Reduced?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,2.1f,t));
                photo.tintColor=Color.Lerp(C("#82919a"),Color.white,exposure);
                title.style.opacity=subtitle.style.opacity=1-exchange;
                welcome.style.opacity=identity.style.opacity=profile.style.opacity=exchange;
                welcome.style.translate=identity.style.translate=new Translate(0,Reduced?0:9*(1-exchange));
                shine=Reduced?-3:Mathf.InverseLerp(.4f,3.5f,t)*(shoulder.Length+3)-2;
                sillLight=Reduced?0:Mathf.Clamp01(1-Mathf.Abs(t-3.35f)/.65f);
                floorLight=Reduced?.5f:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,2,t))*(1-.58f*exchange);
                finish.MarkDirtyRepaint();
            }
            Paint();animation.Add(_=>Paint());
        }
    }
}
