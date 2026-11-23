using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        internal Action<int,int,bool> UpdateSound { get; set; }

        void SoundDesk(VisualElement p)
        {
            if (!state.CanTuneSound) { ParkedSettings(p,"Cabin sound"); return; }
            Text(p,179,78,551,77,"Cabin sound",57,Ink,true,TextAnchor.MiddleLeft,true);
            float presetX=838;
            Kicker(p,665,102,157,"PRESET");
            foreach(string name in CockpitState.SoundPresets)
            {
                string preset=name;
                Key(p,presetX,90,244,64,"Sound preset "+preset,preset,null,
                    state.SoundPreset==preset?Control.Selected:Control.Soft);
                presetX+=252;
            }

            var desk=Panel(p,179,171,1681,404,C("#182327"),10);
            Border(desk,Line);
            Kicker(desk,31,16,640,"FIVE-BAND EQUALIZER");
            Live(desk,729,11,306,48,()=>state.SoundPreset,24,Muted,true,TextAnchor.MiddleRight);
            Panel(desk,42,66,1007,1,Line);
            int[] ticks={0,1,2,3,4,5,6};
            foreach(int tick in ticks)
                Panel(desk,47,126+tick*19,981,1,tick==3?C("#62706e"):Line);
            for (int band=0;band<5;band++) ToneFader(desk,52+band*198,band);
            Panel(desk,1080,22,1,359,Line);

            var stage=Box(desk,1107,13,550,372);
            Kicker(stage,14,5,515,"TWO-SEAT STEREO");
            Text(stage,13,47,510,55,"Listening position",36,Ink,true,TextAnchor.MiddleLeft,true);
            CabinStereoAxis(stage);
            Round(stage,21,294,64,"Balance −","back",null,state.BalancePercent > -100);
            Key(stage,103,294,327,64,"Centre sound","Centre balance",null,Control.Ghost);
            Round(stage,448,294,64,"Balance +","right",null,state.BalancePercent < 100);
        }

        void ToneFader(VisualElement host,int x,int band)
        {
            string title=CockpitState.ToneNames[band];
            Text(host,x,72,167,39,title,23,Ink,true,TextAnchor.MiddleCenter);
            var pad=Box(host,x+11,111,145,151);
            Panel(pad,71,14,3,116,Line);
            var amount=Panel(pad,64,72,17,1,C("#698a8b"),4);
            var knob=Panel(pad,46,61,54,20,Ink,5);
            Panel(knob,13,9,28,2,C("#293c3e"));
            var value=Text(host,x-1,254,168,35,"",24,Ink,true,TextAnchor.MiddleCenter);
            Text(host,x,287,167,33,CockpitState.ToneFrequencies[band],20,Muted,false,TextAnchor.MiddleCenter);
            Round(host,x+11,327,60,title+" −","minus",null,state.BandLevel(band)>-3);
            Round(host,x+96,327,60,title+" +","plus",null,state.BandLevel(band)<3);
            void Paint()
            {
                int gain=state.BandLevel(band);
                float y=72-gain*19;
                knob.style.top=y-10;
                amount.style.top=Mathf.Min(72,y);
                amount.style.height=Mathf.Max(2,Mathf.Abs(y-72));
                value.text=(gain>0?"+":"")+(gain*2)+" dB";
            }
            SoundAxis(pad,"EQ slider "+title,band,point=>Mathf.Clamp(Mathf.RoundToInt((72-point.y)/19),-3,3),Paint);
        }

        void CabinStereoAxis(VisualElement host)
        {
            var field=Box(host,15,116,505,128);
            field.generateVisualContent+=ctx=>{
                var pen=ctx.painter2D;
                pen.lineWidth=2;
                pen.strokeColor=C("#4d6364");
                void Seat(float x)
                {
                    pen.BeginPath();pen.MoveTo(new Vector2(x+16,14));
                    pen.BezierCurveTo(new Vector2(x+8,13),new Vector2(x+7,22),new Vector2(x+5,39));
                    pen.LineTo(new Vector2(x,77));
                    pen.BezierCurveTo(new Vector2(x-1,87),new Vector2(x+5,91),new Vector2(x+15,91));
                    pen.LineTo(new Vector2(x+65,91));
                    pen.BezierCurveTo(new Vector2(x+78,91),new Vector2(x+80,86),new Vector2(x+78,76));
                    pen.LineTo(new Vector2(x+73,32));
                    pen.BezierCurveTo(new Vector2(x+72,18),new Vector2(x+69,14),new Vector2(x+61,14));
                    pen.ClosePath();pen.Stroke();
                }
                Seat(75);Seat(351);
                pen.strokeColor=C("#557071");
                pen.BeginPath();pen.MoveTo(new Vector2(43,64));pen.LineTo(new Vector2(462,64));pen.Stroke();
                pen.BeginPath();pen.MoveTo(new Vector2(252,47));pen.LineTo(new Vector2(252,81));pen.Stroke();
            };
            var halo=Panel(field,0,45,38,38,C("#1c3839"),19);
            Border(halo,Aqua,2);Panel(halo,12,12,10,10,Ink,5);
            Text(host,16,243,155,38,"Driver",22,Muted);
            var value=Text(host,165,243,205,38,"",24,Ink,true,TextAnchor.MiddleCenter);
            Text(host,364,243,148,38,"Passenger",22,Muted,false,TextAnchor.MiddleRight);
            void Paint()
            {
                int position=state.BalancePercent;
                halo.style.left=43+(position+100)/200f*419-19;
                value.text=position==0 ? "Centre" : Math.Abs(position)+"% "+(position<0?"left":"right");
            }
            SoundAxis(field,"Stereo balance slider",-1,point=>{
                int pan=Mathf.RoundToInt((Mathf.Clamp01((point.x-43)/419)*2-1)*100);
                return Math.Abs(pan)<4?0:pan;
            },Paint);
        }

        void SoundAxis(VisualElement pad,string id,int band,Func<Vector2,int> read,Action paint)
        {
            pad.name=id;pad.focusable=true;pad.tabIndex=0;pad.pickingMode=PickingMode.Position;pad.tooltip=id;
            int pointer=-1;
            int Current()=>band<0?state.BalancePercent:state.BandLevel(band);
            void Set(int value,bool commit){UpdateSound?.Invoke(band,value,commit);paint();}
            pad.RegisterCallback<PointerDownEvent>(e=>{
                if(e.button!=0||pointer>=0)return;
                pointer=e.pointerId;pad.CapturePointer(pointer);pad.Focus();Set(read(pad.WorldToLocal(e.position)),false);e.StopPropagation();
            });
            pad.RegisterCallback<PointerMoveEvent>(e=>{if(pointer==e.pointerId){Set(read(pad.WorldToLocal(e.position)),false);e.StopPropagation();}});
            void End(int id)
            {
                if (id!=pointer) return;
                pointer=-1;
                if(pad.HasPointerCapture(id))pad.ReleasePointer(id);
                Set(Current(),true);
                RequestLayout();
            }
            pad.RegisterCallback<PointerUpEvent>(e=>{if(pointer==e.pointerId){Set(read(pad.WorldToLocal(e.position)),false);End(e.pointerId);e.StopPropagation();}});
            pad.RegisterCallback<PointerCancelEvent>(e=>End(e.pointerId));
            pad.RegisterCallback<PointerCaptureOutEvent>(e=>End(e.pointerId));
            pad.RegisterCallback<KeyDownEvent>(e=>{
                int step=e.keyCode switch {KeyCode.RightArrow or KeyCode.UpArrow=>1,KeyCode.LeftArrow or KeyCode.DownArrow=>-1,_=>0};
                if(step==0)return;
                Set(Current()+step*(band<0?5:1),true);e.StopPropagation();
            });
            pad.RegisterCallback<FocusInEvent>(_=>Border(pad,Aqua));
            pad.RegisterCallback<FocusOutEvent>(_=>Border(pad,Color.clear));
            readings.Add(paint);paint();
        }
    }
}
