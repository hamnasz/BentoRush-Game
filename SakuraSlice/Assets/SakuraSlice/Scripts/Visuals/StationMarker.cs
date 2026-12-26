using UnityEngine;

namespace SakuraSlice
{
    public sealed class StationMarker : MonoBehaviour
    {
        private const int Segments=48;
        private LineRenderer outline, fill;
        private Transform label;
        private Color initial;
        private float baseProgress;
        private bool focused;
        private float focusProgress;

        public static StationMarker Create(ArtPalette art, Transform parent, FloorPoint point, string text, string tint, bool visible)
        {
            Transform root=art.Group(text+" proximity pad",parent,ArtPalette.World(point));
            StationMarker marker=root.gameObject.AddComponent<StationMarker>();
            marker.initial=ArtPalette.ColorOf(tint);
            Color wash=marker.initial;wash.a=.24f;
            art.Shape("Pad tint",art.Mesh("Quad"),art.Textured("Circle",wash),root,new Vector3(0,.023f,0),
                new Vector3(1.46f,1.46f,1),new Vector3(90,0,0));
            marker.outline=MakeLine(art,root,"Station outline",.043f);
            marker.fill=MakeLine(art,root,"Interaction progress",.092f);
            marker.label=art.Group("Station caption",root,new Vector3(0,.20f,-.08f));
            marker.label.gameObject.AddComponent<Billboard>();
            art.Shape("Label backing",art.Mesh("Quad"),art.Textured("Panel",new Color(1,.96f,.91f,.91f)),
                marker.label,new Vector3(0,0,.015f),new Vector3(.82f,.26f,1));
            art.Text("Station caption text",marker.label,new Vector3(0,0,-.01f),text,.046f,ArtPalette.ColorOf("Ink"));
            marker.Refresh();
            root.gameObject.SetActive(visible);
            return marker;
        }

        private static LineRenderer MakeLine(ArtPalette art,Transform parent,string name,float width)
        {
            Transform root=art.Group(name,parent,Vector3.up*.035f);
            LineRenderer line=root.gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace=false;
            line.sharedMaterial=art.Flat(Color.white);
            line.widthMultiplier=width;
            line.numCornerVertices=2;
            line.numCapVertices=3;
            line.alignment=LineAlignment.View;
            line.textureMode=LineTextureMode.Stretch;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        private static void Arc(LineRenderer line,float amount,float radius,Color color)
        {
            int count=Mathf.Max(2,Mathf.CeilToInt(Segments*amount)+1);
            line.positionCount=count;
            for(int i=0;i<count;i++)
            {
                float angle=(i/(float)(count-1))*Mathf.PI*2*amount;
                line.SetPosition(i,new Vector3(Mathf.Sin(angle)*radius,0,Mathf.Cos(angle)*radius));
            }
            line.startColor=line.endColor=color;
        }

        public void SetBaseProgress(float amount)
        {
            if(Mathf.Abs(baseProgress-amount)<.005f)return;
            baseProgress=amount;
            if(!focused)Refresh();
        }
        public void SetFocus(bool active,float progress=0)
        {
            if(focused==active&&Mathf.Abs(focusProgress-progress)<.012f)return;
            focused=active;focusProgress=progress;Refresh();
        }
        private void Refresh()
        {
            if(outline==null)return;
            Color outlineColor=focused?ArtPalette.ColorOf("Berry"):initial;
            Arc(outline,1,.68f,outlineColor);
            float amount=Mathf.Max(baseProgress,focused?focusProgress:0f);
            fill.enabled=amount>.005f;
            if(fill.enabled)Arc(fill,Mathf.Clamp01(amount),.68f,ArtPalette.ColorOf("Gold"));
            if(label!=null)label.localScale=Vector3.one*(focused?1.08f:1);
        }
    }
}
