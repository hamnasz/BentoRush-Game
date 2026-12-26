using UnityEngine;
using UnityEngine.Rendering;

namespace SakuraSlice
{
    public sealed class EffectsManager : MonoBehaviour
    {
        private enum Kind { Petal, Confetti, Coin, Steam, Sparkle }
        private sealed class Particle
        {
            public Transform Transform;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public Vector3 Velocity, Spin, Size;
            public float Age, Life;
            public Kind Kind;
        }
        private sealed class FloatingLabel
        {
            public TextMesh Mesh;
            public float Age, Life;
            public Vector3 Start;
        }
        private sealed class PizzaFlight
        {
            public Transform Model;
            public Vector3 From, To;
            public Transform Target;
            public float Age, Duration;
        }
        private readonly Particle[] particles=new Particle[120];
        private readonly FloatingLabel[] labels=new FloatingLabel[14];
        private readonly PizzaFlight[] flights=new PizzaFlight[8];
        private ArtPalette art;
        private int particleCursor,labelCursor,flightCursor;
        private float petalTimer;
        public bool ReducedMotion { get; set; }

        public void Initialize(ArtPalette palette)
        {
            art=palette;
            Transform root=art.Group("Reusable visual effects",transform,Vector3.zero);
            for(int i=0;i<particles.Length;i++)
            {
                Transform t=art.Group("Pooled particle "+i,root,Vector3.zero);
                MeshFilter filter=t.gameObject.AddComponent<MeshFilter>();
                MeshRenderer renderer=t.gameObject.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                particles[i]=new Particle{Transform=t,Filter=filter,Renderer=renderer};
                t.gameObject.SetActive(false);
            }
            for(int i=0;i<labels.Length;i++)
            {
                TextMesh text=art.Text("Pooled floating label",root,Vector3.zero,"",.098f,ArtPalette.ColorOf("Ink"));
                text.gameObject.AddComponent<Billboard>();
                text.gameObject.SetActive(false);
                labels[i]=new FloatingLabel{Mesh=text};
            }
            for(int i=0;i<flights.Length;i++)
            {
                Transform p=Props.Pizza(art,root,Vector3.zero,.61f);
                p.gameObject.SetActive(false);
                flights[i]=new PizzaFlight{Model=p};
            }
        }

        public void Steam(Vector3 at)
        {
            if(ReducedMotion&&Random.value>.45f)return;
            for(int i=0;i<2;i++)
                Emit(Kind.Steam,at+Random.insideUnitSphere*.12f,new Vector3(Random.Range(-.13f,.13f),.49f,Random.Range(-.1f,.1f)),
                    Vector3.one*Random.Range(.12f,.22f),1.34f,"RoundBall","Paper");
        }

        public void Coins(Vector3 at,int amount)
        {
            int count=ReducedMotion?2:Mathf.Clamp(amount/4,3,12);
            for(int i=0;i<count;i++)
            {
                Vector2 radial=Random.insideUnitCircle;
                Emit(Kind.Coin,at+Vector3.up*.7f,new Vector3(radial.x*1.1f,Random.Range(2.3f,3.5f),radial.y*1.1f),
                    new Vector3(.22f,.055f,.22f),.87f,"BevelDisc","Gold");
            }
            Label(at+Vector3.up*1.7f,"+"+amount+" coins","Berry");
        }

        public void Celebration(Vector3 at)
        {
            int count=ReducedMotion?7:27;
            string[] colors={"Gold","Rose","Mint","Petal","Lavender","Cream"};
            for(int i=0;i<count;i++)
            {
                Vector2 radial=Random.insideUnitCircle*2.1f;
                Emit(Kind.Confetti,at+Vector3.up*.9f,new Vector3(radial.x,Random.Range(2.5f,4.6f),radial.y),
                    new Vector3(.12f,.22f,.045f),1.45f,"RoundBox",colors[i%colors.Length]);
            }
        }

        public void Clean(Vector3 at)
        {
            int count=ReducedMotion?2:9;
            for(int i=0;i<count;i++)
            {
                Vector2 rad=Random.insideUnitCircle;
                Emit(Kind.Sparkle,at+new Vector3(rad.x*.47f,.9f,rad.y*.47f),
                    new Vector3(rad.x*.4f,1.25f,rad.y*.4f),Vector3.one*.10f,.65f,"RoundBall",i%2==0?"LightGlow":"Mint");
            }
            Label(at+Vector3.up*1.65f,"Fresh & clean!","DarkLeaf");
        }

