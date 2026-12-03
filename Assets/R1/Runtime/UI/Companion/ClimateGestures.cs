using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        string ClimateSetpointText(int celsius) => F("cabinF") ? Mathf.RoundToInt(celsius*1.8f+32)+"°F" : celsius+"°C";

        // A touch turn of the embossed scale previews a target. Release applies it through the climate command.
        void TemperatureWheel(VisualElement parent, Action<int?> preview)
        {
            var rail = Box(parent,115,160,404,54);
            rail.name = "Cabin setpoint wheel";
            rail.pickingMode = PickingMode.Position;
            rail.focusable = true;
            rail.tooltip = "Drag or use the arrow keys to set cabin temperature";
            Corners(rail,8);
            Border(rail,Color.clear,1);
            rail.RegisterCallback<FocusInEvent>(_=>Border(rail,Aqua,1));
            rail.RegisterCallback<FocusOutEvent>(_=>Border(rail,Color.clear,1));
            int selected = Mathf.RoundToInt(Reading(V("cabin"),21)), pointer=-1;
            var face=Drawing(rail,0,0,404,54,pen=>{
                const float left=16,span=372;
                Stroke(pen,C("#0a1113"),6,P(left,36),P(left+span,36));
                for(int i=0;i<=24;i++)
                {
                    float x=left+span*i/24;
                    var tone=i%2==0 ? Muted : C("#56676c");
                    Stroke(pen,tone,i%2==0 ? 1.7f : 1,P(x,i%2==0 ? 18:25),P(x,33));
                }
                float marker=left+span*(selected-16)/12;
                var ink=Color.Lerp(Aqua,Track,(selected-16)/12f);
                Stroke(pen,ink,3.5f,P(marker,11),P(marker,36));
                Shape(pen,ink,P(marker-5,7),P(marker+5,7),P(marker,12));
            });
            void SetAt(Vector2 point)
            {
                float x=rail.WorldToLocal(point).x;
                selected=Mathf.Clamp(Mathf.RoundToInt(16+12*(x-16)/372),16,28);
                preview(selected); face.MarkDirtyRepaint();
            }
            void End(bool apply)
            {
                if(pointer<0)return;
                int contact=pointer;pointer=-1;
                if(rail.HasPointerCapture(contact))rail.ReleasePointer(contact);
                if(apply)dispatch("Cabin target "+selected);
                else selected=Mathf.RoundToInt(Reading(V("cabin"),21));
                preview(null);face.MarkDirtyRepaint();
            }
            rail.RegisterCallback<PointerDownEvent>(e=>{
                if(e.button!=0||pointer>=0)return;
                pointer=e.pointerId;rail.CapturePointer(pointer);rail.Focus();SetAt(e.position);e.StopPropagation();
            });
            rail.RegisterCallback<PointerMoveEvent>(e=>{if(e.pointerId==pointer){SetAt(e.position);e.StopPropagation();}});
            rail.RegisterCallback<PointerUpEvent>(e=>{if(e.pointerId==pointer){SetAt(e.position);End(true);e.StopPropagation();}});
            rail.RegisterCallback<PointerCancelEvent>(_=>End(false));
            rail.RegisterCallback<PointerCaptureOutEvent>(e=>{if(e.pointerId==pointer)End(false);});
            rail.RegisterCallback<KeyDownEvent>(e=>{
                if(e.keyCode!=KeyCode.LeftArrow && e.keyCode!=KeyCode.RightArrow)return;
                dispatch("Cabin target "+Mathf.Clamp(Mathf.RoundToInt(Reading(V("cabin"),21))+(e.keyCode==KeyCode.RightArrow?1:-1),16,28));
                Root.schedule.Execute(()=>Root.Q("Cabin setpoint wheel")?.Focus());
                e.StopPropagation();
            });
        }

        void ClimatePages(VisualElement parent)
        {
            const float x=184,y=158,w=1690,h=386;
            var viewport=Box(parent,x,y,w,h);
            viewport.name="Climate pages";
            viewport.pickingMode=PickingMode.Position;
            viewport.style.overflow=Overflow.Hidden;
            bool airflow=climateAirflow;
            VisualElement Compose(bool showAir)
            {
                var body=Box(viewport,-x,-y,1920,720);
                if(showAir)AirflowSettings(body);else CabinComfort(body);
                return body;
            }
            var current=Compose(airflow);
            VisualElement neighbour=null;
            int pointer=-1;
            float offset=0, from=0, to=0, elapsed=0;
            Vector2 start=Vector2.zero;
            bool dragging=false,settling=false;
            int direction=airflow?1:-1;
            void Position(float at)
            {
                offset=at;
                current.style.translate=new Translate(Reduced?0:at,0);
                if(neighbour!=null)neighbour.style.translate=new Translate(Reduced?direction*-w:at-direction*w,0);
            }
            void Finish(bool accept)
            {
                int id=pointer; pointer=-1;
                if(viewport.HasPointerCapture(id))viewport.ReleasePointer(id);
                if(!dragging)return;
                dragging=false;settling=true;elapsed=0;from=offset;to=accept?direction*w:0;
            }
            viewport.RegisterCallback<PointerDownEvent>(e=>{
                if(e.button!=0||pointer!=-1||settling)return;
                var target=e.target as VisualElement;
                if(target?.name=="Cabin setpoint wheel")return;
                pointer=e.pointerId;start=viewport.WorldToLocal(e.position);
            },TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerMoveEvent>(e=>{
                if(e.pointerId!=pointer)return;
                var delta=viewport.WorldToLocal(e.position)-start;
                if(!dragging)
                {
                    if(Mathf.Abs(delta.y)>22 && Mathf.Abs(delta.y)>Mathf.Abs(delta.x)){pointer=-1;return;}
                    if(direction*delta.x<25 || Mathf.Abs(delta.x)<Mathf.Abs(delta.y)*1.4f)return;
                    dragging=true;
                    if(!Reduced && neighbour==null){neighbour=Compose(!airflow);RetireControls(neighbour);}
                    viewport.CapturePointer(pointer);
                }
                Position(direction*Mathf.Clamp(direction*delta.x,0,w));
                e.StopPropagation();
            },TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerUpEvent>(e=>{
                if(e.pointerId!=pointer)return;
                bool wasDragging=dragging;
                Finish(Mathf.Abs(offset)>=Mathf.Min(w*.15f,165));
                if(wasDragging)e.StopImmediatePropagation();
            },TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerCancelEvent>(e=>{if(e.pointerId==pointer)Finish(false);});
            viewport.RegisterCallback<PointerCaptureOutEvent>(e=>{
                if(e.target==viewport && e.pointerId==pointer)Finish(false);
            });
            animation.Add(dt=>{
                if(!settling)return;
                elapsed=Reduced?1:Mathf.Min(1,elapsed+dt/.20f);
                Position(Mathf.Lerp(from,to,1-Mathf.Pow(1-elapsed,3)));
                if(elapsed<1)return;
                settling=false;
                if(to!=0)climateAirflow=!airflow;
                // Discard the inert neighbour and its temporary draw callbacks together.
                RequestLayout();
            });
        }
    }
}
