using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace SakuraSlice
{
    /// <summary>A skinned, textured character with blended clips: the playable ribbon girl and the four shop assistants.
    /// Everything comes from an embedded file, HeroGirl.bytes by default, written by the character generators.
    /// Bone rotations are stored relative to the parent in model axes, so no bind matrices are needed.</summary>
    public sealed unsafe class HeroGirl
    {
        private sealed class Clip { public string Name; public bool Loop; public Vector3[] Hips; public Quaternion[] Turn; public int Frames; }
        private const int SS=3, MaxW=300, MaxH=330;          // sprite supersampling and its largest size in frame pixels
        private float WalkSpeed=1.04f, JogSpeed=3.7f, RunSpeed=5.1f;  // metres per second the clips were made for
        private float WalkStep=.971f, JogStep=1.85f, RunStep=2.21f;   // metres covered by one full cycle
        private float holdOut=.55f, holdUp=1.18f, lookUp=9;                     // where carried pizzas sit
        private const float CheerSeconds=.93f;
        private int bones,hips,head,neck;
        private int[] parent; private Vector3[] joint; private string[] names;
        private bool[] arms,torso,hairRoot;
        private Vector3[] pos,nrm; private float[] uv; private byte[] mat,ji,jw; private ushort[] tri;
        private readonly Dictionary<string,Clip> clips=new Dictionary<string,Clip>();
        private readonly int[][][] mips=new int[3][][];
        // working state
        private Quaternion[] now,other; private Vector3 hipNow,hipOther;
        private Quaternion[] world; private Vector3[] at; private float[] m;
        private float[] sx,sy,sz,lr,lg,lb,add;
        private readonly int[] color=new int[MaxW*MaxH*SS*SS]; private readonly float[] depth=new float[MaxW*MaxH*SS*SS];
        private float phase,speed,lastClock=-1,idleTime,carry,reach,wipe,cheer,wipeTime;
        private FloorPoint lastPos;
        public Vector3 CarryPoint;
        public float Speed {get{return speed;}}

        // Light for skin, hair and cloth by the direction a vertex faces on screen; see Lighting.Table for why that is enough.
        private const int Cells=64;
        private static readonly float[][] lights={Light(.07f,18),Light(.16f,26),Light(.05f,18)};
        private static float[] Light(float specular,float gloss)
        {
            float[] o=new float[Cells*Cells*4];
            for(int y=0;y<Cells;y++)for(int x=0;x<Cells;x++)
            {
                Vector3 light,shine;Lighting.At(Lighting.Normal(x*2f/(Cells-1)-1,y*2f/(Cells-1)-1),specular,gloss,1,1,true,out light,out shine);
                int i=(y*Cells+x)*4;
                // The texture is already in display colours, so take the light there too.
                o[i]=(float)Math.Pow(light.x,1/2.2);o[i+1]=(float)Math.Pow(light.y,1/2.2);o[i+2]=(float)Math.Pow(light.z,1/2.2);o[i+3]=shine.x*140;
            }
            return o;
        }
        public HeroGirl():this("HeroGirl.bytes"){}
        public HeroGirl(string file)
        {
            using(BinaryReader r=new BinaryReader(Media.Open(file)))
            {
                string kind=new string(r.ReadChars(4));
                if(kind=="CREW")
                {
                    WalkSpeed=r.ReadSingle();JogSpeed=r.ReadSingle();RunSpeed=r.ReadSingle();
                    WalkStep=r.ReadSingle();JogStep=r.ReadSingle();RunStep=r.ReadSingle();holdOut=r.ReadSingle();holdUp=r.ReadSingle();lookUp=17;
                }
                else if(kind!="HERO")throw new InvalidDataException(file+" is damaged");
                bones=r.ReadInt32();parent=new int[bones];joint=new Vector3[bones];names=new string[bones];
                for(int i=0;i<bones;i++){parent[i]=r.ReadInt16();joint[i]=V3(r);names[i]=Name(r);}
                int nv=r.ReadInt32(),nt=r.ReadInt32();
                pos=new Vector3[nv];nrm=new Vector3[nv];uv=new float[nv*2];
                for(int i=0;i<nv;i++)pos[i]=V3(r);
                for(int i=0;i<nv;i++)nrm[i]=V3(r);
                for(int i=0;i<nv*2;i++)uv[i]=r.ReadSingle();
                mat=r.ReadBytes(nv);ji=r.ReadBytes(nv*4);jw=r.ReadBytes(nv*4);
                tri=new ushort[nt*3];for(int i=0;i<tri.Length;i++)tri[i]=r.ReadUInt16();
                int nc=r.ReadInt32();
                for(int c=0;c<nc;c++)
                {
                    Clip k=new Clip{Name=Name(r),Loop=r.ReadByte()!=0};k.Frames=r.ReadInt32();
                    k.Hips=new Vector3[k.Frames];k.Turn=new Quaternion[k.Frames*bones];
                    for(int f=0;f<k.Frames;f++)
                    {
                        k.Hips[f]=V3(r);
                        for(int b=0;b<bones;b++)k.Turn[f*bones+b]=new Quaternion{x=r.ReadInt16()/32767f,y=r.ReadInt16()/32767f,z=r.ReadInt16()/32767f,w=r.ReadInt16()/32767f};
                    }
                    clips.Add(k.Name,k);
                }
                for(int t=0;t<3;t++)
                    using(MemoryStream png=new MemoryStream(r.ReadBytes(r.ReadInt32())))
                    using(Bitmap raw=new Bitmap(png))mips[t]=Chain(raw);
                now=new Quaternion[bones];other=new Quaternion[bones];world=new Quaternion[bones];at=new Vector3[bones];m=new float[bones*12];
                sx=new float[nv];sy=new float[nv];sz=new float[nv];lr=new float[nv];lg=new float[nv];lb=new float[nv];add=new float[nv];
            }
            hips=Array.IndexOf(names,"Hips");head=Array.IndexOf(names,"Head");neck=Array.IndexOf(names,"Neck");
            arms=new bool[bones];torso=new bool[bones];hairRoot=new bool[bones];
            for(int i=0;i<bones;i++)
            {
                string n=names[i];
                bool side=n.StartsWith("Left")||n.StartsWith("Right");
                arms[i]=side&&(n.EndsWith("Shoulder")||n.EndsWith("Arm")||n.EndsWith("Hand")||n.EndsWith("1")||n.EndsWith("2"));
                torso[i]=n=="Spine"||n=="Chest";
                hairRoot[i]=n.StartsWith("Hair")&&n.EndsWith("_1");
            }
        }
        private static Vector3 V3(BinaryReader r){return new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}
        private static string Name(BinaryReader r){return System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));}
        private static int[][] Chain(Bitmap raw)
        {
            int n=raw.Width;List<int[]> list=new List<int[]>();
            using(Bitmap copy=new Bitmap(n,n,PixelFormat.Format32bppRgb))
            {
                using(Graphics g=Graphics.FromImage(copy)){g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;g.DrawImage(raw,new Rectangle(0,0,n,n),new Rectangle(0,0,n,n),GraphicsUnit.Pixel);}
                BitmapData d=copy.LockBits(new Rectangle(0,0,n,n),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
                int[] p=new int[n*n];Marshal.Copy(d.Scan0,p,0,p.Length);copy.UnlockBits(d);list.Add(p);
            }
            while(n>8)
            {
                int[] a=list[list.Count-1];int h=n/2;int[] o=new int[h*h];
                for(int y=0;y<h;y++)for(int x=0;x<h;x++)
                {
                    int i=y*2*n+x*2,p=a[i],q=a[i+1],r=a[i+n],s=a[i+n+1];
                    o[y*h+x]=(((p&0xff00ff)+(q&0xff00ff)+(r&0xff00ff)+(s&0xff00ff)>>2)&0xff00ff)|(((p&0xff00)+(q&0xff00)+(r&0xff00)+(s&0xff00)>>2)&0xff00);
                }
                list.Add(o);n=h;
            }
            return list.ToArray();
        }

        // ---------------------------------------------------------------- animation
        private static Quaternion Mul(Quaternion a,Quaternion b)
        {
            return new Quaternion{w=a.w*b.w-a.x*b.x-a.y*b.y-a.z*b.z,x=a.w*b.x+a.x*b.w+a.y*b.z-a.z*b.y,
                y=a.w*b.y-a.x*b.z+a.y*b.w+a.z*b.x,z=a.w*b.z+a.x*b.y-a.y*b.x+a.z*b.w};
        }
        private static Quaternion Mix(Quaternion a,Quaternion b,float t)
        {
            float s=a.x*b.x+a.y*b.y+a.z*b.z+a.w*b.w<0?-t:t,k=1-t;
            Quaternion q=new Quaternion{x=a.x*k+b.x*s,y=a.y*k+b.y*s,z=a.z*k+b.z*s,w=a.w*k+b.w*s};
            float inv=1/(float)Math.Sqrt(q.x*q.x+q.y*q.y+q.z*q.z+q.w*q.w+1e-12f);
            q.x*=inv;q.y*=inv;q.z*=inv;q.w*=inv;return q;
        }
        private static Vector3 Turn(Quaternion q,Vector3 v)
        {
            Vector3 u=new Vector3(q.x,q.y,q.z),t=Vector3.Cross(u,v)*2;return v+t*q.w+Vector3.Cross(u,t);
        }
        private static Quaternion Pitch(float degrees)
        {float a=degrees*Mathf.Deg2Rad*.5f;return new Quaternion{x=Mathf.Sin(a),w=Mathf.Cos(a)};}
        /// <summary>u is a cycle fraction for loops and 0..1 through a one-shot.</summary>
        private void Sample(string name,float u,Quaternion[] into,out Vector3 hip)
        {
            Clip c=clips[name];float f;int a,b;
            if(c.Loop){u-=(float)Math.Floor(u);f=u*c.Frames;a=(int)f%c.Frames;b=(a+1)%c.Frames;}
            else {f=Mathf.Clamp(u,0,1)*(c.Frames-1);a=(int)f;b=Math.Min(a+1,c.Frames-1);}
            f-=(int)f;hip=c.Hips[a]*(1-f)+c.Hips[b]*f;
            a*=bones;b*=bones;for(int i=0;i<bones;i++)into[i]=Mix(c.Turn[a+i],c.Turn[b+i],f);
        }
        private void Blend(string name,float u,float weight)
        {
            if(weight<.002f)return;
            Sample(name,u,other,out hipOther);hipNow=hipNow*(1-weight)+hipOther*weight;
            for(int i=0;i<bones;i++)now[i]=Mix(now[i],other[i],weight);
        }
        private void Overlay(string name,float u,float weight,float body)
        {
            if(weight<.002f)return;
            Sample(name,u,other,out hipOther);
            for(int i=0;i<bones;i++){if(arms[i])now[i]=Mix(now[i],other[i],weight);else if(torso[i]&&body>0)now[i]=Mix(now[i],other[i],weight*body);}
        }
        public void PoseNow(Walker body,bool still,float clock)
        {
            float dt=lastClock<0?0:Mathf.Clamp(clock-lastClock,0,1);lastClock=clock;
            float moved=dt>0?FloorPoint.Distance(body.Pos,lastPos):0;lastPos=body.Pos;if(moved>1.6f)moved=0;
            float follow=1-Mathf.Exp(-dt*13);
            if(dt>0)speed=Mathf.Lerp(speed,moved/dt,follow);
            if(speed<.03f)speed=0;
            if(!still)idleTime+=dt;
            carry=Mathf.Lerp(carry,body.CarryCount>0?1:0,follow);
            reach=Mathf.Lerp(reach,body.Action=="reach"?1:0,1-Mathf.Exp(-dt*20));
            wipe=Mathf.Lerp(wipe,body.Action=="wipe"?1:0,follow);
            cheer=Mathf.Lerp(cheer,body.Action=="cheer"?1:0,1-Mathf.Exp(-dt*18));
            if(!still)wipeTime+=dt;

            // One blend line: idle, walk, jog, run. All cycles start on the left foot, so they share a phase.
            float step=speed<WalkSpeed?WalkStep:speed<JogSpeed?Mathf.Lerp(WalkStep,JogStep,(speed-WalkSpeed)/(JogSpeed-WalkSpeed)):
                Mathf.Lerp(JogStep,RunStep,Mathf.Clamp((speed-JogSpeed)/(RunSpeed-JogSpeed),0,1));
            phase=(phase+moved/step)%1;
            Sample("Idle",idleTime/5.3333f,now,out hipNow);
            if(speed>0)
            {
                Blend("Walk",phase,Mathf.Clamp(speed/WalkSpeed,0,1));
                Blend("Jog",phase,Mathf.Clamp((speed-WalkSpeed)/(JogSpeed-WalkSpeed),0,1));
                Blend("Run",phase,Mathf.Clamp((speed-JogSpeed)/(RunSpeed-JogSpeed),0,1));
            }
            if(cheer>.002f)
            {
                float t=1-Mathf.Clamp(body.ActionTime/CheerSeconds,0,1);
                if(!still)Blend("Jump",.10f+.76f*t,cheer);
                Overlay("ArmsUp",0,cheer,0);
            }
            Overlay("Carry",0,carry*(1-cheer),.6f);
            Overlay("Wipe",wipeTime*1.7f,wipe,1);
            Overlay("Reach",0,reach*(1-wipe),.7f);
            // The camera looks down at 42 degrees, so lift the face a little and let the hair keep hanging.
            Quaternion up=Pitch(-7-3*wipe),back=Pitch(12);
            now[neck]=Mul(now[neck],up);now[head]=Mul(now[head],Pitch(-lookUp-9*wipe));
            for(int i=0;i<bones;i++)if(hairRoot[i])now[i]=Mul(back,now[i]);
            Solve(ArtPalette.World(body.Pos),body.Yaw);
            float r=body.Yaw*Mathf.Deg2Rad,ys=Mathf.Sin(r),yc=Mathf.Cos(r);
            CarryPoint=ArtPalette.World(body.Pos)+new Vector3(ys*holdOut,holdUp+hipNow.y,yc*holdOut);
        }
        private void Solve(Vector3 ground,float yaw)
        {
            Quaternion face=Quaternion.Euler(0,yaw,0);
            for(int i=0;i<bones;i++)
            {
                int p=parent[i];
                if(p<0){world[i]=Mul(face,now[i]);at[i]=ground+Turn(face,joint[i]);}
                else
                {
                    Vector3 arm=joint[i]-joint[p];if(i==hips)arm=arm+hipNow;
                    world[i]=Mul(world[p],now[i]);at[i]=at[p]+Turn(world[p],arm);
                }
                Quaternion q=world[i];Vector3 h=joint[i];int o=i*12;
                m[o]=1-2*(q.y*q.y+q.z*q.z);m[o+1]=2*(q.x*q.y-q.z*q.w);m[o+2]=2*(q.x*q.z+q.y*q.w);
                m[o+4]=2*(q.x*q.y+q.z*q.w);m[o+5]=1-2*(q.x*q.x+q.z*q.z);m[o+6]=2*(q.y*q.z-q.x*q.w);
                m[o+8]=2*(q.x*q.z-q.y*q.w);m[o+9]=2*(q.y*q.z+q.x*q.w);m[o+10]=1-2*(q.x*q.x+q.y*q.y);
                m[o+3]=at[i].x-(m[o]*h.x+m[o+1]*h.y+m[o+2]*h.z);
                m[o+7]=at[i].y-(m[o+4]*h.x+m[o+5]*h.y+m[o+6]*h.z);
                m[o+11]=at[i].z-(m[o+8]*h.x+m[o+9]*h.y+m[o+10]*h.z);
            }
        }
        /// <summary>World position of a joint after PoseNow, for the playtest's foot checks.</summary>
        public Vector3 JointAt(string name){return at[Array.IndexOf(names,name)];}
        /// <summary>Height of the toe joints when both feet are flat.</summary>
        public float ToeRest {get{return joint[Array.IndexOf(names,"LeftToes")].y;}}

        // ---------------------------------------------------------------- drawing
        public void Draw(Raster frame)
        {
            int left,top,width,height;
            if(!Paint(frame.Scale,frame.CX,frame.CY,out left,out top,out width,out height))return;
            frame.Triangles+=tri.Length/3;Resolve(frame,left,top,width,height);
        }
        /// <summary>Draw into a sprite of its own, so several characters can be drawn at once and laid down in order later.</summary>
        public void Print(Sprite into,float scale)
        {
            int left,top,width,height;into.W=into.H=0;
            if(!Paint(scale,0,0,out left,out top,out width,out height))return;
            into.Resize(width,height);into.X=left;into.Y=top;int bw=width*SS;
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                int hit=0,r=0,g=0,b=0;float near=-1000;
                for(int j=0;j<SS;j++)for(int k=0,s=(y*SS+j)*bw+x*SS;k<SS;k++,s++)
                {
                    float d=depth[s];if(d<-900)continue;
                    int c=color[s];hit++;r+=c>>16&255;g+=c>>8&255;b+=c&255;if(d>near)near=d;
                }
                int o=y*width+x;into.Cover[o]=(byte)hit;into.Near[o]=near;
                if(hit>0)into.Color[o]=r/(SS*SS)<<16|g/(SS*SS)<<8|b/(SS*SS);
            }
        }
        private bool Paint(float scale,float cx,float cy,out int left,out int top,out int width,out int height)
        {
            float minX=1e9f,minY=1e9f,maxX=-1e9f,maxY=-1e9f;
            int nv=pos.Length;
            float* e=stackalloc float[12];
            fixed(float* mm=m)
            for(int i=0;i<nv;i++)
            {
                for(int k=0;k<12;k++)e[k]=0;
                for(int k=0;k<4;k++)
                {
                    int w=jw[i*4+k];if(w==0)break;
                    float f=w*(1/255f);float* b=mm+ji[i*4+k]*12;
                    e[0]+=b[0]*f;e[1]+=b[1]*f;e[2]+=b[2]*f;e[3]+=b[3]*f;e[4]+=b[4]*f;e[5]+=b[5]*f;
                    e[6]+=b[6]*f;e[7]+=b[7]*f;e[8]+=b[8]*f;e[9]+=b[9]*f;e[10]+=b[10]*f;e[11]+=b[11]*f;
                }
                Vector3 v=pos[i],n=nrm[i];
                float x=e[0]*v.x+e[1]*v.y+e[2]*v.z+e[3],y=e[4]*v.x+e[5]*v.y+e[6]*v.z+e[7],z=e[8]*v.x+e[9]*v.y+e[10]*v.z+e[11];
                float dx=e[0]*n.x+e[1]*n.y+e[2]*n.z,dy=e[4]*n.x+e[5]*n.y+e[6]*n.z,dz=e[8]*n.x+e[9]*n.y+e[10]*n.z;
                float inv=1/(float)Math.Sqrt(dx*dx+dy*dy+dz*dz+1e-12f);dx*=inv;dy*=inv;dz*=inv;
                // Same Blinn-Phong, hemisphere and rim light as everything else. Skin and hair shine a little, cloth barely.
                float na=dx*Raster.C+dz*Raster.S,nb=(dx*Raster.S-dz*Raster.C)*Raster.Pitch-dy*Raster.Lift;
                int cell=(((int)((nb+1)*(Cells-1)*.5f+.5f))*Cells+(int)((na+1)*(Cells-1)*.5f+.5f))*4;float[] glow=lights[mat[i]];
                float px=cx+scale*(x*Raster.C+z*Raster.S),py=cy+scale*((x*Raster.S-z*Raster.C)*Raster.Pitch-y*Raster.Lift);
                sx[i]=px;sy[i]=py;sz[i]=Raster.Near(x,y,z);lr[i]=glow[cell];lg[i]=glow[cell+1];lb[i]=glow[cell+2];add[i]=glow[cell+3];
                if(px<minX)minX=px;if(px>maxX)maxX=px;if(py<minY)minY=py;if(py>maxY)maxY=py;
            }
            left=(int)Math.Floor(minX)-1;top=(int)Math.Floor(minY)-1;
            width=Math.Min(MaxW,(int)Math.Ceiling(maxX)+2-left);height=Math.Min(MaxH,(int)Math.Ceiling(maxY)+2-top);
            if(width<=0||height<=0)return false;
            int bw=width*SS,bh=height*SS,total=bw*bh;
            for(int i=0;i<total;i++)depth[i]=-1000;
            for(int i=0;i<nv;i++){sx[i]=(sx[i]-left)*SS;sy[i]=(sy[i]-top)*SS;}
            for(int i=0;i<tri.Length;i+=3)Fill(tri[i],tri[i+1],tri[i+2],bw,bh);
            return true;
        }
        private void Resolve(Raster frame,int left,int top,int width,int height)
        {
            int bw=width*SS;
            // Resolve the sprite against the room: each covered sample that wins the depth test adds to the pixel.
            for(int y=Math.Max(0,-top);y<height&&y+top<frame.Height;y++)
            {
                int target=(y+top)*frame.Width+left;
                for(int x=Math.Max(0,-left);x<width&&x+left<frame.Width;x++)
                {
                    int hit=0,r=0,g=0,b=0;float near=-1000,wall=frame.Depth[target+x];
                    for(int j=0;j<SS;j++)
                    {
                        int s=(y*SS+j)*bw+x*SS;
                        for(int k=0;k<SS;k++,s++)
                        {
                            float d=depth[s];if(d<=wall)continue;
                            int c=color[s];hit++;r+=c>>16&255;g+=c>>8&255;b+=c&255;if(d>near)near=d;
                        }
                    }
                    if(hit==0)continue;
                    int rest=SS*SS-hit,old=frame.Pixels[target+x];
                    r=(r+(old>>16&255)*rest)/(SS*SS);g=(g+(old>>8&255)*rest)/(SS*SS);b=(b+(old&255)*rest)/(SS*SS);
                    frame.Pixels[target+x]=unchecked((int)0xff000000)|r<<16|g<<8|b;
                    if(hit*2>=SS*SS)frame.Depth[target+x]=near;
                }
            }
        }
        private void Fill(int a,int b,int c,int bw,int bh)
        {
            float ax=sx[a],ay=sy[a],dx1=sx[b]-ax,dy1=sy[b]-ay,dx2=sx[c]-ax,dy2=sy[c]-ay,area=dx1*dy2-dx2*dy1;
            if(area>-.0001f&&area<.0001f)return;
            float x0=Math.Min(ax,Math.Min(sx[b],sx[c])),x1=Math.Max(ax,Math.Max(sx[b],sx[c]));
            float y0=Math.Min(ay,Math.Min(sy[b],sy[c])),y1=Math.Max(ay,Math.Max(sy[b],sy[c]));
            int left=Math.Max(0,(int)(x0+.5f)),right=Math.Min(bw-1,(int)(x1-.5f)),top=Math.Max(0,(int)(y0+.5f)),bottom=Math.Min(bh-1,(int)(y1-.5f));
            if(left>right||top>bottom)return;
            float k=1/area,ux=dy2*k,uy=-dx2*k,vx=-dy1*k,vy=dx1*k;
            float u0=(left+.5f-ax)*ux+(top+.5f-ay)*uy,v0=(left+.5f-ax)*vx+(top+.5f-ay)*vy;
            float az=sz[a],dz1=sz[b]-az,dz2=sz[c]-az,r0=lr[a],r1=lr[b]-r0,r2=lr[c]-r0,g0=lg[a],g1=lg[b]-g0,g2=lg[c]-g0,b0=lb[a],b1=lb[b]-b0,b2=lb[c]-b0,h0=add[a],h1=add[b]-h0,h2=add[c]-h0;
            // Pick the texture size whose texels are about as big as one sample.
            int[][] chain=mips[mat[a]];
            float s0=uv[a*2],t0=uv[a*2+1],s1=uv[b*2]-s0,t1=uv[b*2+1]-t0,s2=uv[c*2]-s0,t2=uv[c*2+1]-t0;
            float ratio=Math.Abs((s1*t2-s2*t1)*k)*512*512;int level=0;
            while(ratio>2f&&level<chain.Length-1){ratio*=.25f;level++;}
            int size=512>>level;int[] tex=chain[level];
            s0*=size;s1*=size;s2*=size;t0*=size;t1*=size;t2*=size;
            fixed(int* pixels=color)fixed(float* deep=depth)
            for(int py=top;py<=bottom;py++,u0+=uy,v0+=vy)
            {
                int o=py*bw+left;float u=u0,v=v0;
                for(int px=left;px<=right;px++,o++,u+=ux,v+=vx)
                {
                    if(u<-.00001f||v<-.00001f||u+v>1.00001f)continue;
                    float z=az+dz1*u+dz2*v;if(deep[o]>=z)continue;
                    int tx=(int)(s0+s1*u+s2*v),ty=(int)(t0+t1*u+t2*v);
                    if(tx<0)tx=0;else if(tx>=size)tx=size-1;if(ty<0)ty=0;else if(ty>=size)ty=size-1;
                    int q=tex[ty*size+tx];float shine=h0+h1*u+h2*v;
                    int r=(int)((q>>16&255)*(r0+r1*u+r2*v)+shine),g=(int)((q>>8&255)*(g0+g1*u+g2*v)+shine*.88f),b_=(int)((q&255)*(b0+b1*u+b2*v)+shine*.80f);
                    deep[o]=z;pixels[o]=(r>255?255:r)<<16|(g>255?255:g)<<8|(b_>255?255:b_);
                }
            }
        }
    }
}
