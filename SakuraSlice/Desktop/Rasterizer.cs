using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SakuraSlice
{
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
        public struct Vertex
        {
            public float X,Y,Z,Light;
            public Vertex(float x,float y,float z,float l){X=x;Y=y;Z=z;Light=l;}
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
            if(!group.activeSelf)return;
            Pose world=parent.Apply(group);
            if(group.Geometry!=null)
                Render(lod?group.Geometry.Lod:group.Geometry,world,group.Tint,sunPass);
            for(int i=0;i<group.Children.Count;i++) Draw(group.Children[i],world,lod,sunPass);
        }

        private void Render(ShapeMesh data,Pose local,int tint,bool sunPass)
        {
            Vector3[] pos=data.Vertices,norm=data.Normals;
            int[] index=data.Indices;
            if(projected.Length<pos.Length)projected=new Vertex[pos.Length];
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
                    projected[i]=new Vertex(CX+Scale*(x+y*.51f),CY+Scale*(z+y*.39f),y,1);
                    continue;
                }
                Vector3 n=norm[i];
                float dx=nx.x*n.x+ny.x*n.y+nz.x*n.z;
                float dy=nx.y*n.x+ny.y*n.y+nz.y*n.z;
                float dz=nx.z*n.x+ny.z*n.y+nz.z*n.z;
                float inv=1/(float)Math.Sqrt(dx*dx+dy*dy+dz*dz+1e-16f);
                dx*=inv;dy*=inv;dz*=inv;
                float intensity=dy*.84f-dx*.43f-dz*.33f;
                float shade=.815f+.15f*dy+.142f*Math.Max(0,intensity);
                if(intensity<0)shade-=.067f;
                if(tint==0xFF985C||tint==0xFFE2A2)shade=1.095f;
                projected[i]=new Vertex(CX+Scale*(x*C+z*S),CY+Scale*((x*S-z*C)*Pitch-y*Lift),
                    Near(x,y,z),shade);
            }
            for(int i=0;i<index.Length;i+=3)
                Fill(projected[index[i]],projected[index[i+1]],projected[index[i+2]],tint);
            Triangles+=index.Length/3;
        }

        private static int Shade(int tint,float factor)
        {
            int r=(int)((tint>>16)*factor);
            int g=(int)(((tint>>8)&255)*factor);
            int b=(int)((tint&255)*(.17f+.83f*factor));
            return unchecked((int)0xff000000) | (Math.Min(255,r)<<16)|(Math.Min(255,g)<<8)|Math.Min(255,b);
        }

        private void Fill(Vertex a,Vertex b,Vertex c,int tint)
        {
            float dx1=b.X-a.X,dy1=b.Y-a.Y,dx2=c.X-a.X,dy2=c.Y-a.Y;
            float area=dx1*dy2-dx2*dy1;
            if(area>-.0001f&&area<.0001f)return;
            float minX=a.X<b.X?a.X:b.X,maxX=a.X>b.X?a.X:b.X;
            float minY=a.Y<b.Y?a.Y:b.Y,maxY=a.Y>b.Y?a.Y:b.Y;
            if(c.X<minX)minX=c.X;if(c.X>maxX)maxX=c.X;
            if(c.Y<minY)minY=c.Y;if(c.Y>maxY)maxY=c.Y;
            if(maxX<.5f||maxY<.5f||minX>Width-.5f||minY>Height-.5f)return;
            int left=Math.Max(0,(int)(minX+.5f)),top=Math.Max(0,(int)(minY+.5f));
            int right=Math.Min(Width-1,(int)(maxX-.5f)),bottom=Math.Min(Height-1,(int)(maxY-.5f));
            if(left>right||top>bottom)return;
            float k=1/area,ux=dy2*k,uy=-dx2*k,vx=-dy1*k,vy=dx1*k;
            float u0=(left+.5f-a.X)*ux+(top+.5f-a.Y)*uy;
            float v0=(left+.5f-a.X)*vx+(top+.5f-a.Y)*vy;
            float dz1=b.Z-a.Z,dz2=c.Z-a.Z,dl1=b.Light-a.Light,dl2=c.Light-a.Light;
            int offset=top*Width+left;
            float[] depth=Depth;
            int[] colors=Pixels;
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
                    if(colors!=null)colors[at]=Shade(tint,a.Light+dl1*u+dl2*v);
                }
            }
        }

        private static int ShadowTone(int color,float amt)
        {
            int r=(color>>16)&255,g=(color>>8)&255,b=color&255;
            return unchecked((int)0xff000000) |
                ((int)(r*(1-amt*.75f))<<16) | ((int)(g*(1-amt*.93f))<<8) | (int)(b*(1-amt*.60f));
        }

        public void LightRoom(Raster shadow)
        {
            int[] around={1,-1,Width,-Width,Width+1,-Width-1,Width-1,-Width+1};
            for(int y=0;y<Height;y++)
            {
                float h=(y+.5f-CY)/Scale;
                for(int x=0;x<Width;x++)
                {
                    int at=y*Width+x;
                    float depth=Depth[at];
                    if(depth<-200)continue;
                    float u=(x+.5f-CX)/Scale;
                    float v=Pitch*h+Lift*depth;
                    float worldX=C*u+S*v,worldZ=S*u-C*v,worldY=Pitch*depth-Lift*h;
                    int lightX=(int)(shadow.CX+(worldX+worldY*.51f)*shadow.Scale);
                    int lightZ=(int)(shadow.CY+(worldZ+worldY*.39f)*shadow.Scale);
                    float shade=0;
                    if(lightX>2&&lightZ>2&&lightX<shadow.Width-3&&lightZ<shadow.Height-3)
                    {
                        int hits=0,center=lightZ*shadow.Width+lightX;
                        float cutoff=worldY+.062f;
                        for(int row=-1;row<=1;row++)
                            for(int col=-1;col<=1;col++)
                                if(shadow.Depth[center+row*shadow.Width+col]>cutoff)hits++;
                        shade=hits*.019f;
                    }
                    if(x>10&&y>10&&x<Width-11&&y<Height-11)
                    {
                        for(int k=0;k<8;k++)
                        {
                            float delta=Depth[at+around[k]*6]-depth;
                            if(delta>.066f&&delta<1.07f) shade+=.018f*(1-delta*.68f);
                        }
                    }
                    Pixels[at]=ShadowTone(Pixels[at],shade);
                }
            }
        }

        public void Contact(Vector3 p,float width,float length,float opacity)
        {
            PointF point=Screen(p.x,p.y,p.z);
            float rx=width*Scale*.54f,ry=length*Scale*Pitch*.54f;
            int left=Math.Max(0,(int)(point.X-rx)),right=Math.Min(Width-1,(int)(point.X+rx));
            int top=Math.Max(0,(int)(point.Y-ry)),bottom=Math.Min(Height-1,(int)(point.Y+ry));
            float foot=Near(p.x,p.y,p.z);
            for(int y=top;y<=bottom;y++)
            {
                float sy=(y-point.Y)/ry;
                float allowed=foot+(y-point.Y)*Lift/(Scale*Pitch)+.13f;
                for(int x=left;x<=right;x++)
                {
                    int i=y*Width+x;
                    if(Depth[i]>allowed)continue;
                    float sx=(x-point.X)/rx;
                    float e=1-sx*sx-sy*sy;
                    if(e>0)Pixels[i]=ShadowTone(Pixels[i],opacity*e*e);
                }
            }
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
