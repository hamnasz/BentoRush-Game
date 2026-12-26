using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using R=SakuraSlice.RestaurantLayout;

namespace SakuraSlice
{
    public enum ScreenMode { Play, Upgrades, Team, Break, Sound, Help }

    public sealed partial class Interface:IDisposable
    {
        public const float PadX=104,PadY=680;
        public readonly Cafe Game;
        private readonly CafeScene scene;
        public ScreenMode Menu;
        public readonly HashSet<Keys> Held=new HashSet<Keys>();
        public bool Exiting,FullscreenRequested,ShouldRepaint;
        public float MouseX=-1,MouseY=-1,StickX,StickY;
        public int Page;
        private ScreenMode backTo;
        private int drag;
        private float elapsed;
        
        private readonly Dictionary<string,Bitmap> icons=new Dictionary<string,Bitmap>();
        private readonly Dictionary<int,Font> fonts=new Dictionary<int,Font>();
        private readonly Dictionary<int,Brush> brushes=new Dictionary<int,Brush>();
        private readonly StringFormat center=new StringFormat(StringFormat.GenericTypographic)
            {Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
        private readonly StringFormat leading=new StringFormat(StringFormat.GenericTypographic)
            {Alignment=StringAlignment.Near,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
        private readonly StringFormat trailing=new StringFormat(StringFormat.GenericTypographic)
            {Alignment=StringAlignment.Far,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
        private readonly List<Hit> targets=new List<Hit>();
        private readonly List<Zone> pads=new List<Zone>();
        private Graphics g;
        private static Color ColorHex(int n){return Color.FromArgb(unchecked((int)0xff000000)|n);}
        private static Color Alpha(int n,Color c){return Color.FromArgb(Math.Max(0,Math.Min(n,255)),c);}
        private static Color Mix(Color a,Color b,float t){return Color.FromArgb(255,(int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));}
        private static readonly Color Ink=ColorHex(0x552F43),Muted=ColorHex(0x845D63),Dark=ColorHex(0x46293D),
            Pink=ColorHex(0xE6547F),Wine=ColorHex(0xAC345F),Peony=ColorHex(0xFFADBF),Cream=ColorHex(0xFFF5DF),
            Paper=ColorHex(0xFFFBF2),Gold=ColorHex(0xFFD474),Green=ColorHex(0x82C7AA),Forest=ColorHex(0x326754),
            White=Color.White,Fog=ColorHex(0xF6DFD1),Lilac=ColorHex(0xD9C4F0),Peach=ColorHex(0xFFCFA7);
        private sealed class Hit
        {
            public string Key;
            public RectangleF Area;
            public Action OnSelect;
        }
        private sealed class Zone
        {
            public FloorPoint Spot;
            public Station Station;
            public int Index;
            public PointF Label;
            public bool Urgent;
        }

        public Interface(Cafe game,CafeScene stage)
        {
            Game=game;scene=stage;
            foreach(string icon in new[]{"flower","heart","coin","chef","oven","pause","settings","pizza","upgrade",
                "people","table","impatient","happy","neutral","satisfied","tray","bag","shoe","sparkle","sound"})
                icons.Add(icon,Media.Icon(icon));
        }

        private Font TextFont(int px,bool bold=true)
        {
            int key=bold?px:-px;
            Font font;
            if(!fonts.TryGetValue(key,out font))
            {
                font=new Font("Segoe UI",px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
                fonts[key]=font;
            }
            return font;
        }
        private Brush Fill(Color color)
        {
            int key=color.ToArgb();
            Brush brush;
            if(!brushes.TryGetValue(key,out brush))brushes.Add(key,brush=new SolidBrush(color));
            return brush;
        }
        private void Write(string value,float x,float y,int px,Color color,int align=0,bool strong=true)
        {
            g.DrawString(value,TextFont(px,strong),Fill(color),x,y,align==0?center:align<0?leading:trailing);
        }
        private static GraphicsPath Outline(float x,float y,float w,float h,float r)
        {
            float d=Math.Min(Math.Max(.6f,r*2),Math.Min(w,h));
            GraphicsPath p=new GraphicsPath();
            p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
            p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();
            return p;
        }
        private void Box(float x,float y,float w,float h,float radius,Color color)
        {
            if(w<.2f||h<.2f)return;
            using(var shape=Outline(x,y,w,h,radius))g.FillPath(Fill(color),shape);
        }
        private void Framed(float x,float y,float w,float h,float radius,Color body,Color edge,int thickness=2)
        {
            Box(x,y,w,h,radius,edge);
            Box(x+thickness,y+thickness,w-2*thickness,h-2*thickness,radius-thickness,body);
        }
        private void Card(float x,float y,float w,float h,float r,Color color)
        {
            Box(x+1,y+5,w,h,r,Alpha(43,Ink));
            Box(x+.5f,y+2,w-1,h+1,r,Alpha(55,Ink));
            Framed(x,y,w,h,r,color,White,2);
        }
        private void Circle(float cx,float cy,float radius,Color color)
        {g.FillEllipse(Fill(color),cx-radius,cy-radius,radius*2,radius*2);}
        private void Ring(float cx,float cy,float radius,Color color,float width,float fraction=1)
        {
            using(Pen p=new Pen(color,width))
            {
                p.StartCap=p.EndCap=LineCap.Round;
                if(fraction>=.998f)g.DrawEllipse(p,cx-radius,cy-radius,radius*2,radius*2);
                else if(fraction>.001f)g.DrawArc(p,cx-radius,cy-radius,radius*2,radius*2,-90,Mathf.Clamp(fraction,0,1)*360);
            }
        }
        private void Icon(string key,float x,float y,float size)
        {
            if(key=="cash")key="coin";
            Bitmap image;
            if(!icons.TryGetValue(key,out image))image=icons["flower"];
            g.DrawImage(image,x-size*.5f,y-size*.5f,size,size);
        }
        private void Progress(float x,float y,float w,float h,float progress,Color baseColor,Color fill)
        {
            Box(x,y,w,h,h/2,baseColor);
            float width=w*Mathf.Clamp(progress,0,1);
            if(width>.6f)Box(x,y,width,h,h/2,fill);
        }
        private bool Within(float x,float y,float w,float h){return MouseX>=x&&MouseX<=x+w&&MouseY>=y&&MouseY<=y+h;}
        private void Hitbox(string key,float x,float y,float w,float h,Action action)
        {targets.Add(new Hit{Key=key,Area=new RectangleF(x,y,w,h),OnSelect=action});}
        private void RoundButton(string key,string caption,string icon,Color fill,Color fg,float x,float y,float w,float h,Action action)
        {RoundButton(key,caption,icon,x,y,w,h,fill,fg,action);}
        private void RoundButton(string key,string caption,string icon,float x,float y,float w,float h,Color fill,Color fg,Action action)
        {
            bool can=action!=null,hover=can&&Within(x,y,w,h);
            if(hover)fill=Mix(fill,White,.15f);
            float shift=hover?-2:0;
            if(can)Box(x,y+4,w,h,h/2,Mix(fill,Ink,.38f));
            Framed(x,y+shift,w,h,h/2,fill,can?White:Fog,2);
            if(!String.IsNullOrEmpty(icon))
            {
                float iconX=String.IsNullOrEmpty(caption)?x+w/2:x+h*.50f;
                Icon(icon,iconX,y+h*.5f+shift,h*.76f);
            }
            if(!String.IsNullOrEmpty(caption))
            {
                float adjustment=String.IsNullOrEmpty(icon)?0:h*.17f;
                Write(caption,x+w*.5f+adjustment,y+h*.5f+shift-1,h>46?18:16,fg);
            }
            if(can)Hitbox(key,x,y,w,h,action);
        }
        public void ClearInputs()
        {
            Held.Clear();drag=0;StickX=StickY=0;
            Game.SteeringX=Game.SteeringZ=0;Game.Run=false;
        }
        public void Show(ScreenMode target)
        {
            if(target==ScreenMode.Sound||target==ScreenMode.Help) backTo=Menu==ScreenMode.Break?ScreenMode.Break:ScreenMode.Play;
            if(target==ScreenMode.Play&&Menu==ScreenMode.Sound)Game.Save();
            Page=0;Menu=target;ClearInputs();ShouldRepaint=true;
        }
        private void Back()
        {
            if(Menu==ScreenMode.Sound||Menu==ScreenMode.Help)Show(backTo);
            else Show(ScreenMode.Play);
        }
        public void Escape(){ShowOrHidePause();}
        private void ShowOrHidePause()
        {
            Game.Play("ui");
            if(Menu==ScreenMode.Play)Show(ScreenMode.Break);
            else Back();
        }
        public void KeyPress(Keys key)
        {
            if(!Held.Add(key))return;
            if(key==Keys.Escape||key==Keys.P){ShowOrHidePause();return;}
            if(key==Keys.F11){FullscreenRequested=true;return;}
            if(key==Keys.M)
            {
                if(Game.Music>0||Game.Effects>0)Game.Music=Game.Effects=0;
                else {Game.Music=.45f;Game.Effects=.75f;Game.Play("ui");}
                Game.Save();return;
            }
            if(Menu==ScreenMode.Play)
            {
                if(key==Keys.Space)NextStation();
                if(key==Keys.U)Show(ScreenMode.Upgrades);
                if(key==Keys.T)Show(ScreenMode.Team);
                if(key==Keys.F1)Show(ScreenMode.Help);
            }
            else
            {
                if(key==Keys.Enter&&Menu==ScreenMode.Break)Show(ScreenMode.Play);
                if(key==Keys.Left||key==Keys.Right)Page=key==Keys.Left?0:1;
                if(key>=Keys.D1&&key<=Keys.D4)ClickNamed("item"+((int)key-(int)Keys.D1));
            }
        }
        public void KeyRelease(Keys key){Held.Remove(key);}
        public void Scroll(int amount)
        {
            if(Menu==ScreenMode.Upgrades)Page=amount>0?0:1;
        }
        private void NextStation(){string tip;Game.Walk(Game.Guide(out tip));}
        public void ClickNamed(string name)
        {
            Render();
            foreach(Hit b in targets)if(b.Key==name){Down(b.Area.Left+b.Area.Width/2,b.Area.Top+b.Area.Height/2);Up();return;}
            throw new InvalidOperationException("Button is missing: "+name);
        }
        public PointF ClickLocation(string name)
        {
            foreach(Hit b in targets)if(b.Key==name)return new PointF(b.Area.Left+b.Area.Width*.5f,b.Area.Top+b.Area.Height*.5f);
            return new PointF(-1000,-1000);
        }
        public void Down(float x,float y)
        {
            MouseX=x;MouseY=y;
            if(x<0||x>=CafeScene.W||y<0||y>=CafeScene.H)return;
            for(int i=targets.Count-1;i>=0;i--)
            {
                Hit t=targets[i];
                if(!t.Area.Contains(x,y))continue;
                Game.Play("ui");t.OnSelect();ShouldRepaint=true;return;
            }
            if(Menu!=ScreenMode.Play)return;
            if(Math.Abs(x-PadX)<77&&Math.Abs(y-PadY)<77)
            {
                Game.CancelWalk();Game.Started=true;drag=1;Drag(x,y);return;
            }
            FloorPoint point=scene.Frame.ToFloor(x,y);
            FloorPoint goal=point;
            float closest=1.18f;
            foreach(Zone z in pads)
            {
                float distance=FloorPoint.Distance(z.Spot,point);
                if(distance<closest){goal=z.Spot;closest=distance;}
            }
            for(int i=0;i<2;i++)
            {
                if(Game.Sim.Production.Ovens[i].Enabled&&R.OvenObstacle(i).Contains(point,.10f))goal=R.OvenAccess[i];
                if(Game.Sim.Orders.LaneEnabled(i)&&R.CounterObstacle(i).Contains(point,.16f))
                {
                    if(i==0&&point.X>.65f&&Game.Sim.Economy.Register>0)goal=R.Register;
                    else goal=R.CounterAccess[i];
                }
            }
            foreach(TableSlot table in Game.Sim.Orders.Tables)
                if((table.Phase==TablePhase.Dirty||table.Phase==TablePhase.Cleaning)&&R.TableObstacle(table.Index).Contains(point,.16f))
                    goal=R.CleanAccess(table.Index);
            if(!Game.Grid.IsClear(goal))
            {
                bool found=false;
                for(int radius=1;radius<15&&!found;radius++)
                    for(int i=0;i<24;i++)
                    {
                        float angle=i*(float)Math.PI/12;
                        FloorPoint sample=new FloorPoint(goal.X+.16f*radius*Mathf.Cos(angle),goal.Z+.16f*radius*Mathf.Sin(angle));
                        if(Game.Grid.IsClear(sample)){goal=sample;found=true;break;}
                    }
                if(!found)return;
            }
            Game.Walk(goal);
        }
        public void Drag(float x,float y)
        {
            MouseX=x;MouseY=y;
            if(drag==1)
            {
                StickX=(x-PadX)/48;StickY=(PadY-y)/48;
                float v=(float)Math.Sqrt(StickX*StickX+StickY*StickY);if(v>1){StickX/=v;StickY/=v;}
            }
            if(drag==2||drag==3)
            {
                float volume=Mathf.Clamp((x-573)/263f,0,1);
                if(drag==2)Game.Music=volume;else Game.Effects=volume;
            }
        }
        public void Up()
        {
            if(drag==2||drag==3){Game.Save();Game.Play("ui");}
            drag=0;StickX=StickY=0;
        }
        public bool HandCursor()
        {
            foreach(Hit b in targets)if(b.Area.Contains(MouseX,MouseY))return true;
            return drag==1;
        }
        private float Key(Keys a,Keys b){return Held.Contains(a)||Held.Contains(b)?1:0;}
        public void Step(float dt)
        {
            elapsed+=dt;
            if(Menu!=ScreenMode.Play)return;
            float sx=Key(Keys.Right,Keys.D)-Key(Keys.Left,Keys.A)+StickX;
            float sy=Key(Keys.Up,Keys.W)-Key(Keys.Down,Keys.S)+StickY;
            Game.SteeringX=sx*Raster.C-sy*Raster.S; Game.SteeringZ=sx*Raster.S+sy*Raster.C;
            Game.Run=Held.Contains(Keys.ShiftKey)||Held.Contains(Keys.LShiftKey)||Held.Contains(Keys.RShiftKey)||StickX*StickX+StickY*StickY>.88f;
            Game.Tick(dt);scene.Follow(dt);
        }
        public void Render()
        {
            scene.Render();
            using(Graphics graphics=Graphics.FromImage(scene.Frame.Surface))
            {
                g=graphics;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                targets.Clear();pads.Clear();
                DrawPlayfield();
                DrawHud();
                if(Menu!=ScreenMode.Play)
                {
                    targets.Clear();DrawModal();
                }
                g=null;
            }
            ShouldRepaint=false;
        }
        private void DrawHud()
        {
            EconomyManager earn=Game.Sim.Economy;
            // Identity, restaurant level, and experience share the same crest.
            Card(21,20,255,72,32,Cream);
            Circle(58,56,31,Peony);Circle(58,56,27,Paper);
            Icon("flower",58,56,56);
            Write("Sakura Slice",96,43,25,Wine,-1);
            Write("Lv. "+earn.Level,96,71,15,Ink,-1);
            Progress(150,68,103,9,earn.LevelProgress,ColorHex(0xF0D6D5),Pink);
            Card(972,22,154,55,27,Cream);
            Icon("coin",1001,49,48);
            Write(earn.Coins.ToString("N0"),1030,48,26,Ink,-1);
            RoundButton("sound","","settings",Cream,Ink,1138,22,54,54,delegate{Show(ScreenMode.Sound);});
            RoundButton("pause","","pause",Cream,Ink,1205,22,54,54,delegate{Show(ScreenMode.Break);});
            int capacity=Game.Sim.PlayerInventory.Capacity;
            Card(1129,91,130,44,22,Cream);
            Icon("pizza",1152,113,39);
            Write(Game.Sim.PlayerInventory.Count+" / "+capacity,1193,112,18,Ink,-1);
            if(earn.InRush)
            {
                Card(470,22,340,60,28,Wine);
                Icon("flower",505,50,48);
                Write("Blossom Rush   +4 tips",531,40,18,White,-1);
                Write(Math.Ceiling(earn.RushRemaining)+"s",785,40,17,Gold,1);
                Progress(533,62,247,6,earn.RushRemaining/Game.Sim.Rules.rushDuration,ColorHex(0x80314E),Gold);
            }
            else
            {
                Card(526,21,228,50,25,Cream);
                Write("Rush",545,45,17,Wine,-1);
                int lit=earn.Streak%5;
                for(int i=0;i<5;i++)
                {
                    float x=603+32*i;
                    if(i<lit)Icon("flower",x,45,33);
                    else
                    {
                        for(int k=0;k<5;k++)
                        {
                            float a=(k*72-90)*Mathf.Deg2Rad;
                            Circle(x+Mathf.Cos(a)*6,45+Mathf.Sin(a)*6,5.5f,ColorHex(0xEDD4D3));
                        }
                        Circle(x,45,3.2f,Cream);
                    }
                }
            }

            float jx=PadX,jy=PadY;
            Circle(jx,jy,68,Alpha(83,Dark));Circle(jx,jy-2,66,Alpha(174,Cream));
            Ring(jx,jy-2,64,Alpha(207,White),2.8f);
            foreach(PointF tip in new[]{new PointF(-51,0),new PointF(51,0),new PointF(0,-51),new PointF(0,51)})
            {
                float x=jx+tip.X,y=jy-2+tip.Y;
                Circle(x,y,3,Alpha(185,Muted));
            }
            float ax=jx+StickX*39,ay=jy-2-StickY*39;
            Circle(ax+1,ay+4,29,Alpha(96,Ink));Circle(ax,ay,29,White);Circle(ax,ay,26,ColorHex(0xF494AA));
            Icon("flower",ax,ay,39);
            Write("WASD  /  arrows",jx,767,15,Ink);
            bool buy=false,hire=false;
            foreach(UpgradeDefinition d in UpgradeManager.Catalog)
                if(Game.Sim.Upgrades.CanBuy(d.Id)){if(d.IsEmployee)hire=true;else buy=true;}
            RoundButton("team","Team","people",Cream,Ink,974,718,123,58,delegate{Show(ScreenMode.Team);});
            RoundButton("shop","Upgrades","upgrade",Pink,White,1108,718,152,58,delegate{Show(ScreenMode.Upgrades);});
            if(hire)ReadyDot(1084,719);
            if(buy)ReadyDot(1245,719);

            string help;
            FloorPoint guide=Game.Guide(out help);
            if(!Game.Started)help="Click Bake to pick up your first pizza";
            if(Game.Sim.Economy.Coins>=25&&!Game.Sim.Upgrades.Has(UpgradeId.CookSpeed)&&Game.Sim.Economy.Served>1)
            {
                help="You can upgrade your oven!";
                if(!Game.Sim.TutorialComplete)Game.Sim.TutorialComplete=true;
            }
            bool walkGuide=!help.StartsWith("You can",StringComparison.Ordinal);
            int width=Math.Max(308,Math.Min(480,TextWidth(help,18)+98));
            float start=640-width*.5f;
            bool highlight=Within(start,723,width,57);
            Card(start,723,width,57,28,highlight?White:Cream);
            Icon(walkGuide?guide.X==R.Register.X?"coin":guide.Z==R.CounterAccess[0].Z?"tray":
                help.Contains("table")?"sparkle":"oven":"upgrade",start+32,750,43);
            Write(help,start+60,749,18,Ink,-1);
            Write("›",start+width-23,747,26,Wine);
            Hitbox("guide",start,723,width,57,delegate{if(walkGuide)NextStation();else Show(ScreenMode.Upgrades);});
            if(!Game.Started)
            {
                string first="Click to walk   ·   Actions happen automatically";
                int span=TextWidth(first,15)+32;
                Box(640-span/2,679,span,32,16,Alpha(203,Ink));
                Write(first,640,694,15,White);
            }
            else if(Game.ActionText.Length>0&&(Game.Progress>0||Game.ActionText=="Stack full"))
            {
                float sw=TextWidth(Game.ActionText,15)+46;
                Box(640-sw*.5f,676,sw,36,18,Alpha(222,Ink));
                Write(Game.ActionText,640,691,15,Cream);
                if(Game.Progress>0)Progress(640-sw*.4f,702,sw*.8f,4,Game.Progress,Muted,Green);
            }
            if(Game.BannerRemaining>0)Toast(Game.Banner,101);
        }
        private void ReadyDot(float x,float y){Circle(x,y,10,White);Circle(x,y,7,ColorHex(0x32AC7D));}
        private int TextWidth(string text,int pixels){return (int)Math.Ceiling(g.MeasureString(text,TextFont(pixels),1700,leading).Width);}
        private void Toast(string content,float y)
        {
            float w=Math.Min(1160,TextWidth(content,18)+50);
            Framed(640-w*.5f,y-22,w,44,22,Alpha(240,Ink),Cream);
            Write(content,640,y-1,18,Cream);
        }

        private void DrawPlayfield()
        {
            RestaurantSimulation sim=Game.Sim;EconomyManager earn=sim.Economy;
            string hint;FloorPoint nextTarget=Game.Guide(out hint);
            PointF player=scene.Frame.Screen(Game.Player.Pos);
            if(Game.HasWalkTarget)
            {
                PointF destination=scene.Frame.Screen(Game.WalkTarget);
                float radius=17+3*(Game.Still?0:Mathf.Cos(Game.Clock*7));
                using(Pen outline=new Pen(Alpha(221,White),3))
                    g.DrawEllipse(outline,destination.X-radius,destination.Y-radius*.61f,radius*2,radius*1.22f);
            }
            float pulse=Game.Still?0:Mathf.Sin(Game.Clock*4.2f);
            // World-space baker, service and cleaning prompts stay attached to their stations.
            for(int i=0;i<2;i++)
            {
                if(sim.Production.Ovens[i].Enabled)
                {
                    int ready=sim.Production.Ovens[i].Ready;
                    FloorPoint point=R.OvenAccess[i];
                    PointF tag=scene.Frame.Screen(R.OvenCenters[i],1.8f);
                    tag.Y+=37;
                    Badge(point,Station.Oven,i,tag,"Bake  "+ready,"oven",Green,sim.Production.Progress(i),nextTarget);
                    if(!Game.Still)
                    {
                        PointF vent=scene.Frame.Screen(R.OvenCenters[i].X+.63f,2.7f,R.OvenCenters[i].Z+.17f);
                        for(int j=0;j<3;j++)
                        {
                            float t=(Game.Clock*.67f+j*.33f)%1;
                            Circle(vent.X+8*Mathf.Sin(5*t)+j*2,vent.Y-t*55,3+t*8,Alpha((int)(132*(1-t)),White));
                        }
                    }
                }
                if(sim.Orders.LaneEnabled(i))
                {
                    PointF counter=scene.Frame.Screen(R.CounterCenters[i],1.22f);
                    counter.X-=i==0?23:0;counter.Y-=13;
                    Badge(R.CounterAccess[i],Station.Counter,i,counter,(i==0?"Serve  ":"To go  ")+sim.Orders.Stock(i),
                        i==0?"tray":"bag",Peony,1,nextTarget);
                }
            }
            PointF till=scene.Frame.Screen(R.Register,.82f);
            Badge(R.Register,Station.Till,0,till,earn.Register>0?"Till  +"+earn.Register:"Till","coin",Gold,1,nextTarget);

            foreach(TableSlot slot in sim.Orders.Tables)
            {
                if(slot.Phase==TablePhase.Dirty||slot.Phase==TablePhase.Cleaning)
                {
                    PointF t=scene.Frame.Screen(R.TableCenters[slot.Index],1.4f);
                    Badge(R.CleanAccess(slot.Index),Station.Clean,slot.Index,t,"Clean","sparkle",Gold,slot.CleanProgress,nextTarget);
                }
            }

            // Player identification, contact outlines and order stickers.
            PointF label=scene.Frame.Screen(Game.Player.Pos,2.15f);
            float py=label.Y-8+pulse*2;
            using(Brush b=new SolidBrush(Wine))g.FillPolygon(b,new[]{new PointF(label.X-9,py-10),new PointF(label.X+9,py-10),new PointF(label.X,py+1)});
            Icon("heart",label.X,py-18,33);
            if(Game.Player.CarryCount>0)
            {
                float at=player.Y-55;
                Card(player.X+31,at-12,59,29,13,Paper);
                Icon("pizza",player.X+46,at+2,26);Write("x"+Game.Player.CarryCount,player.X+58,at+1,14,Ink,-1);
            }
            foreach(Visitor v in Game.Guests)
            {
                CustomerOrder order=v.Order;
                PointF p=scene.Frame.Screen(v.Body.Pos,1.85f);
                if(order.Phase==CustomerPhase.Queueing)
                {
                    if(!order.AtQueuePoint)continue;
                    int queueSlot=sim.Orders.QueueIndex(order);
                    // Use the side of the line opposite the station markers.
                    float centerX=p.X+73,centerY=p.Y+13;
                    if(queueSlot>0)centerY+=1;
                    float fraction=Mathf.Clamp(1-order.Waited/order.Patience,0,1);
                    string mood=order.Mood(earn.InRush).ToString().ToLowerInvariant();
                    Card(centerX-50,centerY-21,100,45,19,Paper);
                    using(Brush b=new SolidBrush(Paper))g.FillPolygon(b,new[]{new PointF(centerX-39,centerY+17),
                        new PointF(centerX-49,centerY+32),new PointF(centerX-23,centerY+17)});
                    Icon("pizza",centerX-29,centerY-1,32);
                    Write("x"+order.Quantity,centerX-2,centerY-3,17,Ink);
                    Icon(mood,centerX+28,centerY-3,32);
                    Progress(centerX-31,centerY+13,65,4,fraction,Fog,fraction<.32f?Pink:Green);
                }
                if(order.Phase==CustomerPhase.ToSeat||order.Phase==CustomerPhase.AwaitingWaiter||order.Phase==CustomerPhase.Leaving)
                    Icon(order.Paid?"satisfied":"impatient",p.X,p.Y-11,34);
            }
            foreach(Teammate member in Game.Team)
            {
                PointF t=scene.Frame.Screen(member.Body.Pos,2.19f);
                Color ink=member.Role==UpgradeId.Chef?Forest:member.Role==UpgradeId.Cashier?Ink:Wine;
                Box(t.X-27,t.Y-14,54,23,11,Alpha(240,Paper));Write(member.Body.Name,t.X,t.Y-4,14,ink);
            }
            foreach(Popup b in Game.Bubbles)
            {
                float t=1-b.Life/1.55f;
                PointF spot=scene.Frame.Screen(b.Spot,1.75f+(Game.Still?.25f:1.05f)*t);
                int w=TextWidth(b.Text,17)+25;
                int a=(int)(Mathf.Clamp(b.Life*3,0,1)*250);
                Box(spot.X-w/2,spot.Y-18,w,33,15,Alpha(a,Ink));Write(b.Text,spot.X,spot.Y-2,17,Alpha(a,b.Tint=="Mint"?Green:Gold));
            }
            FestivalEffects(earn);
        }
        private void Badge(FloorPoint floor,Station type,int index,PointF tag,string caption,string icon,Color tint,float amount,FloorPoint recommendation)
        {
            PointF foot=scene.Frame.Screen(floor);
            bool star=FloorPoint.Distance(recommendation,floor)<.05f&&!Game.UseOverlay;
            bool hover=Within(tag.X-51,tag.Y-19,102,40);
            bool selected=Game.Current==type&&Game.Index==index;
            if(!selected||!Game.Player.Walking)
            {
                Color glow=selected?ColorHex(0x5AD3A4):star?ColorHex(0xF65783):tint;
                float rad=star?44+2*Mathf.Sin(Game.Clock*4):36;
                using(Pen edge=new Pen(Alpha(215,White),3))
                using(Pen ring=new Pen(Alpha(228,glow),4))
                {
                    g.FillEllipse(Fill(Alpha(65,glow)),foot.X-rad,foot.Y-rad*.67f,rad*2,rad*1.34f);
                    g.DrawEllipse(edge,foot.X-rad,foot.Y-rad*.67f,rad*2,rad*1.34f);
                    g.DrawEllipse(ring,foot.X-rad+4,foot.Y-rad*.67f+4,rad*2-8,rad*1.34f-8);
                }
            }
            // Keep labels clear of the chef when standing directly at a station.
            PointF position=scene.Frame.Screen(Game.Player.Pos,.94f);
            if(Math.Abs(tag.X-position.X)<78&&Math.Abs(tag.Y-position.Y)<94)
            {
                tag.X=position.X+(type==Station.Counter?-110:112);
                tag.Y=position.Y-52;
            }
            int w=TextWidth(caption,16)+53;
            int h=37;
            bool focus=star||selected||hover;
            Color bg=focus?Wine:Paper,foreground=focus?White:Ink;
            float px=tag.X-w/2,py=tag.Y-h/2;
            Box(px,py+3,w,h,18,Alpha(80,Ink));
            Framed(px,py,w,h,18,bg,focus?White:tint,2);
            Icon(icon,px+20,tag.Y,31);
            Write(caption,px+37,tag.Y-1,16,foreground,-1);
            if(type==Station.Oven&&amount<1)Ring(px+20,tag.Y,14,Gold,2.6f,amount);
            if(selected&&Game.Progress>0)Progress(px+10,py+h+2,w-20,6,Game.Progress,White,Green);
            if(star&&!Game.Still)
            {
                float by=py-9+3*Mathf.Sin(Game.Clock*4);
                using(Pen p=new Pen(White,7)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLines(p,new[]{new PointF(tag.X-9,by-6),new PointF(tag.X,by),new PointF(tag.X+9,by-6)});}
                using(Pen p=new Pen(Pink,4)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLines(p,new[]{new PointF(tag.X-9,by-6),new PointF(tag.X,by),new PointF(tag.X+9,by-6)});}
            }
            FloorPoint goal=floor;
            string button=type.ToString()+index;
            Hitbox(button,px-4,py-8,w+8,h+14,delegate{Game.Walk(goal);});
            Hitbox(button+"Pad",foot.X-40,foot.Y-26,80,52,delegate{Game.Walk(goal);});
            pads.Add(new Zone{Spot=floor,Station=type,Index=index,Label=tag,Urgent=star});
        }
        private void FestivalEffects(EconomyManager e)
        {
            if(Game.Still)return;
            int count=e.InRush?72:12;
            for(int i=0;i<count;i++)
            {
                float x=(i*139.21f+42+21*Mathf.Sin(Game.Clock*.52f+i*7))%1280;
                float y=(Game.Clock*(33+i%9*4)+i*67.23f)%820-10;
                float w=2.3f+i%5;
                g.FillEllipse(Fill(Alpha(159,i%2==0?Peony:Paper)),x,y,w*1.5f,w*.78f);
            }
            float t=Game.Clock-Game.LastUpgrade;
            if(t<1.33f)
            {
                PointF actor=scene.Frame.Screen(Game.Player.Pos,1.35f);
                for(int k=0;k<32;k++)
                {
                    float a=(float)(Math.PI*2*k/32);
                    float x=actor.X+Mathf.Cos(a)*t*(85+k%5*23),y=actor.Y+Mathf.Sin(a)*81*t-196*t+195*t*t;
                    g.FillRectangle(Fill(k%3==0?Green:k%2==0?Pink:Gold),x,y,9,5);
                }
            }
        }

        public void Dispose()
        {
            foreach(var pair in icons)pair.Value.Dispose();
            foreach(var pair in brushes)pair.Value.Dispose();
            foreach(var pair in fonts)pair.Value.Dispose();
            center.Dispose();leading.Dispose();trailing.Dispose();
        }
    }
}
