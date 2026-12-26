using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Collections.Generic;
using System.Drawing.Imaging;
using R=SakuraSlice.RestaurantLayout;

namespace SakuraSlice
{
    public sealed class Avatar
    {
        public readonly Transform Root;
        public readonly ChibiRig Rig;
        public readonly CharacterDesign Design;
        public Avatar(ArtPalette art,CharacterDesign design)
        {
            Design=design;
            Root=art.Group(design.Name,null,Vector3.zero);
            Rig=CharacterArt.Build(art,Root,design,0);
        }
        public void PoseNow(Walker body,bool still,float t,float phaseShift)
        {
            bool sitting=body.Seated;
            Root.localPosition=new Vector3(body.Pos.X,sitting?.195f:0,body.Pos.Z);
            Root.localRotation=Quaternion.Euler(0,body.Yaw,0);
            float swing=Mathf.Sin(body.Phase*6.283185f);
            float bob=(still?0:.042f*Math.Abs(swing)*body.Weight+.012f*Mathf.Sin(t*2.5f+phaseShift));
            bool carrying=body.CarryCount>0;
            bool action=body.Action!="",cheer=body.Action=="cheer",wipe=body.Action=="wipe";
            if(cheer&&!still)bob+=Math.Abs(Mathf.Sin(body.ActionTime*11))*.17f;
            if(wipe)bob-=.04f;
            float tilt=wipe?12f:0;
            float hold=carrying?-77f:0;
            float shoulder=carrying?0:swing*body.Weight*31;
            if(sitting){hold=-63;shoulder=10*Mathf.Sin(t*5);}
            if(action)
            {
                if(cheer){hold=-149;shoulder=5*Mathf.Sin(t*10);}
                else if(wipe){hold=-80;shoulder=25*Mathf.Sin(t*13);}
                else {hold=-82-16*Mathf.Sin(body.ActionTime*8);tilt=4;}
            }
            Rig.Model.localPosition=new Vector3(0,-.007f,0);
            Rig.Body.localPosition=new Vector3(0,bob,0);
            Rig.Head.localRotation=Quaternion.Euler(tilt-17+(sitting?9:0),0,still?0:swing*body.Weight*3f);
            Rig.LeftArm.localRotation=Quaternion.Euler(hold+shoulder,0,cheer?-33:-13);
            Rig.RightArm.localRotation=Quaternion.Euler(hold-shoulder,0,cheer?33:13);
            float blink=(t+phaseShift)%3.5f<.096f?.11f:1;
            Rig.LeftEye.localScale=Rig.RightEye.localScale=new Vector3(1,blink,1);
            Rig.Mouth.localScale=new Vector3(.13f,sitting?.05f+.04f*Math.Abs(Mathf.Sin(t*4)):.06f,.034f);
            Foot(Rig.LeftFoot,Rig.LeftLeg,-1,body.Phase,body,0);
            Foot(Rig.RightFoot,Rig.RightLeg,1,(body.Phase+.5f)%1,body,0);
        }
        void Foot(Transform foot,Transform leg,float side,float t,Walker body,float height)
        {
            float z,lift=0;
            if(t<.55f)z=body.Stride*(.5f-t/.55f);
            else
            {
                float f=(t-.55f)/.45f;
                z=body.Stride*(f*f*(3-2*f)-.5f);lift=.145f*Mathf.Sin(f*(float)Math.PI);
            }
            if(body.Seated){z=.22f;lift=.13f;}
            else {z*=body.Weight;lift*=body.Weight;}
            foot.localPosition=new Vector3(.17f*side,.115f+lift,z);
            Vector3 ankle=foot.localPosition+Vector3.up*.05f;
            Vector3 hip=new Vector3(.17f*side,.5f+Rig.Body.localPosition.y,0);
            leg.localPosition=(hip+ankle)*.5f;
            leg.localRotation=Quaternion.FromToRotation(Vector3.up,hip-ankle);
            leg.localScale=new Vector3(.19f,(hip-ankle).magnitude+.09f,.21f);
        }
    }

