using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace Apex.R1.Editor
{
    public sealed class InstallationDimensions : EditorWindow
    {
        const float ShoulderRoom = 1382, HipRoom = 1321;
        static readonly float PanelWidth = (float)(12.3 * 25.4 * 8 / Math.Sqrt(73));
        static readonly float PanelHeight = PanelWidth * 3 / 8;
        static readonly Color Line = new Color(.53f,.64f,.66f);
        static readonly Color Glass = new Color(.10f,.18f,.22f);
        static readonly Color Accent = new Color(.82f,.94f,.49f);
        static readonly Color Reference = new Color(.59f,.77f,.84f);
        string housingWidth = "", housingHeight = "", screenGap = "", steeringOffset = "";
        Vector2 scroll;
        GUIStyle drawingLabel;
        string Pref => "Apex.Installation." + Application.dataPath;

        [MenuItem("APEX R1/Installation dimensions")]
        static void Open()
        {
            var window = GetWindow<InstallationDimensions>("Installation dimensions");
            window.minSize = new Vector2(630, 470);
        }

        void OnEnable()
        {
            string[] saved = EditorPrefs.GetString(Pref, "|||").Split('|');
            if (saved.Length == 4) { housingWidth=saved[0]; housingHeight=saved[1]; screenGap=saved[2]; steeringOffset=saved[3]; }
        }

        static float? Read(string input, bool signed, bool zero, ref bool invalid)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            if ((float.TryParse(input, NumberStyles.Float, CultureInfo.CurrentCulture, out var value) ||
                 float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) &&
                !float.IsNaN(value) && !float.IsInfinity(value) && (signed || (zero ? value >= 0 : value > 0))) return value;
            invalid = true;
            return null;
        }

        // The origin lies at the vehicle centreline. Negative x is towards the left-hand driver.
        static Rect PanelBounds(float? steering, float gap, bool driver)
        {
            float first = steering ?? -(PanelWidth + gap) / 2;
            float centre = first + (driver ? 0 : PanelWidth + gap);
            return new Rect(centre - PanelWidth / 2, -PanelHeight / 2, PanelWidth, PanelHeight);
        }

        internal static void VerifyGeometry()
        {
            Rect driver = PanelBounds(-330, 36, true), cabin = PanelBounds(-330, 36, false);
            if (Math.Abs(PanelWidth - 292.53) > .005 || Math.Abs(PanelHeight - 109.70) > .005 ||
                Math.Abs(driver.center.x + 330) > .001 || Math.Abs(cabin.xMin - driver.xMax - 36) > .001 ||
                cabin.size != driver.size) throw new InvalidOperationException("DragonFire front elevation lost its millimetre scale");
        }

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("DragonFire Pro installation", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Front elevation · millimetres", EditorStyles.miniLabel);
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Each active screen    12.3 in diagonal    /    1920 × 720    /    292.53 × 109.70 mm", EditorStyles.wordWrappedLabel);
            EditorGUILayout.LabelField("Reference vehicle    2025 Chevrolet Corvette Stingray coupe. The two horizontal spans are published occupant-room dimensions. Dashboard width and mounting height require a vehicle measurement.", EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space(7);
            EditorGUILayout.LabelField("Measured installation", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            housingWidth = EditorGUILayout.DelayedTextField("Housing outer width (mm)", housingWidth);
            housingHeight = EditorGUILayout.DelayedTextField("Housing outer height (mm)", housingHeight);
            screenGap = EditorGUILayout.DelayedTextField("Active edge gap (mm)", screenGap);
            steeringOffset = EditorGUILayout.DelayedTextField("Steering axis offset (mm)", steeringOffset);
            if (EditorGUI.EndChangeCheck())
                EditorPrefs.SetString(Pref, string.Join("|",housingWidth,housingHeight,screenGap,steeringOffset));
            EditorGUILayout.LabelField("Leave unmeasured fields empty. Measure the gap between facing active edges. Enter a negative steering offset left of the vehicle centreline. The driver screen follows that axis.", EditorStyles.wordWrappedMiniLabel);
            bool invalid = false;
            float? width=Read(housingWidth,false,false,ref invalid), height=Read(housingHeight,false,false,ref invalid);
            float? gap=Read(screenGap,false,true,ref invalid), steering=Read(steeringOffset,true,true,ref invalid);
            if (invalid) EditorGUILayout.HelpBox("Use finite millimetre values. Width and height must be positive. Gap can be zero.", MessageType.Warning);
            if (width.HasValue && width < 2*PanelWidth + gap.GetValueOrDefault() || height.HasValue && height < PanelHeight)
                EditorGUILayout.HelpBox("The entered housing does not contain both active screens at this gap and height.", MessageType.Warning);
            Rect canvas=GUILayoutUtility.GetRect(100, 285, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint) DrawElevation(canvas,width,height,gap,steering);
            if (!gap.HasValue) EditorGUILayout.LabelField("Gap unset · the drawing shows touching active edges as a lower bound.", EditorStyles.wordWrappedMiniLabel);
            if (!steering.HasValue) EditorGUILayout.LabelField("Steering axis unset · the display pair is centred only for viewing.", EditorStyles.wordWrappedMiniLabel);
            if (width.HasValue && height.HasValue) EditorGUILayout.LabelField("Housing position uses equal outer margins as a drawing assumption. Mount-foot positions and sightlines need direct measurements.", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndScrollView();
        }

        void DrawElevation(Rect canvas, float? width, float? height, float? gap, float? steering)
        {
            drawingLabel ??= new GUIStyle(EditorStyles.miniLabel) {alignment=TextAnchor.MiddleCenter,clipping=TextClipping.Clip};
            EditorGUI.DrawRect(canvas, new Color(.055f,.079f,.09f));
            Rect driver=PanelBounds(steering,gap.GetValueOrDefault(),true), cabin=PanelBounds(steering,gap.GetValueOrDefault(),false);
            float centre=(driver.xMin+cabin.xMax)/2;
            float first=Mathf.Min(-ShoulderRoom/2,driver.xMin,centre-width.GetValueOrDefault()/2);
            float last=Mathf.Max(ShoulderRoom/2,cabin.xMax,centre+width.GetValueOrDefault()/2);
            float scale=Mathf.Min((canvas.width-84)/(last-first), 106/Mathf.Max(PanelHeight,height.GetValueOrDefault()));
            float mapCentre=canvas.center.x-(first+last)*scale/2, middle=canvas.y+156;
            float X(float mm) => mapCentre + mm*scale;
            void Caption(float x, float y, float w, string text, Color color)
            {
                drawingLabel.normal.textColor=color;
                GUI.Label(new Rect(x,y,w,18),text,drawingLabel);
            }
            void HDim(float left, float right, float y, string text, Color color)
            {
                EditorGUI.DrawRect(new Rect(left,y,right-left,1),color);
                EditorGUI.DrawRect(new Rect(left,y-4,1,9),color);
                EditorGUI.DrawRect(new Rect(right-1,y-4,1,9),color);
                float labelWidth=Mathf.Max(right-left,164);
                Caption((left+right-labelWidth)/2,y-22,labelWidth,text,color);
            }
            void Box(Rect r, Color color)
            {
                EditorGUI.DrawRect(new Rect(r.x,r.y,r.width,1),color); EditorGUI.DrawRect(new Rect(r.x,r.yMax-1,r.width,1),color);
                EditorGUI.DrawRect(new Rect(r.x,r.y,1,r.height),color); EditorGUI.DrawRect(new Rect(r.xMax-1,r.y,1,r.height),color);
            }
            void VDim(float x, float top, float bottom, string text, Color color, bool toLeft)
            {
                EditorGUI.DrawRect(new Rect(x,top,1,bottom-top),color);
                EditorGUI.DrawRect(new Rect(x-4,top,9,1),color); EditorGUI.DrawRect(new Rect(x-4,bottom-1,9,1),color);
                float labelX=Mathf.Clamp(toLeft?x-116:x+4,canvas.x+2,canvas.xMax-113);
                Caption(labelX,(top+bottom)/2-9,112,text,color);
            }
            HDim(X(-ShoulderRoom/2),X(ShoulderRoom/2),canvas.y+32,"Front shoulder room   1,382 mm",Reference);
            HDim(X(-HipRoom/2),X(HipRoom/2),canvas.y+62,"Front hip room   1,321 mm",Line);
            for(float y=canvas.y+72;y<canvas.y+219;y+=9) EditorGUI.DrawRect(new Rect(X(0),y,1,4),Line);
            Rect Screen(Rect r) => new Rect(X(r.x), middle+r.y*scale, r.width*scale,r.height*scale);
            Rect firstScreen=Screen(driver), secondScreen=Screen(cabin);
            foreach (var r in new[]{firstScreen,secondScreen}) { EditorGUI.DrawRect(r,Glass); Box(r,Reference); }
            Caption(firstScreen.x,firstScreen.center.y-9,firstScreen.width,"Driver",Color.white);
            Caption(secondScreen.x,secondScreen.center.y-9,secondScreen.width,"Companion",Color.white);
            if (steering.HasValue)
            {
                float x=X(steering.Value);
                for(float y=canvas.y+84;y<firstScreen.y-1;y+=6)EditorGUI.DrawRect(new Rect(x,y,1,3),Accent);
                Caption(x-85,canvas.y+69,170,$"Steering axis   {steering.Value:0.##} mm",Accent);
            }
            if (width.HasValue && height.HasValue)
                Box(new Rect(X(centre-width.Value/2),middle-height.Value*scale/2,width.Value*scale,height.Value*scale),Accent);
            if (width.HasValue) HDim(X(centre-width.Value/2),X(centre+width.Value/2),canvas.y+234,$"Housing width   {width.Value:0.##} mm",Accent);
            if (height.HasValue) VDim((width.HasValue?X(centre-width.Value/2):firstScreen.x)-10,
                middle-height.Value*scale/2,middle+height.Value*scale/2,$"Housing {height.Value:0.##} mm",Accent,true);
            if (gap.HasValue) HDim(firstScreen.xMax,secondScreen.xMin,canvas.y+100,$"Gap   {gap.Value:0.##} mm",Line);
            HDim(firstScreen.x,firstScreen.xMax,canvas.y+204,"292.53 mm",Reference);
            VDim(secondScreen.xMax+10,secondScreen.y,secondScreen.yMax,"109.70 mm",Reference,false);
            float rulerLeft=canvas.x+18;
            HDim(rulerLeft,rulerLeft+100*scale,canvas.yMax-14,"100 mm",Line);
            Caption(canvas.center.x-145,canvas.yMax-30,290,"Vehicle centreline at 0 mm",Line);
        }
    }
}
