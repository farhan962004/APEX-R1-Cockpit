using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        const float ServiceX = 212;
        const float ServiceTop = 171;
        const float ServiceHeight = 363;

        bool DrawServicePage(VisualElement parent, string id)
        {
            switch (id)
            {
                case "vehicle": VehiclePage(parent); break;
                case "oilDetail": case "coolantDetail": case "fuelDetail": case "pressureDetail":
                    VehicleReadout(parent, id); break;
                case "alerts": AlertPage(parent); break;
                case "lamps": LampDirectory(parent); break;
                case "tripReport": TripPage(parent); break;
                case "assistance": case "assistanceOn": AssistancePage(parent, id); break;
                case "devices": case "discover": case "noDevices": case "pairCode":
                case "pairFail": case "managePhone": case "forget": DevicesPage(parent, id); break;
                case "phone": case "call": PhonePage(parent, id); break;
                case "profile": case "valet": case "valetEnd": case "valetBlock":
                    ProfilePage(parent, id); break;
                case "screen": DisplayPreferences(parent); break;
                case "audio": SoundPreferences(parent); break;
                case "system": SystemPage(parent); break;
                default: return false;
            }
            return true;
        }

        bool CanConfigure => state.VerifiedPark;
        void ServiceHeading(VisualElement p, string title)
        {
            Text(p,ServiceX,80,1270,78,title,62,Ink,true,TextAnchor.MiddleLeft,true);
        }

        // A complete row is the touch target. Trailing values stay aligned while the vehicle signal changes.
        Button ServiceRow(VisualElement p, float y, float width, string action, string text,
            string value, string glyph=null, bool enabled=true)
        {
            var row=Touch(p,14,y,width-28,69,action,()=>dispatch(action),Control.Ghost,enabled);
            float left=14;
            if(glyph!=null){Glyph(row,13,20,29,glyph,Muted);left=56;}
            Text(row,left,0,width*.53f-left,67,text,25,Ink,true);
            Text(row,width*.51f,0,width*.43f-30,67,value,25,Muted,false,TextAnchor.MiddleRight);
            Glyph(row,width-80,24,20,"chevron",Quiet);
            return row;
        }

        void ServiceChoice(VisualElement p,float x,float y,float width,float height,string action,
            string label,string glyph,Control style=Control.Soft,bool enabled=true)
            => Key(p,x,y,width,height,action,label,glyph,style,null,enabled);

        void ServiceFact(VisualElement p,float x,float y,float width,string label,string value)
        {
            Text(p,x,y,width*.55f,46,label,23,Muted);
            Text(p,x+width*.45f,y,width*.55f,46,value,24,Ink,true,TextAnchor.MiddleRight);
        }

        static Label ServiceNote(VisualElement parent,float x,float y,float width,float height,string value)
        {
            var note=Text(parent,x,y,width,height,value,24,Muted,false,TextAnchor.UpperLeft);
            note.style.whiteSpace=WhiteSpace.Normal;
            note.style.textOverflow=TextOverflow.Clip;
            return note;
        }

        void ServiceIdentity(VisualElement card,string glyph,string title,string description,Color color)
        {
            var seal=Panel(card,28,29,72,72,C("#273335"),18);
            Glyph(seal,17,17,38,glyph,color);
            Text(card,29,112,card.style.width.value.value-59,71,title,46,Ink,true,TextAnchor.MiddleLeft,true);
            ServiceNote(card,31,199,card.style.width.value.value-66,90,description);
        }

        VisualElement brightnessLayer;
        // The preview changes the companion's app content. The actuator and telltale layers keep their contrast.
        internal void ApplyDisplayBrightness()
        {
            if(Instrument || page==null || state.Scene=="startup")return;
            if(brightnessLayer==null || brightnessLayer.parent!=page)
            {
                brightnessLayer=Panel(page,146,CompanionContentTop,1774,CompanionDockTop-CompanionContentTop,Color.clear);
                brightnessLayer.name="Companion brightness preview";
            }
            brightnessLayer.style.height=(F("alerts")?CompanionWarningTop:CompanionDockTop)-CompanionContentTop;
            bool priorityView=state.Scene=="reverse" || state.Scene=="alerts" || state.Scene=="startupFailed";
            float amount=priorityView?0:V("bright")=="40%"?.27f:V("bright")=="100%"?0:.06f;
            brightnessLayer.style.backgroundColor=new Color(0,0,0,amount);
        }
    }
}