    public sealed class CafeScene:IDisposable
    {
        public const int W=1280,H=800;
        private const int RoomWidth=2160,RoomHeight=1430;
        private readonly Cafe cafe;
        public readonly ArtPalette Art=new ArtPalette();
        public readonly Raster Frame=new Raster(W,H,69,true);
        public readonly RestaurantView Room;
        private readonly Raster background=new Raster(RoomWidth,RoomHeight,69,true);
        private readonly List<Transform> dynamicPieces=new List<Transform>();
        private readonly HashSet<Transform> skipped=new HashSet<Transform>();
        private readonly Avatar[] actors=new Avatar[13];
        public readonly HeroGirl Hero=new HeroGirl();
        private readonly Transform pizza,crumbs;
        private float offsetX,offsetY;
        public long BakeMilliseconds {get;private set;}
        public float AngleX {get{return Raster.C;}}
        public float AngleZ {get{return Raster.S;}}

        public CafeScene(Cafe cafe)
        {
            this.cafe=cafe;
            var root=new Transform("Restaurant",null,Vector3.zero);
            Room=new RestaurantView(root,Art,cafe.Sim.Rules);
            Room.Sync(cafe.Sim);Room.Tick(cafe.Sim,0);
            for(int i=0;i<8;i++)actors[i+1]=new Avatar(Art,CharacterDesign.Customer(i));
            for(int i=0;i<4;i++)actors[9+i]=new Avatar(Art,CharacterDesign.Employee(UpgradeId.Chef+i));
            pizza=Props.Pizza(Art,null,Vector3.zero,.68f);
            crumbs=Art.Group("Crumbs",null,Vector3.zero);
            Art.Disc("Saucer","White",crumbs,new Vector3(0,.04f,0),new Vector3(.59f,.03f,.59f));
            Art.Disc("Sauce","Tomato",crumbs,new Vector3(.12f,.06f,.05f),new Vector3(.19f,.02f,.14f));
            for(int i=0;i<6;i++)
                Art.Ball("Crumb","Crust",crumbs,new Vector3(.19f*Mathf.Cos(i*1.09f),.07f,.21f*Mathf.Sin(i*1.09f)),Vector3.one*.06f);
            CollectDynamic(Room.Root);
            cafe.OnRoomChanged+=delegate{cafe.WorldChanged=true;};
            Rebuild();
            Follow(1f);
        }

        private void CollectDynamic(Transform t)
        {
            if(t.name=="Animated sliding panel"||t.name=="Animated oven fire"||t.name=="Used dishes"||
                t.name=="Prepared orders"||t.name=="Baked pizza rack"||t.name=="Pepperoni and basil pizza")
            {
                dynamicPieces.Add(t);return;
            }
            foreach(Transform node in t.Children)CollectDynamic(node);
        }
        private void Rebuild()
        {
            Room.Sync(cafe.Sim);Room.Tick(cafe.Sim,0);
            List<bool> active=new List<bool>();
            foreach(Transform item in dynamicPieces){active.Add(item.activeSelf);item.SetActive(false);}
            var extra=Art.Group("Desktop garden",Room.Root,Vector3.zero);
            // Small ornaments at the cutaway edges keep the serving and baking paths free.
            Props.SakuraTree(Art,extra,new Vector3(-9.45f,-.38f,-4.65f),.84f,66);
            if(!cafe.Sim.Upgrades.Has(UpgradeId.Expansion))
                Props.SakuraTree(Art,extra,new Vector3(9.65f,-.38f,1.5f),.87f,28);


            foreach(float x in new[]{-6.93f,-4.23f,-2.02f})
                Props.Lantern(Art,extra,new Vector3(x,2.52f,5.35f),true);
            var sign=Art.Group("Front counter blossoms",extra,Vector3.zero);
            for(int i=0;i<3;i++)Props.Flower(Art,sign,new Vector3(-1.45f+i*.29f,.50f,.72f),.21f);
            DecorateGarden(extra);
            Stopwatch timer=Stopwatch.StartNew();
            using(Raster temp=new Raster(RoomWidth*2,RoomHeight*2,background.Scale*2,true))
            using(Raster light=new Raster(1860,1390,57,false))
            using(Raster above=new Raster(820,620,24,false){ShearX=0,ShearZ=0,Skip="Paper lantern"})
            {
                // Keep world origin identical at both resolutions so depth and outlines coincide.
                temp.CX=background.CX*2;temp.CY=background.CY*2;
                light.Draw(Room.Root,Pose.Identity,true,true);
                above.Draw(Room.Root,Pose.Identity,true,true);
                temp.PrepareBake();
                temp.Draw(Room.Root,Pose.Identity,false,false);
                temp.ShadeRoom(light,above);
                background.Resolve(temp);
            }
            using(Graphics g=Graphics.FromImage(background.Surface))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                PaintStaticLettering(g,Room.Root,Pose.Identity);
                GroundDetails(g);
            }
            Room.Root.Children.Remove(extra);
            for(int i=0;i<dynamicPieces.Count;i++)dynamicPieces[i].SetActive(active[i]);
            BakeMilliseconds=timer.ElapsedMilliseconds;
            cafe.WorldChanged=false;
        }

