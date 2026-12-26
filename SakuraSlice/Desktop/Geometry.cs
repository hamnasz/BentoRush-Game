using System;
using System.IO;
using System.Drawing;
using System.Globalization;
using System.Collections.Generic;
using System.Reflection;

namespace SakuraSlice
{
    /// <summary>Scene graph shared by the desktop rasterizer and the project's authored model builders.</summary>
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 zero {get{return new Vector3();}}
        public static Vector3 one {get{return new Vector3(1,1,1);}}
        public static Vector3 forward {get{return new Vector3(0,0,1);}}
        public static Vector3 up {get{return new Vector3(0,1,0);}}
        public static Vector3 right {get{return new Vector3(1,0,0);}}
        public float magnitude {get{return (float)Math.Sqrt(x*x+y*y+z*z);}}
        public Vector3 normalized {get{return this*(1/Math.Max(1e-9f,magnitude));}}
        public static Vector3 operator +(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);}
        public static Vector3 operator -(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}
        public static Vector3 operator *(Vector3 a,float k){return new Vector3(a.x*k,a.y*k,a.z*k);}
        public static Vector3 operator *(float k,Vector3 a){return a*k;}
        public static Vector3 Cross(Vector3 a,Vector3 b){return new Vector3(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);}
        public static float Dot(Vector3 a,Vector3 b){return a.x*b.x+a.y*b.y+a.z*b.z;}
    }

    public struct Quaternion
    {
        public float x,y,z,w;
        public static Quaternion identity {get{return new Quaternion{w=1};}}
        public static Quaternion Euler(Vector3 a){return Euler(a.x,a.y,a.z);}
        public static Quaternion Euler(float x,float y,float z)
        {
            float k=Mathf.Deg2Rad*.5f;
            float sx=Mathf.Sin(x*k),cx=Mathf.Cos(x*k),sy=Mathf.Sin(y*k),cy=Mathf.Cos(y*k),sz=Mathf.Sin(z*k),cz=Mathf.Cos(z*k);
            return new Quaternion{x=cy*sx*cz+sy*cx*sz,y=sy*cx*cz-cy*sx*sz,z=cy*cx*sz-sy*sx*cz,w=cy*cx*cz+sy*sx*sz};
        }
        public static Quaternion FromToRotation(Vector3 start,Vector3 end)
        {
            Vector3 from=start.normalized,to=end.normalized;
            Vector3 axis=Vector3.Cross(from,to);
            float real=1+Vector3.Dot(from,to);
            if(real<.0001f)return Euler(180,0,0);
            float inv=1/(float)Math.Sqrt(Vector3.Dot(axis,axis)+real*real);
            return new Quaternion{x=axis.x*inv,y=axis.y*inv,z=axis.z*inv,w=real*inv};
        }
    }
    public static class Mathf
    {
        public const float Deg2Rad=(float)(Math.PI/180);
        public static float Abs(float x){return Math.Abs(x);}
        public static int Abs(int x){return Math.Abs(x);}
        public static float Sin(float x){return (float)Math.Sin(x);}
        public static float Cos(float x){return (float)Math.Cos(x);}
        public static float Min(float x,float y){return Math.Min(x,y);}
        public static int CeilToInt(float x){return (int)Math.Ceiling(x);}
        public static float Lerp(float x,float y,float t){return x+(y-x)*t;}
        public static float Exp(float x){return (float)Math.Exp(x);}
        public static float Clamp(float v,float low,float high){return v<low?low:v>high?high:v;}
    }
    public static class Time { public static float time; }

    public struct Pose
    {
        public Vector3 origin, right, up, front;
        public static Pose Identity { get { return new Pose{right=Vector3.right,up=Vector3.up,front=Vector3.forward}; } }
        public Vector3 Rotate(Vector3 n){return new Vector3(
            right.x*n.x+up.x*n.y+front.x*n.z,right.y*n.x+up.y*n.y+front.y*n.z,right.z*n.x+up.z*n.y+front.z*n.z);}
        public Vector3 Point(Vector3 p){return origin+Rotate(p);}
        public Pose Apply(Transform node)
        {
            Quaternion q=node.localRotation;
            Vector3 s=node.localScale;
            Pose a=new Pose();
            a.origin=Point(node.localPosition);
            a.right=Rotate(new Vector3(1-2*(q.y*q.y+q.z*q.z),2*(q.x*q.y+q.z*q.w),2*(q.x*q.z-q.y*q.w)))*s.x;
            a.up=Rotate(new Vector3(2*(q.x*q.y-q.z*q.w),1-2*(q.x*q.x+q.z*q.z),2*(q.y*q.z+q.x*q.w)))*s.y;
            a.front=Rotate(new Vector3(2*(q.x*q.z+q.y*q.w),2*(q.y*q.z-q.x*q.w),1-2*(q.x*q.x+q.y*q.y)))*s.z;
            return a;
        }
    }

    public sealed class Transform
    {
        public readonly string name;
        public readonly List<Transform> Children=new List<Transform>(2);
        public readonly Transform Parent;
        public Vector3 localPosition,localScale=Vector3.one;
        public Quaternion localRotation=Quaternion.identity;
        public Vector3 localEulerAngles {set {localRotation=Quaternion.Euler(value);}}
        public bool activeSelf=true;
        public string Letters; public float TypeSize;
        public ShapeMesh Geometry;
        public int Tint;
        public Finish Finish=Finish.Matte;
        // Smoothing: normals lean toward the direction away from Hub, so neighbouring parts shade as one rounded form.
        public Transform Hub; public float HubBlend; public bool IsHub; public Pose World;
        internal int[] Shade; internal int ShadeKey;
        public Transform(string name,Transform parent,Vector3 at)
        { this.name=name;Parent=parent;localPosition=at;if(parent!=null)parent.Children.Add(this); }
        public Pose Matrix {get{return (Parent==null?Pose.Identity:Parent.Matrix).Apply(this);}}
        public Vector3 TransformPoint(Vector3 p){return Matrix.Point(p);}
        public void SetActive(bool value){activeSelf=value;}
        public bool Visible {get{return activeSelf&&(Parent==null||Parent.Visible);}}
        public Transform Find(string key)
        {
            if(name==key)return this;
            foreach(Transform child in Children){Transform match=child.Find(key);if(match!=null)return match;}
            return null;
        }
    }

    public enum Pattern { Plain, Oak, Brick, BrickArch, Firebrick, Glass }

    /// <summary>How a painted surface answers the light: highlight strength and tightness, and any texture drawn in code.</summary>
    public sealed class Finish
    {
        public readonly float Specular,Gloss;
        public readonly bool Glows;
        public readonly Pattern Pattern;
        public Finish(float specular,float gloss,bool glows=false,Pattern pattern=Pattern.Plain)
        {Specular=specular;Gloss=gloss;Glows=glows;Pattern=pattern;}
        public static readonly Finish Matte=new Finish(.035f,10),Satin=new Finish(.10f,22),Glazed=new Finish(.26f,58),
            Metal=new Finish(.42f,40),Wet=new Finish(.55f,85),Lamp=new Finish(0,1,true),
            Oak=new Finish(.13f,30,false,Pattern.Oak),Brick=new Finish(.05f,14,false,Pattern.Brick),
            GlazedBrick=new Finish(.17f,34,false,Pattern.BrickArch),Glass=new Finish(.30f,90,false,Pattern.Glass),
            Iron=new Finish(.30f,24),Leafy=new Finish(.46f,52),Greasy=new Finish(.36f,44),Melted=new Finish(.24f,38),Firebrick=new Finish(.03f,10,false,Pattern.Firebrick);
        public static Finish For(string shape,string material)
        {
            if(shape=="Oak plank")return Oak;
            if(shape=="Morning glass")return Glass;
            if(shape=="Domed upper shell")return GlazedBrick;
            if(shape=="Glowing firebrick interior")return Firebrick;
            switch(material)
            {
                case "OvenBrick":return Brick;
                case "Glowing":case "LightGlow":return Lamp;
                case "Gold":return Metal;
                case "Window":case "EyeDark":case "EyeBrown":case "EyeLight":return Wet;
                case "White":case "Paper":case "Cream":case "Tomato":case "Cheese":return shape.Contains("wall")?Matte:Glazed;
                case "Wall":case "Garden":case "GardenDark":case "Leaf":case "DarkLeaf":case "Dirt":case "Crust":return Matte;
                default:return Satin;
            }
        }
    }

    /// <summary>One textured or plain surface in the baked room. Textured ones remember where they are in the world.</summary>
    public sealed class Surface
    {
        public int Tint;public Finish Finish;public Vector3 Center,Half;public int Seed;
    }

    /// <summary>Textures computed from world position, so nothing is stretched and no image files are needed.</summary>
    public static class SurfaceTexture
    {
        private static float Hash(int x,int y)
        {
            unchecked{uint h=(uint)(x*374761393+y*668265263);h=(h^(h>>13))*1274126177u;return ((h^(h>>16))&0xffff)*(1/65535f);}
        }
        private static int Floor(float v){int i=(int)v;return v<i?i-1:i;}
        /// <summary>Smooth value noise in 0..1.</summary>
        public static float Noise(float x,float y)
        {
            int ix=Floor(x),iy=Floor(y);float fx=x-ix,fy=y-iy;fx=fx*fx*(3-2*fx);fy=fy*fy*(3-2*fy);
            float a=Hash(ix,iy),b=Hash(ix+1,iy),c=Hash(ix,iy+1),d=Hash(ix+1,iy+1);
            a+=(b-a)*fx;c+=(d-c)*fx;return a+(c-a)*fy;
        }
        private static float Smooth(float a,float b,float x){x=Mathf.Clamp((x-a)/(b-a),0,1);return x*x*(3-2*x);}

        /// <summary>Oak: long grain, a few cathedral rings, an occasional knot, and a rounded bevel at every plank edge.</summary>
        public static void Oak(Surface s,Vector3 p,ref Vector3 n,ref float r,ref float g,ref float b,ref float gloss)
        {
            float x=p.x-s.Center.x,z=p.z-s.Center.z;
            float edgeX=s.Half.x-Math.Abs(x),edgeZ=s.Half.z-Math.Abs(z);
            float along=p.x+s.Seed*7.31f,across=z+s.Seed*1.7f;
            float wander=Noise(along*.75f,across*2.6f);
            float knot=0;
            if(Hash(s.Seed,91)>.70f)
            {
                float kx=(x-(Hash(s.Seed,17)-.5f)*s.Half.x*1.2f)*2.1f,kz=(z-(Hash(s.Seed,29)-.5f)*s.Half.z*.8f)*5.2f;
                knot=Mathf.Exp(-(kx*kx+kz*kz)*2.4f);
            }
            float rings=(float)Math.Sin((across*9.5f+wander*1.9f+knot*2.2f)*6.2832f);rings=rings*.5f+.5f;rings*=rings;
            float fibre=Noise(along*2.2f,across*46f)-.5f,pores=Noise(along*7f,across*88f);
            float tone=1+(Hash(s.Seed,3)-.5f)*.085f+(Noise(along*.45f,across*1.2f)-.5f)*.07f-rings*.105f+fibre*.13f-(pores>.76f?(pores-.76f)*.38f:0)-knot*.24f;
            // Rounded plank edges catch the sun on one side and fall into the seam on the other.
            const float bevel=.034f;
            float bx=1-Smooth(0,bevel,edgeX),bz=1-Smooth(0,bevel,edgeZ);
            n=(n+new Vector3((x<0?-1:1)*bx*.62f,0,(z<0?-1:1)*bz*.62f+fibre*.05f)).normalized;
            float seam=Math.Min(Smooth(-.002f,.015f,edgeX),Smooth(-.002f,.015f,edgeZ));
            tone*=.70f+.30f*seam;
            r*=tone;g*=tone*(1-rings*.022f-knot*.05f);b*=tone*(1-rings*.055f-knot*.12f);
            gloss*=.55f+.75f*wander-rings*.25f;
        }

        /// <summary>Window glass: pale sky at the top, a blurred garden below, and two slanted reflections.</summary>
        public static void Glass(Vector3 q,Vector3 half,ref float r,ref float g,ref float b)
        {
            float up=Mathf.Clamp(q.y/half.y*.5f+.5f,0,1);
            float pink=Smooth(.52f,.78f,Noise(q.x*2.6f+9,q.y*2.6f))*(1-up*.75f)*.55f,green=Smooth(.55f,.10f,up)*.45f*(.6f+.4f*Noise(q.x*4,q.y*4+3));
            float sky=.80f+.28f*up;r*=sky;g*=sky;b*=sky*1.03f;
            r+=(.96f-r)*pink;g+=(.62f-g)*pink;b+=(.72f-b)*pink;
            r+=(.42f-r)*green;g+=(.62f-g)*green;b+=(.47f-b)*green;
            float d=q.x*.86f+q.y*.62f,wide=Smooth(.17f,.12f,Math.Abs(d+half.x*.30f)),thin=Smooth(.055f,.03f,Math.Abs(d+half.x*.30f-.30f));
            float shine=Math.Max(wide*.46f,thin*.34f)*(.55f+.45f*up);
            r+=(1-r)*shine;g+=(1-g)*shine;b+=(1-b)*shine;
        }

        /// <summary>Running-bond brick with recessed mortar. u runs along the course, v climbs the wall.</summary>
        public static void Brick(float u,float v,float length,float height,int seed,Vector3 uAxis,Vector3 vAxis,float strength,
            ref Vector3 n,ref float r,ref float g,ref float b,ref float gloss)
        {
            const float mortar=.013f;
            int row=Floor(v/height);float wu=u/length+((row&1)==0?0:.5f);int col=Floor(wu);
            float du=(wu-col)*length,dv=v-row*height;
            float eu=Math.Min(du,length-du),ev=Math.Min(dv,height-dv);
            float wobble=(Noise(u*21+seed,v*21)-.5f)*.009f;
            float body=Smooth(mortar*.55f,mortar*1.5f,Math.Min(eu,ev)+wobble);
            float tone=1+(Hash(col*3+seed,row*5+seed)-.5f)*.26f*strength+(Noise(u*34,v*34+seed)-.5f)*.13f*strength;
            float warm=(Hash(col+seed*11,row+7)-.5f)*.10f*strength;
            float lip=.036f;
            float tu=1-Smooth(mortar,lip,eu),tv=1-Smooth(mortar,lip,ev);
            n=(n+uAxis*((du<length*.5f?-1:1)*tu*body*.55f)+vAxis*((dv<height*.5f?-1:1)*tv*body*.55f)).normalized;
            // Lime mortar: pale, matte and slightly shaded because it sits behind the brick face.
            float k=(1-body)*(strength<0?.16f:.35f+.50f*strength),mr=.80f,mg=.62f,mb=.54f;
            r=r*tone*(1+warm)*(1-k)+mr*k*.92f;g=g*tone*(1-k)+mg*k*.92f;b=b*tone*(1-warm)*(1-k)+mb*k*.92f;
            gloss*=.25f+.75f*body;
        }
    }

    public sealed class StationMarker
    {
        public bool activeSelf;
        public static StationMarker Create(ArtPalette a,Transform parent,FloorPoint pos,string label,string color,bool enabled)
        {return new StationMarker{activeSelf=enabled};}
        public void SetActive(bool value){activeSelf=value;}
        public void SetBaseProgress(float value){}
    }
    public sealed class OvenMeter
    {
        public static OvenMeter Create(ArtPalette a,Transform anchor){return new OvenMeter();}
        public void Set(float fraction,int ready,int max){}
    }

    public static class Media
    {
        public static Stream Open(string name)
        {
            Stream stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Cafe."+name);
            if(stream==null)throw new FileNotFoundException("Missing cafe artwork: "+name);
            return stream;
        }
        public static Bitmap Icon(string name)
        {
            using(Stream stream=Open(name+".png"))
            using(Bitmap raw=new Bitmap(stream))return new Bitmap(raw);
        }
        public static int Hex(string s){return Int32.Parse(s.TrimStart('#'),NumberStyles.HexNumber,CultureInfo.InvariantCulture);}
    }

    /// <summary>Read the original, indexed OBJ geometry. The small runtime LOD samples the original lathe rings.</summary>
    public sealed class ShapeMesh
    {
        public Vector3[] Vertices,Normals;
        public int[] Indices;
        public ShapeMesh Lod,Mid; // Lod for shadow maps; Mid for characters, dense enough to shade smoothly
        static readonly Dictionary<string,ShapeMesh> meshCache=new Dictionary<string,ShapeMesh>();
        static readonly char[] delimiter={' '};
        static float Parse(string part){return float.Parse(part,CultureInfo.InvariantCulture);}
        public static ShapeMesh Load(string name)
        {
            ShapeMesh mesh;
            if(meshCache.TryGetValue(name,out mesh))return mesh;
            var vs=new List<Vector3>();var ns=new List<Vector3>();var tris=new List<int>();
            if(name=="Cube")
            {
                foreach(Vector3 axis in new[]{Vector3.up,Vector3.right,Vector3.forward})
                    foreach(float sign in new[]{-1f,1f})
                    {
                        Vector3 norm=axis*sign;
                        Vector3 tangent=axis.y!=0?Vector3.right:Vector3.up;
                        Vector3 cross=Vector3.Cross(norm,tangent);
                        int first=vs.Count;
                        foreach(int i in new[]{0,1,2,3}){
                            vs.Add((norm+tangent*(i==0||i==3?-1:1)+cross*(i<2?-1:1))*.5f);ns.Add(norm);
                        }
                        tris.AddRange(new int[]{first,first+1,first+2,first,first+2,first+3});
                    }
            }
            else using(Stream stream=Media.Open(name+".obj"))
            using(StreamReader rd=new StreamReader(stream))
            {
                string line;
                while((line=rd.ReadLine())!=null)
                {
                    if(line.Length<3||line[0]=='#')continue;
                    string[] fields=line.Split(delimiter,StringSplitOptions.RemoveEmptyEntries);
                    if(fields[0]=="v"||fields[0]=="vn")
                    {
                        Vector3 p=new Vector3(Parse(fields[1]),Parse(fields[2]),Parse(fields[3]));
                        (fields[0]=="v"?vs:ns).Add(p);
                    }
                    else if(fields[0]=="f")
                        for(int i=1;i<=3;i++)tris.Add(int.Parse(fields[i].Split('/')[0])-1);
                }
            }
            mesh=new ShapeMesh{Vertices=vs.ToArray(),Normals=ns.ToArray(),Indices=tris.ToArray()};
            if(ns.Count!=vs.Count||vs.Count==0)throw new InvalidDataException(name+" mesh normals are inconsistent");
            mesh.Lod=mesh.Mid=mesh;
            if(name=="RoundBall")mesh.Mid=mesh.Reduce(32,21,2,2,1);
            else if(name=="RoundBox")mesh.Mid=mesh.Reduce(11,11,2,2,6);
            else if(name=="BevelDisc")mesh.Mid=mesh.Reduce(32,10,2,1,1);
            else if(name=="PizzaCrust")mesh.Mid=mesh.Reduce(40,11,2,1,1);
            else if(name=="HairLock"||name=="Petal"||name=="Leaf")mesh.Mid=mesh.Reduce(16,17,1,2,1);
            else if(name=="ChefCap")mesh.Mid=mesh.Reduce(32,9,2,1,1);
            if(name=="RoundBall")mesh.Lod=mesh.Reduce(32,21,3,3,1);
            else if(name=="RoundBox")mesh.Lod=mesh.Reduce(11,11,3,3,6);
            else if(name=="BevelDisc")mesh.Lod=mesh.Reduce(32,10,4,2,1);
            else if(name=="PizzaCrust")mesh.Lod=mesh.Reduce(40,11,3,2,1);
            else if(name=="HairLock"||name=="Petal"||name=="Leaf")mesh.Lod=mesh.Reduce(16,17,2,3,1);
            else if(name=="ChefCap")mesh.Lod=mesh.Reduce(32,9,2,2,1);
            meshCache.Add(name,mesh);
            return mesh;
        }

        private ShapeMesh Reduce(int cols,int rows,int everyX,int everyY,int sides)
        {
            if(cols*rows*sides!=Vertices.Length)return this;
            List<Vector3> reduced=new List<Vector3>(),normals=new List<Vector3>();
            List<int> triangles=new List<int>();
            for(int side=0;side<sides;side++)
            {
                int lastRow=-1;
                for(int row=0;row<rows;row=Math.Min(rows-1,row+everyY))
                {
                    int first=reduced.Count;
                    int last=-1;
                    for(int col=0;col<cols;col=Math.Min(cols-1,col+everyX))
                    {
                        int original=(side*rows+row)*cols+col;
                        int k=reduced.Count;
                        reduced.Add(Vertices[original]);normals.Add(Normals[original]);
                        if(lastRow>=0&&last>=0)Quad(triangles,k-1,k,lastRow+k-first,lastRow+k-first-1);
                        last=k;
                        if(col==cols-1||sides==1&&col+everyX>=cols)break;
                    }
                    if(lastRow>=0&&sides==1)Quad(triangles,last,first,lastRow,lastRow+last-first);
                    lastRow=first;
                    if(row==rows-1)break;
                }
            }
            return new ShapeMesh{Vertices=reduced.ToArray(),Normals=normals.ToArray(),Indices=triangles.ToArray()};
        }
        private static void Quad(List<int> list,int a,int b,int c,int d)
        {list.Add(a);list.Add(b);list.Add(c);list.Add(a);list.Add(c);list.Add(d);}
    }

    public sealed partial class ArtPalette
    {
        public static int ColorOf(string name)
        {
            int value;
            if(!Colors.TryGetValue(name,out value))throw new ArgumentException("Unknown palette color: "+name);
            return value;
        }
        public static Vector3 World(FloorPoint point){return new Vector3(point.X,0,point.Z);}
        public Transform Group(string name,Transform parent,Vector3 p){return new Transform(name,parent,p);}
        public Transform Shape(string name,string mesh,string material,Transform parent,Vector3 p,Vector3 size,Vector3 rotation=default(Vector3))
        {
            Transform shape=Group(name,parent,p);
            shape.Geometry=ShapeMesh.Load(mesh);
            shape.Tint=ColorOf(material);
            shape.Finish=Finish.For(name,material);
            shape.localScale=size;shape.localEulerAngles=rotation;
            return shape;
        }
        public Transform Block(string name,string material,Transform parent,Vector3 p,Vector3 size)
        {return Shape(name,"RoundBox",material,parent,p,size);}
        public Transform Ball(string name,string material,Transform parent,Vector3 p,Vector3 size)
        {return Shape(name,"RoundBall",material,parent,p,size);}
        public Transform Disc(string name,string material,Transform parent,Vector3 p,Vector3 size)
        {return Shape(name,"BevelDisc",material,parent,p,size);}
        public void Contact(Transform parent,Vector3 pos,float width,float depth)
        {
            Transform shadow=Group("Contact",parent,pos);shadow.localScale=new Vector3(width,1,depth);
        }
        public void Text(string name,Transform parent,Vector3 p,string text,float size,int color,bool strong=true)
        {Transform node=Group(name,parent,p);node.Letters=text;node.Tint=color;node.TypeSize=size;}
    }
}
