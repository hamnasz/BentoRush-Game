using UnityEngine;

namespace SakuraSlice
{
    public sealed class OvenMeter : MonoBehaviour
    {
        private LineRenderer rim, progress;
        private TextMesh amount;
        private Transform hand;
        private int last=-1;
        private float previous=-1;

        public static OvenMeter Create(ArtPalette art,Transform anchor)
        {
            Transform root=art.Group("Cooking dial",anchor,Vector3.zero);
            root.gameObject.AddComponent<Billboard>();
            OvenMeter meter=root.gameObject.AddComponent<OvenMeter>();
            art.Shape("Timer parchment",art.Mesh("Quad"),art.Textured("Circle",new Color(1,.97f,.89f,.98f)),root,
                new Vector3(0,0,.012f),new Vector3(.80f,.80f,1));
            meter.rim=Ring(art,root,"Cooking dial rim",.04f,ArtPalette.ColorOf("Blush"));
            meter.progress=Ring(art,root,"Cooking dial progress",.085f,ArtPalette.ColorOf("Rose"));
            meter.amount=art.Text("Ready orders",root,new Vector3(0,-.04f,-.016f),"0 / 4",.063f,ArtPalette.ColorOf("Ink"));
            meter.hand=art.Block("Rotating timer needle","Gold",root,new Vector3(0,.20f,-.03f),new Vector3(.035f,.14f,.035f));
            SetArc(meter.rim,1);
            return meter;
        }
        private static LineRenderer Ring(ArtPalette art,Transform parent,string name,float width,Color color)
        {
            Transform root=art.Group(name,parent,Vector3.forward*-.025f);
            LineRenderer r=root.gameObject.AddComponent<LineRenderer>();
            r.useWorldSpace=false;r.sharedMaterial=art.Flat(Color.white);
            r.widthMultiplier=width;r.startColor=r.endColor=color;r.numCapVertices=3;
            r.alignment=LineAlignment.View;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }
        private static void SetArc(LineRenderer line,float t)
        {
            int count=Mathf.Max(2,Mathf.CeilToInt(t*40)+1);
            line.positionCount=count;
            for(int i=0;i<count;i++)
            {
                float a=(i/(float)(count-1))*Mathf.PI*2*t;
                line.SetPosition(i,new Vector3(Mathf.Sin(a)*.35f,Mathf.Cos(a)*.35f,0));
            }
        }
        public void Set(float t,int ready,int capacity)
        {
            if(last!=ready){amount.text=ready+" / "+capacity;last=ready;}
            if(Mathf.Abs(previous-t)>.009f)
            {
                SetArc(progress,Mathf.Clamp01(t));previous=t;
                float a=t*Mathf.PI*2;
                hand.localPosition=new Vector3(Mathf.Sin(a)*.23f,Mathf.Cos(a)*.23f,-.03f);
                hand.localRotation=Quaternion.Euler(0,0,-t*360);
            }
        }
    }
}