        public void FestivalTick(bool active,bool expanded,float dt)
        {
            petalTimer-=dt;
            if(petalTimer>0)return;
            petalTimer=active?(ReducedMotion?.30f:.095f):1.25f;
            float maxX=expanded?11.9f:7.2f;
            Vector3 p=new Vector3(Random.Range(-7,maxX),Random.Range(3.1f,4.8f),Random.Range(-5,6));
            Emit(Kind.Petal,p,new Vector3(Random.Range(-.32f,.35f),Random.Range(-.85f,-.49f),Random.Range(-.17f,.19f)),
                new Vector3(.14f,.23f,.11f),Random.Range(3.4f,5.6f),"Petal",Random.value>.5f?"Petal":"PetalLight");
        }

        public void Label(Vector3 at,string content,string color)
        {
            FloatingLabel item=labels[labelCursor++%labels.Length];
            item.Start=at;item.Age=0;item.Life=1.35f;
            item.Mesh.text=content;item.Mesh.color=ArtPalette.ColorOf(color);
            item.Mesh.transform.position=at;item.Mesh.transform.localScale=Vector3.one;
            item.Mesh.gameObject.SetActive(true);
        }

        public void PizzaArc(Vector3 from,Vector3 destination,Transform target=null)
        {
            if(ReducedMotion)return;
            PizzaFlight flight=flights[flightCursor++%flights.Length];
            flight.From=from;flight.To=destination;flight.Target=target;flight.Age=0;flight.Duration=.25f;
            flight.Model.position=from;flight.Model.localScale=Vector3.one*.79f;flight.Model.gameObject.SetActive(true);
        }

        private void Emit(Kind kind,Vector3 at,Vector3 velocity,Vector3 size,float life,string mesh,string materialName)
        {
            Particle p=particles[particleCursor++%particles.Length];
            p.Kind=kind;p.Velocity=velocity;p.Size=size;p.Life=life;p.Age=0;
            p.Spin=Random.insideUnitSphere*Random.Range(60f,165f);
            p.Filter.sharedMesh=art.Mesh(mesh);
            p.Renderer.sharedMaterial=kind==Kind.Steam?art.Flat(new Color(1,.94f,.86f,.27f)):art.Mat(materialName);
            p.Transform.position=at;p.Transform.localScale=size;p.Transform.rotation=Random.rotation;
            p.Transform.gameObject.SetActive(true);
        }

        private void Update()
        {
            float dt=Time.deltaTime;
            if(dt<=0||art==null)return;
            foreach(Particle p in particles)
            {
                if(!p.Transform.gameObject.activeSelf)continue;
                p.Age+=dt;
                if(p.Age>=p.Life){p.Transform.gameObject.SetActive(false);continue;}
                float t=p.Age/p.Life;
                if(p.Kind==Kind.Coin||p.Kind==Kind.Confetti)p.Velocity+=Vector3.down*(p.Kind==Kind.Coin?6.2f:3.6f)*dt;
                if(p.Kind==Kind.Petal)p.Velocity.x+=Mathf.Sin(p.Age*3)*.19f*dt;
                p.Transform.position+=p.Velocity*dt;
                p.Transform.Rotate(p.Spin*dt);
                p.Transform.localScale=p.Size*(p.Kind==Kind.Steam?(.65f+t*1.9f)*(1-t*.59f):
                    t>.80f?Mathf.Max(.03f,(1-t)/.2f):1);
            }
            foreach(FloatingLabel label in labels)
            {
                if(!label.Mesh.gameObject.activeSelf)continue;
                label.Age+=dt;
                if(label.Age>=label.Life){label.Mesh.gameObject.SetActive(false);continue;}
                float t=label.Age/label.Life;
                label.Mesh.transform.position=label.Start+Vector3.up*(ReducedMotion?.22f*t:.67f*t);
                Color color=label.Mesh.color;color.a=Mathf.Clamp01((1-t)*4.5f);label.Mesh.color=color;
                label.Mesh.transform.localScale=Vector3.one*(ReducedMotion?1:1+.12f*Mathf.Sin(t*Mathf.PI));
            }
            foreach(PizzaFlight flight in flights)
            {
                if(!flight.Model.gameObject.activeSelf)continue;
                flight.Age+=dt;
                if(flight.Age>=flight.Duration){flight.Model.gameObject.SetActive(false);continue;}
                float t=flight.Age/flight.Duration;
                Vector3 target=flight.Target!=null?flight.Target.position:flight.To;
                flight.Model.position=Vector3.Lerp(flight.From,target,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.52f);
                flight.Model.localScale=Vector3.one*(.79f+.17f*t);
                flight.Model.Rotate(0,180*dt,0);
            }
        }
    }
}