        private void DecorateGarden(Transform extra)
        {
            Random rng=new Random(121);
            for(int i=0;i<125;i++)
            {
                float x=-14+29*(float)rng.NextDouble(),z=-11+22*(float)rng.NextDouble();
                if(x>-8.4f&&x<(cafe.Sim.Upgrades.Has(UpgradeId.Expansion)?13.1f:8.3f)&&z>-8.55f&&z<6.55f)continue;
                string name=i%4==0?"Mint":i%4==1?"GardenDark":"Garden";
                float w=.48f+(float)rng.NextDouble()*1.25f;
                Art.Ball("Soft garden shrubs",name,extra,new Vector3(x,-.41f,z),new Vector3(w,.22f+w*.29f,w*.84f));
                if(i%3==0)Props.Flower(Art,extra,new Vector3(x,.01f,z),.26f,"PetalLight").localEulerAngles=new Vector3(-82,0,0);
            }
        }
        private void GroundDetails(Graphics g)
        {
            Random rnd=new Random(63);
            using(Brush a=new SolidBrush(Color.FromArgb(225,255,196,213)))
            using(Brush b=new SolidBrush(Color.FromArgb(224,255,239,235)))
            using(Pen ink=new Pen(Color.FromArgb(33,139,78,68),1.1f))
            {
                for(int i=0;i<270;i++)
                {
                    float x=(float)rnd.NextDouble()*32-14,z=(float)rnd.NextDouble()*23-11;
                    if(x>-7.85f&&x<(cafe.Sim.Upgrades.Has(UpgradeId.Expansion)?12.8f:7.85f)&&z>-6&&z<6)continue;
                    PointF at=background.Screen(x,-.1f,z);
                    if(at.X<0||at.Y<0||at.X>=RoomWidth||at.Y>=RoomHeight)continue;
                    int depthIndex=(int)at.Y*RoomWidth+(int)at.X;
                    if(background.Depth[depthIndex]>Raster.Near(x,.0f,z)+.20f)continue;
                    g.FillEllipse(i%2==0?a:b,at.X,at.Y,5+i%5,3+i%3);
                }
                for(int i=0;i<66;i++)
                {
                    float x=(float)rnd.NextDouble()*15-7.5f,z=(float)rnd.NextDouble()*11-5.5f;
                    PointF p=background.Screen(x,.01f,z);
                    if(background.Depth[(int)p.X+RoomWidth*(int)p.Y]>Raster.Near(x,.03f,z)+.08f)continue;
                    if(i%3==0)g.FillEllipse(a,p.X,p.Y,6,4);
                    else g.DrawArc(ink,p.X,p.Y,14,3,190,137);
                }
            }
        }

