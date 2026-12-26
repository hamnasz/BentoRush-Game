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
        public ShapeMesh Lod;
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
            mesh.Lod=mesh;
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
