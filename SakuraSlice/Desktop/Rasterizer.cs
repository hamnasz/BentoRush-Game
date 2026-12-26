using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace SakuraSlice
{
    /// <summary>One lighting model for everything: a warm sun with Blinn-Phong highlights over a hemisphere fill.
    /// The camera is orthographic and the sun never moves, so light depends only on the direction a surface faces.
    /// Moving models therefore read finished colours from small per-material tables, one per pixel, at no per-pixel maths.</summary>
    public static class Lighting
    {
        public const int Size=96;
        // Screen axes in world space: right, down and toward the camera.
        public static readonly Vector3 Right=new Vector3(Raster.C,0,Raster.S),
            Down=new Vector3(Raster.S*Raster.Pitch,-Raster.Lift,-Raster.C*Raster.Pitch),
            Eye=new Vector3(Raster.S*Raster.Lift,Raster.Pitch,-Raster.C*Raster.Lift);
        public static readonly Vector3 Sun=new Vector3(-.51f,1,-.39f).normalized;
        private static readonly Vector3 half=(Sun+Eye).normalized;
        private static readonly Vector3 sunColor=new Vector3(.735f,.655f,.560f);
        private static readonly Vector3 skyColor=new Vector3(.440f,.490f,.560f);     // soft cool light from above
        private static readonly Vector3 floorColor=new Vector3(.455f,.330f,.245f);   // warm bounce off the oak
        private static readonly Vector3 rimColor=new Vector3(1f,.86f,.78f);
        public static readonly float[] Linear=new float[256];
        private static readonly byte[] display=new byte[4097];
        private static readonly Dictionary<long,int[]> tables=new Dictionary<long,int[]>();
        static Lighting()
        {
            for(int i=0;i<256;i++)Linear[i]=(float)Math.Pow(i/255.0,2.2);
            for(int i=0;i<=4096;i++)display[i]=(byte)(255*Math.Pow(i/4096.0,1/2.2)+.5);
        }
        private static readonly float[] logs=new float[1025];
        /// <summary>h to the power gloss, from a log table: exact enough for a highlight and far quicker than Math.Pow.</summary>
        private static float Power(float h,float gloss)
        {
            if(h<.5f)return 0;
            if(logs[0]==0)for(int i=1024;i>=0;i--)logs[i]=(float)Math.Log(.5+i/2048.0);
            float f=(h-.5f)*2048;int k=(int)f;if(k>1023)k=1023;f-=k;
            float e=(logs[k]+(logs[k+1]-logs[k])*f)*gloss;return e<-7?0:(float)Math.Exp(e);
        }
        public static int Display(float v){return v<=0?0:v>=1?255:display[(int)(v*4096+.5f)];}
        public static int Pack(float r,float g,float b)
        {
            // The tone curve softens colour in the brights, so put a little back first.
            float grey=r*.30f+g*.55f+b*.15f;r=grey+(r-grey)*1.13f;g=grey+(g-grey)*1.13f;b=grey+(b-grey)*1.13f;
            return unchecked((int)0xff000000)|Display(r)<<16|Display(g)<<8|Display(b);
        }
        public static Vector3 Normal(float a,float b)
        {
            float d=a*a+b*b;if(d>1){float k=1/(float)Math.Sqrt(d);a*=k;b*=k;d=1;}
            return Right*a+Down*b+Eye*(float)Math.Sqrt(1-d);
        }
        /// <summary>light multiplies the surface colour, shine is added on top. sun is 0 in shadow; open is 0 in a closed corner.</summary>
        public static void At(Vector3 n,float specular,float gloss,float sun,float open,bool rim,out Vector3 light,out Vector3 shine)
        {
            float up=n.y*.5f+.5f,facing=Math.Max(0,Vector3.Dot(n,Sun))*sun;
            light=(floorColor*(1-up)+skyColor*up)*open+sunColor*facing;
            float h=Math.Max(0,Vector3.Dot(n,half));
            float spot=specular<=0?0:facing<=0?0:specular*Power(h,gloss)*sun;
            shine=new Vector3(spot,spot*.95f,spot*.86f);
            if(!rim)return;
            // Rim: only where the surface turns away from the camera, strongest on the upper and far edges.
            float edge=1-Math.Max(0,Vector3.Dot(n,Eye));edge=edge*edge*edge;
            float side=.30f+.70f*Math.Max(0,Mathf.Clamp(n.y*.75f+n.z*.55f,0,1));
            shine=shine+rimColor*(edge*side*.50f);
        }
        /// <summary>Finished colours for one paint and finish, indexed by the normal's position on screen.</summary>
        public static int[] Table(int tint,Finish f,bool rim)
        {
            long key=((long)tint&0xffffff)<<24|(long)(int)(f.Specular*1000)<<8|(long)((int)f.Gloss<<1)|(rim?1L:0L);
            int[] table;
            lock(tables)if(tables.TryGetValue(key,out table))return table;
            table=new int[Size*Size];
            float r=Linear[tint>>16&255],g=Linear[tint>>8&255],b=Linear[tint&255];
            for(int y=0;y<Size;y++)for(int x=0;x<Size;x++)
            {
                Vector3 light,shine;
                At(Normal(x*2f/(Size-1)-1,y*2f/(Size-1)-1),f.Specular,f.Gloss,1,1,rim,out light,out shine);
                if(f.Glows){light=new Vector3(1.12f,1.10f,1.06f);shine=Vector3.zero;}
                // A little of the rim takes the paint's own colour so dark hair does not turn grey.
                table[y*Size+x]=Pack(r*light.x+shine.x*(.45f+.55f*r),g*light.y+shine.y*(.45f+.55f*g),b*light.z+shine.z*(.45f+.55f*b));
            }
            lock(tables)tables[key]=table;
            return table;
        }
    }

    /// <summary>A finished, anti-aliased picture of one model with its depth. X and Y are measured from the frame's origin,
    /// so a model that has not changed can be reused while the camera moves.</summary>
    public sealed class Sprite
    {
        public int X,Y,W,H;public long Key;
        public int[] Color=new int[0];public byte[] Cover=new byte[0];public float[] Near=new float[0];
        public void Resize(int w,int h)
        {
            W=w;H=h;if(Color.Length>=w*h)return;
            int n=w*h*5/4;Color=new int[n];Cover=new byte[n];Near=new float[n];
        }
        /// <summary>Changes whenever anything visible in the model does.</summary>
        public static long KeyOf(Transform t,long h)
        {
            unchecked
            {
                h=h*1000003^(t.activeSelf?1:2);if(!t.activeSelf)return h;
                h=h*1000003^t.Tint;h=h*31+t.localPosition.x.GetHashCode();h=h*31+t.localPosition.y.GetHashCode();h=h*31+t.localPosition.z.GetHashCode();
                h=h*31+t.localScale.x.GetHashCode();h=h*31+t.localScale.y.GetHashCode();h=h*31+t.localScale.z.GetHashCode();
                h=h*31+t.localRotation.x.GetHashCode();h=h*31+t.localRotation.y.GetHashCode();h=h*31+t.localRotation.z.GetHashCode();h=h*31+t.localRotation.w.GetHashCode();
                for(int i=0;i<t.Children.Count;i++)h=KeyOf(t.Children[i],h);
                return h;
            }
        }
    }

    /// <summary>One soft patch of shade on the floor. Long and Wide are radii in metres; Turn is the direction of Long.</summary>
    public struct FloorShade
    {
        public float X,Z,Long,Wide,DirX,DirZ,Strength;
        public FloorShade(float x,float z,float along,float wide,float dirX,float dirZ,float strength)
        {X=x;Z=z;Long=along;Wide=wide;DirX=dirX;DirZ=dirZ;Strength=strength;}
    }

    /// <summary>Orthographic 3D renderer. Fixed restaurant surfaces are lit and supersampled
    /// once, while animated models share their depth buffer and are transformed each frame.</summary>
    public sealed class Raster : IDisposable
    {
        public const float C=.95557f, S=.29476f, Pitch=.669131f, Lift=.743145f;
        public readonly int Width,Height;
        public readonly int[] Pixels;
        public readonly float[] Depth;
        public float Scale, CX,CY;
        public int Triangles;
        private GCHandle pinned;
        public readonly Bitmap Surface;
        private Vertex[] projected=new Vertex[1024];
        // Room bake only: packed normal (10+10 bits) and surface number (12 bits) per pixel, shaded later in ShadeRoom.
        private int[] facing;
        private readonly List<Surface> surfaces=new List<Surface>();
        private readonly Dictionary<long,int> shared=new Dictionary<long,int>();
        public float ShearX=.51f,ShearZ=.39f; // sun slant used by depth-only maps; zero looks straight down
        public string Skip;                   // group name left out of a depth-only map
        public bool Rim;                      // characters get an edge light
        public bool Fine;                     // use the smoother Mid meshes for parts wider than 24 final pixels
        private bool[] hidden=new bool[1024]; // vertices that face away; a triangle with three of them is skipped
        public void PrepareBake(){facing=new int[Depth.Length];surfaces.Add(null);}
        public struct Vertex
        {
            public float X,Y,Z,A,B; // A and B are the normal along screen right and screen down
            public Vertex(float x,float y,float z,float a,float b){X=x;Y=y;Z=z;A=a;B=b;}
        }
        public Raster(int width,int height,float pixelsPerMeter,bool display)
        {
            Width=width;Height=height;Scale=pixelsPerMeter;CX=width/2;CY=height/2;
            Depth=new float[width*height];
            if(display)
            {
                Pixels=new int[Depth.Length];
                pinned=GCHandle.Alloc(Pixels,GCHandleType.Pinned);
                Surface=new Bitmap(width,height,width*4,PixelFormat.Format32bppPArgb,pinned.AddrOfPinnedObject());
            }
            Clear();
        }
        /// <summary>An offscreen sheet for one model at several times the final resolution. No bitmap is attached.</summary>
        public static Raster Offscreen(int width,int height,float pixelsPerMeter){return new Raster(width,height,pixelsPerMeter);}
        private Raster(int width,int height,float pixelsPerMeter)
        {
            Width=width;Height=height;Scale=pixelsPerMeter;Depth=new float[width*height];Pixels=new int[Depth.Length];
            sheet=true;x1=width;y1=height;Wipe();
        }
        private readonly bool sheet;private int x0,y0,x1,y1; // the part of the sheet drawn on since the last wipe
        private void Wipe()
        {
            for(int y=y0;y<y1;y++)for(int i=y*Width+x0,end=y*Width+x1;i<end;i++)Depth[i]=-1000;
            x0=Width;y0=Height;x1=y1=0;
        }
        public void Dispose()
        {
            if(Surface!=null)Surface.Dispose();
            if(pinned.IsAllocated)pinned.Free();
        }
        public void Clear()
        {
            for(int i=0;i<Depth.Length;i++)Depth[i]=-1000;
            if(Pixels!=null)for(int i=0;i<Pixels.Length;i++)Pixels[i]=unchecked((int)0xFFE4ECDC);
            Triangles=0;
        }
        public PointF Screen(float x,float y,float z)
        {
            return new PointF(CX+Scale*(x*C+z*S),CY+Scale*((x*S-z*C)*Pitch-y*Lift));
        }
        public PointF Screen(FloorPoint p,float h=0){return Screen(p.X,h,p.Z);}
        public FloorPoint ToFloor(float x,float y)
        {
            float a=(x-CX)/Scale,b=(y-CY)/(Pitch*Scale);
            return new FloorPoint(a*C+b*S,a*S-b*C);
        }
        public static float Near(float x,float y,float z){return (x*S-z*C)*Lift+y*Pitch;}
        public void CopyFrom(Raster room,int sx,int sy)
        {
            CX=room.CX-sx;CY=room.CY-sy;
            int origin=sy*room.Width+sx;
            for(int y=0;y<Height;y++,origin+=room.Width)
            {
                Array.Copy(room.Pixels,origin,Pixels,y*Width,Width);
                Array.Copy(room.Depth,origin,Depth,y*Width,Width);
            }
            Triangles=0;
        }

        public void Draw(Transform group,Pose parent,bool lod,bool sunPass)
        {
            if(!group.activeSelf||Skip!=null&&group.name==Skip)return;
            Pose world=parent.Apply(group);
            if(group.IsHub)group.World=world;
            if(group.Geometry!=null)
                Render(Fine&&Math.Max(world.right.magnitude,Math.Max(world.up.magnitude,world.front.magnitude))*Scale>24*Fold?group.Geometry.Mid:Fine||lod?group.Geometry.Lod:group.Geometry,world,group,sunPass);
            for(int i=0;i<group.Children.Count;i++) Draw(group.Children[i],world,lod,sunPass);
        }

        private void Render(ShapeMesh data,Pose local,Transform node,bool sunPass)
        {
            int tint=node.Tint;Finish finish=node.Finish;float lean=node.Hub==null?0:node.HubBlend;Vector3 hub=lean>0?node.Hub.World.origin:Vector3.zero;
            float bx0=1e9f,by0=1e9f,bx1=-1e9f,by1=-1e9f;
            Vector3[] pos=data.Vertices,norm=data.Normals;
            int[] index=data.Indices;
            if(projected.Length<pos.Length){projected=new Vertex[pos.Length];hidden=new bool[pos.Length];}
            Vector3 a=local.right,b=local.up,c=local.front,at=local.origin;
            // Inverse transpose of the model basis preserves normals under non-uniform scaling.
            Vector3 nx=Vector3.Cross(b,c);
            Vector3 ny=Vector3.Cross(c,a);
            Vector3 nz=Vector3.Cross(a,b);
            if(Vector3.Dot(a,nx)<0){nx=nx*-1;ny=ny*-1;nz=nz*-1;}
            for(int i=0;i<pos.Length;i++)
            {
                Vector3 v=pos[i];
                float x=at.x+v.x*a.x+v.y*b.x+v.z*c.x;
                float y=at.y+v.x*a.y+v.y*b.y+v.z*c.y;
                float z=at.z+v.x*a.z+v.y*b.z+v.z*c.z;
                if(sunPass)
                {
                    projected[i]=new Vertex(CX+Scale*(x+y*ShearX),CY+Scale*(z+y*ShearZ),y,0,0);
                    continue;
                }
                Vector3 n=norm[i];
                float dx=nx.x*n.x+ny.x*n.y+nz.x*n.z;
                float dy=nx.y*n.x+ny.y*n.y+nz.y*n.z;
                float dz=nx.z*n.x+ny.z*n.y+nz.z*n.z;
                float inv=1/(float)Math.Sqrt(dx*dx+dy*dy+dz*dz+1e-16f);
                dx*=inv;dy*=inv;dz*=inv;
                hidden[i]=dx*S*Lift+dy*Pitch-dz*C*Lift<-.10f;
                if(lean>0)
                {
                    Vector3 away=(new Vector3(x,y,z)-hub).normalized,soft=(new Vector3(dx,dy,dz)*(1-lean)+away*lean).normalized;
                    dx=soft.x;dy=soft.y;dz=soft.z;
                }
                float px=CX+Scale*(x*C+z*S),py=CY+Scale*((x*S-z*C)*Pitch-y*Lift);
                if(sheet){if(px<bx0)bx0=px;if(px>bx1)bx1=px;if(py<by0)by0=py;if(py>by1)by1=py;}
                projected[i]=new Vertex(px,py,Near(x,y,z),
                    dx*C+dz*S,(dx*S-dz*C)*Pitch-dy*Lift);
            }
            if(sunPass)
                for(int i=0;i<index.Length;i+=3)FillDepth(ref projected[index[i]],ref projected[index[i+1]],ref projected[index[i+2]]);
            else
            {
                int id=facing==null?0:SurfaceId(local,tint,finish);
                int[] table=null;
                if(facing==null)
                {
                    int key=(tint&0xffffff)<<1|(Rim?1:0);
                    if(node.Shade==null||node.ShadeKey!=key){node.Shade=Lighting.Table(tint,finish,Rim);node.ShadeKey=key;}
                    table=node.Shade;
                    if(sheet)
                    {
                        x0=Math.Max(0,Math.Min(x0,(int)bx0-1));y0=Math.Max(0,Math.Min(y0,(int)by0-1));
                        x1=Math.Min(Width,Math.Max(x1,(int)bx1+2));y1=Math.Min(Height,Math.Max(y1,(int)by1+2));
                    }
                }
                for(int i=0;i<index.Length;i+=3)if(!hidden[index[i]]||!hidden[index[i+1]]||!hidden[index[i+2]])Fill(ref projected[index[i]],ref projected[index[i+1]],ref projected[index[i+2]],table,id);
            }
            Triangles+=index.Length/3;
        }

        private int SurfaceId(Pose local,int tint,Finish finish)
        {
            int id;long key=((long)tint&0xffffff)<<20|(uint)System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(finish)&0xfffff;
            bool plain=finish.Pattern==Pattern.Plain;
            if(plain&&shared.TryGetValue(key,out id))return id;
            if(surfaces.Count>4095)return 1;
            id=surfaces.Count;
            surfaces.Add(new Surface{Tint=tint,Finish=finish,Center=local.origin,Seed=id,
                Half=new Vector3(local.right.magnitude*.5f,local.up.magnitude*.5f,local.front.magnitude*.5f)});
            if(plain)shared.Add(key,id);
            return id;
        }

        private bool Bounds(ref Vertex a,ref Vertex b,ref Vertex c,out int left,out int top,out int right,out int bottom)
        {
            float minX=a.X<b.X?a.X:b.X,maxX=a.X>b.X?a.X:b.X;
            float minY=a.Y<b.Y?a.Y:b.Y,maxY=a.Y>b.Y?a.Y:b.Y;
            if(c.X<minX)minX=c.X;if(c.X>maxX)maxX=c.X;
            if(c.Y<minY)minY=c.Y;if(c.Y>maxY)maxY=c.Y;
            left=top=right=bottom=0;
            if(maxX<.5f||maxY<.5f||minX>Width-.5f||minY>Height-.5f)return false;
            left=Math.Max(0,(int)(minX+.5f));top=Math.Max(0,(int)(minY+.5f));
            right=Math.Min(Width-1,(int)(maxX-.5f));bottom=Math.Min(Height-1,(int)(maxY-.5f));
            return left<=right&&top<=bottom;
        }

        private void Fill(ref Vertex a,ref Vertex b,ref Vertex c,int[] table,int id)
        {
            float dx1=b.X-a.X,dy1=b.Y-a.Y,dx2=c.X-a.X,dy2=c.Y-a.Y;
            float area=dx1*dy2-dx2*dy1;
            if(area>-.0001f&&area<.0001f)return;
            int left,top,right,bottom;
            if(!Bounds(ref a,ref b,ref c,out left,out top,out right,out bottom))return;
            float k=1/area,ux=dy2*k,uy=-dx2*k,vx=-dy1*k,vy=dx1*k;
            float u0=(left+.5f-a.X)*ux+(top+.5f-a.Y)*uy;
            float v0=(left+.5f-a.X)*vx+(top+.5f-a.Y)*vy;
            float dz1=b.Z-a.Z,dz2=c.Z-a.Z;
            // The normal goes straight to table (or packed) coordinates, so a pixel costs two interpolations and one read.
            float span=(table!=null?Lighting.Size-1:1023)*.5f;
            float a0=(a.A+1)*span+.5f,a1=(b.A-a.A)*span,a2=(c.A-a.A)*span;
            float b0=(a.B+1)*span+.5f,b1=(b.B-a.B)*span,b2=(c.B-a.B)*span;
            int offset=top*Width+left;
            float[] depth=Depth;
            int[] target=table!=null?Pixels:facing;
            for(int py=top;py<=bottom;py++,offset+=Width,u0+=uy,v0+=vy)
            {
                int at=offset;
                float u=u0,v=v0;
                for(int px=left;px<=right;px++,at++,u+=ux,v+=vx)
                {
                    if(u<-.00001f||v<-.00001f||u+v>1.00001f)continue;
                    float z=a.Z+dz1*u+dz2*v;
                    if(depth[at]>=z)continue;
                    depth[at]=z;
                    int i=(int)(a0+a1*u+a2*v),j=(int)(b0+b1*u+b2*v);
                    target[at]=table!=null?table[j*Lighting.Size+i]:j<<22|i<<12|id;
                }
            }
        }
        private void FillDepth(ref Vertex a,ref Vertex b,ref Vertex c)
        {
            float dx1=b.X-a.X,dy1=b.Y-a.Y,dx2=c.X-a.X,dy2=c.Y-a.Y;
            float area=dx1*dy2-dx2*dy1;
            if(area>-.0001f&&area<.0001f)return;
            int left,top,right,bottom;
            if(!Bounds(ref a,ref b,ref c,out left,out top,out right,out bottom))return;
            float k=1/area,ux=dy2*k,uy=-dx2*k,vx=-dy1*k,vy=dx1*k;
            float u0=(left+.5f-a.X)*ux+(top+.5f-a.Y)*uy,v0=(left+.5f-a.X)*vx+(top+.5f-a.Y)*vy;
            float dz1=b.Z-a.Z,dz2=c.Z-a.Z;int offset=top*Width+left;float[] depth=Depth;
            for(int py=top;py<=bottom;py++,offset+=Width,u0+=uy,v0+=vy)
            {
                int at=offset;float u=u0,v=v0;
                for(int px=left;px<=right;px++,at++,u+=ux,v+=vx)
                {
                    if(u<-.00001f||v<-.00001f||u+v>1.00001f)continue;
                    float z=a.Z+dz1*u+dz2*v;if(depth[at]<z)depth[at]=z;
                }
            }
        }

        /// <summary>World position of a pixel, from its place on screen and its depth.</summary>
        private Vector3 WorldAt(int x,int y,float depth)
        {
            float u=(x+.5f-CX)/Scale,h=(y+.5f-CY)/Scale,v=Pitch*h+Lift*depth;
            return new Vector3(C*u+S*v,Pitch*depth-Lift*h,S*u-C*v);
        }

        // Corner occlusion for the whole room, at half the final resolution because it changes slowly. Each point looks around itself in world space
        // and counts how much of its sky is taken by nearby surfaces, so walls, counters and shelves darken where they meet.
        private float[] Corners()
        {
            const int count=14,turns=16;const float radius=.44f;
            int w=Width/4,h=Height/4;float[] open=new float[w*h],soft=new float[w*h];
            Vector3[] rays=new Vector3[count*turns];Random rng=new Random(41);
            for(int i=0;i<rays.Length;i++)
            {
                Vector3 d;do d=new Vector3((float)rng.NextDouble()*2-1,(float)rng.NextDouble()*2-1,(float)rng.NextDouble()*2-1);while(d.magnitude>1||d.magnitude<.1f);
                float near=(i%count+.6f)/count;rays[i]=d.normalized*(radius*(.10f+.90f*near*near));
            }
            Parallel.For(0,h,delegate(int y)
            {
                for(int x=0;x<w;x++)
                {
                    int at=(y*4+1)*Width+x*4+1,o=y*w+x;float d=Depth[at];open[o]=1;
                    if(d<-200)continue;
                    int f=facing[at];Vector3 n=Lighting.Normal((f>>12&1023)/511.5f-1,((f>>22)&1023)/511.5f-1);
                    Vector3 p=WorldAt(x*4+1,y*4+1,d)+n*.022f;float shut=0;int turn=((x&3)+(y&3)*4)*count;
                    for(int i=0;i<count;i++)
                    {
                        Vector3 q=rays[turn+i];if(Vector3.Dot(q,n)<0)q=q*-1;q=p+q;
                        int sx=(int)(CX+Scale*(q.x*C+q.z*S)),sy=(int)(CY+Scale*((q.x*S-q.z*C)*Pitch-q.y*Lift));
                        if(sx<0||sy<0||sx>=Width||sy>=Height)continue;
                        float gap=Depth[sy*Width+sx]-Near(q.x,q.y,q.z);
                        if(gap>.012f&&gap<.85f)shut+=1-gap*.9f;
                    }
                    open[o]=1-Math.Min(1,shut/count*1.45f);
                }
            });
            // A 4 x 4 average hides the ray pattern; the depth test keeps shade from leaking over edges.
            Parallel.For(0,h,delegate(int y)
            {
                for(int x=0;x<w;x++)
                {
                    float d=Depth[(y*4+1)*Width+x*4+1],sum=0;int hits=0;
                    for(int j=-2;j<2;j++)for(int i=-2;i<2;i++)
                    {
                        int sx=x+i,sy=y+j;if(sx<0||sy<0||sx>=w||sy>=h)continue;
                        if(Math.Abs(Depth[(sy*4+1)*Width+sx*4+1]-d)>.17f)continue;
                        sum+=open[sy*w+sx];hits++;
                    }
                    soft[y*w+x]=hits==0?1:sum/hits;
                }
            });
            return soft;
        }
        // Height map from straight above, softened: how crowded each spot of floor is by furniture and walls.
        private static float[] Crowding(Raster top)
        {
            int w=top.Width,h=top.Height;float[] a=new float[w*h],b=new float[w*h];
            for(int i=0;i<a.Length;i++)a[i]=Mathf.Clamp((top.Depth[i]-.10f)/.42f,0,1);
            int reach=Math.Max(1,(int)(top.Scale*.17f));
            for(int pass=0;pass<3;pass++)
            {
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                {float s=0;for(int k=-reach;k<=reach;k++)s+=a[y*w+Math.Max(0,Math.Min(w-1,x+k))];b[y*w+x]=s/(reach*2+1);}
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                {float s=0;for(int k=-reach;k<=reach;k++)s+=b[Math.Max(0,Math.Min(h-1,y+k))*w+x];a[y*w+x]=s/(reach*2+1);}
            }
            return a;
        }

        /// <summary>Turns the baked normals into the finished room: textures, sun with soft shadow edges, hemisphere fill and occlusion.</summary>
        public void ShadeRoom(Raster sunMap,Raster topMap)
        {
            float[] corners=Corners(),crowd=Crowding(topMap);
            // Work in 2 x 2 blocks, the size of one final pixel. Where a block lies inside one plain surface a single sample is
            // enough; oak takes two; brick and every edge keep all four, so outlines and mortar stay smooth.
            Parallel.For(0,Height/2,delegate(int row)
            {
                for(int x=0;x<Width-1;x+=2)
                {
                    int at=row*2*Width+x,f=facing[at],id=f&4095,down=at+Width;
                    bool whole=id!=0&&(facing[at+1]&4095)==id&&(facing[down]&4095)==id&&(facing[down+1]&4095)==id&&
                        Close(f,facing[down+1])&&Math.Abs(Depth[at]-Depth[down+1])<.05f;
                    Pattern pattern=id==0?Pattern.Plain:surfaces[id].Finish.Pattern;
                    if(whole&&pattern==Pattern.Plain)
                    {ShadePixel(x,row*2,sunMap,topMap,corners,crowd);Pixels[at+1]=Pixels[down]=Pixels[down+1]=Pixels[at];continue;}
                    ShadePixel(x,row*2,sunMap,topMap,corners,crowd);ShadePixel(x+1,row*2+1,sunMap,topMap,corners,crowd);
                    if(whole&&pattern==Pattern.Oak){Pixels[at+1]=Pixels[at];Pixels[down]=Pixels[down+1];continue;}
                    ShadePixel(x+1,row*2,sunMap,topMap,corners,crowd);ShadePixel(x,row*2+1,sunMap,topMap,corners,crowd);
                }
            });
            facing=null;surfaces.Clear();shared.Clear();
        }
        private static bool Close(int a,int b)
        {return Math.Abs((a>>12&1023)-(b>>12&1023))<22&&Math.Abs((a>>22&1023)-(b>>22&1023))<22;}
        private void ShadePixel(int x,int y,Raster sunMap,Raster topMap,float[] corners,float[] crowd)
        {
                    int at=y*Width+x;float d=Depth[at];if(d<-200)return;
                    int f=facing[at];Surface s=surfaces[f&4095];Finish finish=s.Finish;
                    float r=Lighting.Linear[s.Tint>>16&255],g=Lighting.Linear[s.Tint>>8&255],b=Lighting.Linear[s.Tint&255];
                    if(finish.Glows){Pixels[at]=Lighting.Pack(r*1.12f,g*1.10f,b*1.06f);return;}
                    Vector3 n=Lighting.Normal((f>>12&1023)/511.5f-1,((f>>22)&1023)/511.5f-1),flat=n,p=WorldAt(x,y,d);
                    float shiny=1;
                    if(finish.Pattern!=Pattern.Plain)Texture(s,p,ref n,ref r,ref g,ref b,ref shiny);
                    // Sun shadow, averaged over a 5 x 5 patch for a soft edge.
                    float lit=1;Vector3 from=p+flat*.03f;
                    int lx=(int)(sunMap.CX+(from.x+from.y*sunMap.ShearX)*sunMap.Scale),lz=(int)(sunMap.CY+(from.z+from.y*sunMap.ShearZ)*sunMap.Scale);
                    if(lx>2&&lz>2&&lx<sunMap.Width-3&&lz<sunMap.Height-3)
                    {
                        int hits=0,center=lz*sunMap.Width+lx;float cutoff=from.y+.055f;
                        for(int j=-2;j<=2;j++)for(int i=-2;i<=2;i++)if(sunMap.Depth[center+j*sunMap.Width+i]>cutoff)hits++;
                        lit=1-hits*(.62f/25);
                    }
                    float open=Corner(corners,x,y,d);
                    int tx=(int)(topMap.CX+p.x*topMap.Scale),tz=(int)(topMap.CY+p.z*topMap.Scale);
                    bool inside=tx>=0&&tz>=0&&tx<topMap.Width&&tz<topMap.Height;
                    if(inside&&flat.y>.8f&&p.y<.09f)open*=1-.62f*crowd[tz*topMap.Width+tx];          // floor beside furniture and walls
                    else if(flat.y<.6f&&p.y>-.05f&&p.y<.9f)open*=1-.30f*Mathf.Exp(-Math.Max(0,p.y)*5.5f); // foot of walls and cabinets
                    lit*=.45f+.55f*open;
                    Vector3 light,shine;
                    Lighting.At(n,finish.Specular*shiny,finish.Gloss,lit,.18f+.82f*open,false,out light,out shine);
                    Pixels[at]=Lighting.Pack(r*light.x+shine.x,g*light.y+shine.y,b*light.z+shine.z);
        }
        // Blend the four nearest occlusion samples, trusting only those at a similar depth so shade stays on its own surface.
        private float Corner(float[] corners,int x,int y,float d)
        {
            int w=Width/4,h=Height/4;float fx=(x-1)*.25f,fy=(y-1)*.25f;int ix=Math.Max(0,Math.Min(w-2,(int)fx)),iy=Math.Max(0,Math.Min(h-2,(int)fy));
            fx=Mathf.Clamp(fx-ix,0,1);fy=Mathf.Clamp(fy-iy,0,1);float sum=0,weight=0;
            for(int j=0;j<2;j++)for(int i=0;i<2;i++)
            {
                float gap=Math.Abs(Depth[((iy+j)*4+1)*Width+(ix+i)*4+1]-d),k=((i==0?1-fx:fx)*(j==0?1-fy:fy)+.02f)/(.0004f+gap*gap*gap*gap*400);
                sum+=corners[(iy+j)*w+ix+i]*k;weight+=k;
            }
            return sum/weight;
        }
        private static void Texture(Surface s,Vector3 p,ref Vector3 n,ref float r,ref float g,ref float b,ref float shiny)
        {
            if(s.Finish.Pattern==Pattern.Glass){SurfaceTexture.Glass(p-s.Center,s.Half,ref r,ref g,ref b);return;}
            if(s.Finish.Pattern==Pattern.Oak){SurfaceTexture.Oak(s,p,ref n,ref r,ref g,ref b,ref shiny);return;}
            Vector3 q=p-s.Center,side=new Vector3(0,0,1);
            if(s.Finish.Pattern==Pattern.BrickArch)
            {
                if(Math.Abs(n.z)>.7f){SurfaceTexture.Brick(q.x,q.y,.31f,.145f,s.Seed,Vector3.right,Vector3.up,.42f,ref n,ref r,ref g,ref b,ref shiny);return;}
                // Courses run along the vault and climb over it, so v is the distance around the arch.
                float t=(float)Math.Atan2(Math.Max(0,q.y)/s.Half.y,q.x/s.Half.x),v=q.y<0?(q.x>0?q.y:2.733f-q.y):t*.87f;
                Vector3 around=q.y<0?Vector3.up*(q.x>0?1:-1):new Vector3(-s.Half.x*Mathf.Sin(t),s.Half.y*Mathf.Cos(t),0).normalized;
                SurfaceTexture.Brick(q.z,v+4,.31f,.1519f,s.Seed,side,around,.42f,ref n,ref r,ref g,ref b,ref shiny);return;
            }
            bool fire=s.Finish.Pattern==Pattern.Firebrick;
            float along=Math.Abs(n.x)>.7f?q.z:q.x;Vector3 axis=Math.Abs(n.x)>.7f?side:Vector3.right;
            if(!fire&&s.Half.x<.4f){along=(float)Math.Atan2(q.x,q.z)*s.Half.x;axis=new Vector3(q.z,0,-q.x).normalized;if(n.y>.8f)return;} // round chimney
            SurfaceTexture.Brick(along,q.y+4,fire?.24f:.29f,fire?.11f:.135f,s.Seed,axis,Vector3.up,fire?-.40f:1,ref n,ref r,ref g,ref b,ref shiny);
            if(fire){float glow=.55f*Mathf.Exp(-Math.Max(0,q.y+.45f)*3.2f);r+=glow*.60f;g+=glow*.20f;b+=glow*.05f;}
        }

        // ---------------------------------------------------------------- sprites
        public const int Fold=3; // samples per final pixel, each way: the same as HeroGirl
        /// <summary>Screen box of a model in final pixels, measured from the frame's origin.</summary>
        private static void Measure(Transform node,Pose parent,float scale,ref float left,ref float top,ref float right,ref float bottom)
        {
            if(!node.activeSelf)return;
            Pose w=parent.Apply(node);
            if(node.Geometry!=null)
                for(int i=0;i<8;i++)
                {
                    Vector3 p=w.origin+w.right*((i&1)==0?-.56f:.56f)+w.up*((i&2)==0?-.56f:.56f)+w.front*((i&4)==0?-.56f:.56f);
                    float x=scale*(p.x*C+p.z*S),y=scale*((p.x*S-p.z*C)*Pitch-p.y*Lift);
                    if(x<left)left=x;if(x>right)right=x;if(y<top)top=y;if(y>bottom)bottom=y;
                }
            for(int i=0;i<node.Children.Count;i++)Measure(node.Children[i],w,scale,ref left,ref top,ref right,ref bottom);
        }
        /// <summary>Draw models onto this sheet and shrink them into an anti-aliased sprite. Returns false if they do not fit.</summary>
        public bool Print(Sprite into,Transform[] nodes,Pose[] parents,int count)
        {
            float l=1e9f,t=1e9f,r=-1e9f,b=-1e9f,scale=Scale/Fold;
            for(int i=0;i<count;i++)Measure(nodes[i],parents[i],scale,ref l,ref t,ref r,ref b);
            into.W=into.H=0;if(r<l)return true;
            into.X=(int)Math.Floor(l)-1;into.Y=(int)Math.Floor(t)-1;
            int w=(int)Math.Ceiling(r)+2-into.X,h=(int)Math.Ceiling(b)+2-into.Y;
            if(w*Fold>Width||h*Fold>Height)return false;
            Wipe();CX=-into.X*Fold;CY=-into.Y*Fold;
            for(int i=0;i<count;i++)Draw(nodes[i],parents[i],false,false);
            into.Resize(w,h);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                int hits=0,cr=0,cg=0,cb=0;float near=-1000;
                for(int j=0;j<Fold;j++)for(int k=0,at=(y*Fold+j)*Width+x*Fold;k<Fold;k++,at++)
                {
                    float d=Depth[at];if(d<-900)continue;
                    int c=Pixels[at];hits++;cr+=c>>16&255;cg+=c>>8&255;cb+=c&255;if(d>near)near=d;
                }
                int o=y*w+x;into.Cover[o]=(byte)hits;into.Near[o]=near;
                if(hits>0)into.Color[o]=cr/(Fold*Fold)<<16|cg/(Fold*Fold)<<8|cb/(Fold*Fold);
            }
            return true;
        }
        /// <summary>Lay a sprite into the frame behind anything nearer.</summary>
        public void Blit(Sprite s)
        {
            int ox=(int)CX+s.X,oy=(int)CY+s.Y;const int full=Fold*Fold;
            for(int y=Math.Max(0,-oy);y<s.H&&y+oy<Height;y++)
                for(int x=Math.Max(0,-ox),i=y*s.W+x,at=(y+oy)*Width+ox+x;x<s.W&&x+ox<Width;x++,i++,at++)
                {
                    int hits=s.Cover[i];if(hits==0||s.Near[i]<=Depth[at])continue;
                    int c=s.Color[i];
                    if(hits<full)
                    {
                        int old=Pixels[at],rest=full-hits;
                        c=(c>>16&255)+(old>>16&255)*rest/full<<16|(c>>8&255)+(old>>8&255)*rest/full<<8|(c&255)+(old&255)*rest/full;
                    }
                    Pixels[at]=unchecked((int)0xff000000)|c;
                    if(hits*2>=full)Depth[at]=s.Near[i];
                }
        }
        /// <summary>Warm light spilling onto the floor, for the oven mouth.</summary>
        public void GlowFloor(float cx,float cz,float radius,float strength)
        {
            PointF c=Screen(cx,0,cz);float e=radius*Scale;
            for(int y=Math.Max(0,(int)(c.Y-e*Pitch));y<Math.Min(Height,(int)(c.Y+e*Pitch)+1);y++)
            {
                float down=(y+.5f-CY)/(Pitch*Scale),ground=down*Lift;
                for(int x=Math.Max(0,(int)(c.X-e));x<Math.Min(Width,(int)(c.X+e)+1);x++)
                {
                    int at=y*Width+x;float gap=Depth[at]-ground;if(gap>.035f||gap<-.05f)continue;
                    float across=(x+.5f-CX)/Scale,dx=across*C+down*S-cx,dz=across*S-down*C-cz,k=1-(dx*dx+dz*dz)/(radius*radius);
                    if(k<=0)continue;k*=k*strength;int p=Pixels[at];
                    Pixels[at]=unchecked((int)0xff000000)|Math.Min(255,(p>>16&255)+(int)(k*62))<<16|Math.Min(255,(p>>8&255)+(int)(k*24))<<8|Math.Max(0,(p&255)-(int)(k*10));
                }
            }
        }

        /// <summary>Soft shade under the characters. Patches overlap by multiplying, and only floor pixels are touched.</summary>
        public void ShadeFloor(FloorShade[] patches,int count)
        {
            if(count==0)return;
            float x0=1e9f,x1=-1e9f,y0=1e9f,y1=-1e9f;
            for(int i=0;i<count;i++)
            {
                PointF c=Screen(patches[i].X,0,patches[i].Z);float e=Math.Max(patches[i].Long,patches[i].Wide)*Scale;
                x0=Math.Min(x0,c.X-e);x1=Math.Max(x1,c.X+e);y0=Math.Min(y0,c.Y-e*Pitch);y1=Math.Max(y1,c.Y+e*Pitch);
            }
            int left=Math.Max(0,(int)x0),right=Math.Min(Width-1,(int)x1),top=Math.Max(0,(int)y0),bottom=Math.Min(Height-1,(int)y1);
            for(int y=top;y<=bottom;y++)
            {
                float down=(y+.5f-CY)/(Pitch*Scale),ground=down*Lift;
                for(int x=left;x<=right;x++)
                {
                    int at=y*Width+x;float gap=Depth[at]-ground;
                    if(gap>.035f||gap<-.05f)continue;
                    float across=(x+.5f-CX)/Scale,wx=across*C+down*S,wz=across*S-down*C,keep=1;
                    for(int i=0;i<count;i++)
                    {
                        float dx=wx-patches[i].X,dz=wz-patches[i].Z;
                        float l=(dx*patches[i].DirX+dz*patches[i].DirZ)/patches[i].Long,w=(dz*patches[i].DirX-dx*patches[i].DirZ)/patches[i].Wide;
                        float e=1-l*l-w*w;if(e>0)keep*=1-patches[i].Strength*e*e*(3-2*e);
                    }
                    if(keep<.998f)Pixels[at]=ShadowTone(Pixels[at],1-keep);
                }
            }
        }
        private static int ShadowTone(int color,float amt)
        {
            int r=(color>>16)&255,g=(color>>8)&255,b=color&255;
            return unchecked((int)0xff000000) |
                ((int)(r*(1-amt*.78f))<<16) | ((int)(g*(1-amt*.90f))<<8) | (int)(b*(1-amt*.90f));
        }

        // ---------------------------------------------------------------- final pass
        private const int Rings=48;
        private static int[] grade;      // [ring][channel][value], each already shifted into place
        private byte[] ring;
        private static float Filmic(float x){return x*(2.51f*x+.03f)/(x*(2.43f*x+.59f)+.14f);} // Narkowicz's ACES fit
        /// <summary>ACES-style contrast with white kept white, then a gentle warm falloff toward the corners. The HUD is drawn after this.</summary>
        public void Grade()
        {
            if(grade==null)
            {
                int[] made=new int[Rings*768];const float exposure=.80f,mix=.66f;float white=Filmic(exposure*1.06f);
                for(int k=0;k<Rings;k++)
                {
                    float edge=k/(Rings-1f);float[] warm={1-.095f*edge,1-.125f*edge,1-.160f*edge};
                    for(int c=0;c<3;c++)for(int v=0;v<256;v++)
                    {
                        float x=Lighting.Linear[v],y=x+(Math.Min(1,Filmic(x*exposure)/white)-x)*mix;
                        made[(k*3+c)*256+v]=(int)(Lighting.Display(y)*warm[c]+.5f)<<(16-8*c);
                    }
                }
                grade=made;
            }
            if(ring==null)
            {
                byte[] made=new byte[Width*Height];
                for(int y=0;y<Height;y++)for(int x=0;x<Width;x++)
                {
                    float dx=(x+.5f)/Width*2-1,dy=(y+.5f)/Height*2-1,e=Mathf.Clamp(((float)Math.Sqrt(dx*dx*.92f+dy*dy)-.52f)/.86f,0,1);
                    // A checker offset between rings hides the steps.
                    made[y*Width+x]=(byte)Math.Min(Rings-1,(int)(e*e*(3-2*e)*(Rings-1)+((x+y&1)==0?.25f:.75f)));
                }
                ring=made;
            }
            Parallel.For(0,8,delegate(int band)
            {
                int[] table=grade,p=Pixels;byte[] r=ring;
                for(int i=Depth.Length/8*band,end=band==7?Depth.Length:i+Depth.Length/8;i<end;i++)
                {
                    int c=p[i],k=r[i]*768;
                    p[i]=unchecked((int)0xff000000)|table[k+(c>>16&255)]|table[k+256+(c>>8&255)]|table[k+512+(c&255)];
                }
            });
        }

        // Resolve a double-resolution render with a nearest-surface depth test for later moving models.
        public void Resolve(Raster source)
        {
            for(int y=0;y<Height;y++)
            {
                int start=y*2*source.Width;
                for(int x=0;x<Width;x++)
                {
                    int i=y*Width+x,k=start+x*2,j=k+source.Width;
                    int a=source.Pixels[k],b=source.Pixels[k+1],c=source.Pixels[j],d=source.Pixels[j+1];
                    int rb=((a&0xff00ff)+(b&0xff00ff)+(c&0xff00ff)+(d&0xff00ff))>>2;
                    int green=((a&0xff00)+(b&0xff00)+(c&0xff00)+(d&0xff00))>>2;
                    Pixels[i]=unchecked((int)0xff000000)|(rb&0xff00ff)|(green&0xff00);
                    Depth[i]=Math.Max(Math.Max(source.Depth[k],source.Depth[k+1]),Math.Max(source.Depth[j],source.Depth[j+1]));
                }
            }
        }
    }
}