        private void PaintStaticLettering(Graphics g,Transform node,Pose parent)
        {
            if(!node.activeSelf)return;
            Pose m=parent.Apply(node);
            if(node.Letters!=null)
            {
                Vector3 at=m.origin;
                float height=node.TypeSize*4.1f;
                float width=Math.Max(.15f,node.TypeSize*2.6f*node.Letters.Split('\n')[0].Length);
                if(node.Letters.Contains("FRESH"))width=1.47f;
                if(node.Letters.Contains("SAKURA"))width=1.49f;
                if(node.Letters.Contains("PIZZA"))width=2.06f;
                if(node.Letters.Contains("Freshly"))width=1.97f;
                if(node.Letters.Contains("Garden"))width=1.48f;
                if(node.name=="Oven name")width=.80f;
                if(node.Letters.Contains("\n"))height*=1.52f;
                using(Bitmap tag=new Bitmap(420,146))
                using(Graphics canvas=Graphics.FromImage(tag))
                using(Font font=new Font("Segoe UI",node.Letters.Contains("\n")?55:74,FontStyle.Bold,GraphicsUnit.Pixel))
                using(Brush brush=new SolidBrush(Color.FromArgb(node.Tint|unchecked((int)0xff000000))))
                {
                    StringFormat f=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
                    canvas.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                    SizeF measured=canvas.MeasureString(node.Letters,font,1800,f);
                    canvas.ScaleTransform(414/Math.Max(10,measured.Width),141/Math.Max(10,measured.Height));
                    canvas.DrawString(node.Letters,font,brush,new RectangleF(0,0,measured.Width,measured.Height),f);
                    f.Dispose();
                    Vector3 deltaX=m.right*(width*.5f),deltaY=m.up*(height*.5f);
                    Vector3 topLeft=at-deltaX+deltaY,topRight=at+deltaX+deltaY,botLeft=at-deltaX-deltaY;
                    g.DrawImage(tag,new PointF[]{background.Screen(topLeft.x,topLeft.y,topLeft.z),
                        background.Screen(topRight.x,topRight.y,topRight.z),background.Screen(botLeft.x,botLeft.y,botLeft.z)});
                }
            }
            foreach(Transform child in node.Children)PaintStaticLettering(g,child,m);
        }
        public void Follow(float dt)
        {
            bool annex=cafe.Sim.Upgrades.Has(UpgradeId.Expansion);
            float baseX=annex?2.15f:0;
            float x=baseX+(cafe.Player.Pos.X-baseX)*(annex?.74f:.24f);
            float z=cafe.Player.Pos.Z*.32f+.20f;
            float desiredX=Frame.Scale*(x*Raster.C+z*Raster.S);
            float desiredY=Frame.Scale*((x*Raster.S-z*Raster.C)*Raster.Pitch)-38;
            float weight=cafe.Still?1:1-Mathf.Exp(-dt*6.2f);
            offsetX=Mathf.Lerp(offsetX,desiredX,weight);offsetY=Mathf.Lerp(offsetY,desiredY,weight);
            Frame.CX=W*.5f-(float)Math.Round(offsetX);Frame.CY=H*.5f-(float)Math.Round(offsetY);
        }
        public void Render()
        {
            if(cafe.WorldChanged)Rebuild();
            Room.Tick(cafe.Sim,.033f);
            int sx=(int)Mathf.Clamp(background.CX-Frame.CX,0,background.Width-W);
            int sy=(int)Mathf.Clamp(background.CY-Frame.CY,0,background.Height-H);
            Frame.CopyFrom(background,sx,sy);
            foreach(Transform node in dynamicPieces)
            {
                if(!node.Visible)continue;
                Frame.Draw(node,node.Parent.Matrix,true,false);
            }
            // Pose, ground and draw each character in turn: guests share models, so a pose only lasts until the next guest.
            Hero.PoseNow(cafe.Player,cafe.Still,cafe.Clock);
            foreach(Visitor customer in cafe.Guests)Ground(customer.Body,customer.Order.Id*.521f);
            foreach(Teammate employee in cafe.Team)Ground(employee.Body,(float)employee.Role);
            Ground(cafe.Player,Hero.JointAt("LeftToes"),Hero.JointAt("RightToes"),.066f);
            foreach(Visitor customer in cafe.Guests)DrawActor(customer.Body,customer.Order.Id*.521f);
            foreach(Teammate employee in cafe.Team)DrawActor(employee.Body,(float)employee.Role);
            DrawHero(cafe.Player);
            foreach(FlyingPie flight in cafe.Arcs)
            {
                float t=Mathf.Clamp(flight.Age/.27f,0,1);
                Vector3 at=flight.ToHand?new Vector3(cafe.Player.Pos.X,1.11f,cafe.Player.Pos.Z):flight.To;
                pizza.localPosition=flight.From*(1-t)+at*t+Vector3.up*(Mathf.Sin(t*3.14159f)*.85f);
                Frame.Draw(pizza,Pose.Identity,true,false);
            }
            Frame.Grade();
        }
        private readonly FloorShade[] shade=new FloorShade[4];
        private void Ground(Walker body,float offset)
        {
            Avatar avatar=actors[body.Style];avatar.PoseNow(body,cafe.Still,cafe.Clock,offset);
            Ground(body,avatar.Rig.LeftFoot.Matrix.Point(new Vector3(0,0,.05f)),avatar.Rig.RightFoot.Matrix.Point(new Vector3(0,0,.05f)),.115f);
        }
        /// <summary>Two tight patches that fade as each shoe lifts, a wide soft one under the body, and a faint one leaning away from the sun.</summary>
        private void Ground(Walker body,Vector3 left,Vector3 right,float rest)
        {
            float a=body.Yaw*Mathf.Deg2Rad,fx=Mathf.Sin(a),fz=Mathf.Cos(a);
            float mx=(left.x+right.x)*.5f*.35f+body.Pos.X*.65f,mz=(left.z+right.z)*.5f*.35f+body.Pos.Z*.65f;
            float height=Math.Max(0,Math.Min(left.y,right.y)-rest),air=1/(1+height*3.2f);
            shade[0]=Shoe(left,rest,fx,fz);shade[1]=Shoe(right,rest,fx,fz);
            float spread=body.Seated?.58f:.50f+height*.35f;
            shade[2]=new FloorShade(mx,mz,spread,spread*.86f,fx,fz,(body.Seated?.18f:.27f)*air);
            shade[3]=new FloorShade(mx+.40f,mz+.31f,.88f,.44f,.794f,.607f,.17f*air);
            Frame.ShadeFloor(shade,4);
        }
        private static FloorShade Shoe(Vector3 at,float rest,float fx,float fz)
        {
            float lift=Math.Max(0,at.y-rest),near=Mathf.Clamp(1-lift*4.2f,0,1);
            return new FloorShade(at.x,at.z,.31f+lift*.5f,.21f+lift*.5f,fx,fz,.37f*near*near);
        }
        private void DrawActor(Walker body,float offset)
        {
            Avatar avatar=actors[body.Style];
            avatar.PoseNow(body,cafe.Still,cafe.Clock,offset);
            Frame.Rim=true;Frame.Draw(avatar.Root,Pose.Identity,true,false);Frame.Rim=false;
            Stack(body,avatar.Rig.Carry.Matrix.origin);
        }
        private void DrawHero(Walker body)
        {
            Hero.Draw(Frame);
            Stack(body,Hero.CarryPoint);
        }
        private void Stack(Walker body,Vector3 floor)
        {
            for(int i=0;i<body.CarryCount;i++)
            {
                pizza.localPosition=floor+new Vector3(0,.121f*i,0);
                pizza.localRotation=Quaternion.Euler(0,body.Yaw+i*15,0);
                Frame.Draw(pizza,Pose.Identity,true,false);
            }
        }
        public void Dispose(){background.Dispose();Frame.Dispose();}
    }
}
