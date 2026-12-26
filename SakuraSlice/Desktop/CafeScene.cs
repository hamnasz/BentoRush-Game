using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Threading.Tasks;
using R=SakuraSlice.RestaurantLayout;

namespace SakuraSlice
{
    public sealed class Avatar
    {
        public readonly Transform Root;
        public readonly ChibiRig Rig;
        public readonly CharacterDesign Design;
        public readonly List<Transform> Pies=new List<Transform>();
        public bool Busy;
        public Avatar(ArtPalette art,CharacterDesign design)
        {
            Design=design;
            Root=art.Group(design.Name,null,Vector3.zero);
            Rig=CharacterArt.Build(art,Root,design,0);
            // Hair is built from separate locks and balls. Leaning their normals away from the head's centre
            // makes them catch the light as one head of hair, with the parts showing only as soft folds.
            Rig.Head.IsHub=true;
            foreach(Transform t in Rig.Head.Children)
            {
                float lean=t.name=="Crown of hair"||t.name=="Back hair"?.50f:t.name=="Sculpted fringe"||t.name=="Glossy side lock"||t.name=="Side swept forelock"?.62f:t.name=="Swept ponytail"?.25f:0;
                if(lean>0){t.Hub=Rig.Head;t.HubBlend=lean;}
            }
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

    /// <summary>Dresses the authored room with the detail meshes from Tools/GenerateArt.py. It only adds to, hides or
    /// swaps parts of the scene graph, so game rules, collision and the Unity prefabs are untouched.</summary>
    internal sealed class SceneDetail
    {
        private const int Iron=0x574B58,IronDark=0x443A47,Bark=0x8C5F4D;
        private readonly ArtPalette art;
        private readonly List<Transform[]> coals=new List<Transform[]>(),flames=new List<Transform[]>();
        public readonly List<Transform> Beds=new List<Transform>();
        public SceneDetail(ArtPalette palette){art=palette;}

        private static Transform Part(string name,string mesh,int tint,Finish finish,Transform parent,Vector3 at,Vector3 size,Vector3 turn=default(Vector3))
        {
            return new Transform(name,parent,at){Geometry=ShapeMesh.Load(mesh),Tint=tint,Finish=finish,localScale=size,localEulerAngles=turn};
        }
        private static float Vary(int seed)
        {double v=Math.Sin(seed*127.1+311.7)*43758.5453;return (float)(v-Math.Floor(v));}
        private static Transform Child(Transform parent,string name)
        {foreach(Transform t in parent.Children)if(t.name==name)return t;return null;}
        private static void Hide(Transform parent,string name)
        {foreach(Transform t in parent.Children)if(t.name==name)t.SetActive(false);}

        public void Dress(Transform root)
        {
            foreach(Transform t in root.Children.ToArray())Dress(t);
            string n=root.name;
            if(n.StartsWith("Rose-gold pizza oven"))Oven(root);
            else if(n=="Pepperoni and basil pizza")Pizza(root);
            else if(n.StartsWith("Sakura dining"))Table(root);
            else if(n=="Cherry garden arched window")Window(root);
            else if(n=="Cream and rose wainscot")Skirting(root);
            else if(n=="Flowering planter")Planter(root);
            else if(n=="Blossoming ornamental cherry tree")
                foreach(Transform t in root.Children)if(t.name=="Blossom canopy"||t.name=="Crown of blossoms")t.Geometry=ShapeMesh.Load("BlossomPuff");
        }

        // Cheese with real bubbles, cupped pepperoni that each sit at their own angle, and curled basil.
        public void Pizza(Transform pie)
        {
            float d=Child(pie,"Hand-shaped crust").localScale.x;int seed=(int)(Math.Abs(pie.localPosition.x*37+pie.localPosition.y*91)+1);
            pie.Children.RemoveAll(delegate(Transform t){return t.name=="Melted cheese"||t.name=="Pepperoni"||t.name=="Fresh basil"||t.name=="Central salami";});
            Transform top=new Transform("Toppings",pie,Vector3.zero);
            Part("Bubbly cheese","BubblyCheese",0xFFDD97,Finish.Melted,top,new Vector3(0,.050f,0),new Vector3(d*.81f,.105f,d*.81f),new Vector3(0,seed*47,0));
            for(int i=0;i<8;i++)
            {
                float a=i*2.4f+seed,far=d*(.10f+.27f*Vary(seed+i*3));
                Part("Toasted blister","RoundBall",i%3==0?0xD98F4C:0xEDB266,Finish.Melted,top,new Vector3(far*Mathf.Cos(a),.087f,far*Mathf.Sin(a)),new Vector3(d*.075f,.030f,d*.060f));
            }
            int[] reds={0xC4474C,0xB53D45,0xCD5350};
            for(int i=0;i<7;i++)
            {
                float a=(i*60+12)*Mathf.Deg2Rad+(Vary(seed+i)-.5f)*.35f,far=i==6?d*.05f:d*(.255f+.035f*(Vary(seed*3+i)-.5f));
                Vector3 at=new Vector3(far*Mathf.Cos(a),.105f+.010f*Vary(i+seed*5),far*Mathf.Sin(a));
                float size=d*(.180f+.020f*Vary(i*7+seed));
                Part("Cupped pepperoni","Pepperoni",reds[(i+seed)%3],Finish.Greasy,top,at,new Vector3(size,.050f,size),
                    new Vector3(-13+26*Vary(seed+i*11),Vary(i+seed)*360,-13+26*Vary(seed+i*17)));
            }
            for(int i=0;i<4;i++)
            {
                float a=(i*90+38)*Mathf.Deg2Rad+Vary(seed+i*5)*.5f,far=d*(i==3?.32f:.15f);
                Part("Glossy basil","BasilLeaf",i%2==0?0x4E9C5B:0x3F8A55,Finish.Leafy,top,new Vector3(far*Mathf.Cos(a),.133f,far*Mathf.Sin(a)),
                    new Vector3(d*.19f,.085f,d*.215f),new Vector3(-8+16*Vary(i+seed*2),Vary(seed*7+i)*360,-9+18*Vary(i*3+seed)));
            }
        }

        private void Oven(Transform oven)
        {
            int[] fired={0xE8B49F,0xDE9F8D,0xF0C8B2,0xE3A996};int n=0;
            Hide(oven,"Warm baking deck");
            // Eleven wedge-cut bricks around the mouth and four in each jamb. The old cream frame shows between them as mortar.
            for(int i=0;i<11;i++)
            {
                float a=(i+.5f)/11*(float)Math.PI,x=.772f*Mathf.Cos(a),y=.712f*Mathf.Sin(a),lean=(float)Math.Atan2(y*.772f/.712f,x*.712f/.772f)/Mathf.Deg2Rad-90;
                bool key=i==5;
                Part("Arch brick","ArchBrick",key?0xF7DCC8:fired[(i*3+1)%4],Finish.Satin,oven,new Vector3(x,1.27f+y+(key?.02f:0),-.865f-(key?.02f:.012f*Vary(i))),
                    new Vector3(key?.215f:.192f,key?.31f:.255f,.17f),new Vector3(0,0,lean+(Vary(i+40)-.5f)*2.5f));
            }
            for(int side=-1;side<=1;side+=2)for(int i=0;i<4;i++)
                Part("Jamb brick","ArchBrick",fired[(n++*5+2)%4],Finish.Satin,oven,new Vector3(side*.772f,.545f+i*.205f,-.865f-.010f*Vary(i+side*9)),new Vector3(.255f,.188f,.165f),
                    new Vector3(0,0,(Vary(i*3+side)-.5f)*2));
            // Two riveted iron hoops over the vault.
            foreach(float z in new[]{-.60f,.52f})
            {
                Part("Iron hoop","ArchRim",Iron,Finish.Iron,oven,new Vector3(0,1.645f,z),new Vector3(2.145f,1.425f,.105f));
                for(int i=0;i<=10;i++)
                {
                    float a=i/10f*(float)Math.PI;
                    Part("Rivet","Rivet",0x7C6E7C,Finish.Iron,oven,new Vector3(1.075f*Mathf.Cos(a),1.645f+.715f*Mathf.Sin(a),z),new Vector3(.078f,.055f,.078f),new Vector3(0,0,a/Mathf.Deg2Rad-90));
                }
                foreach(float y in new[]{1.05f,1.35f})foreach(int side in new[]{-1,1})
                    Part("Rivet","Rivet",0x7C6E7C,Finish.Iron,oven,new Vector3(1.075f*side,y,z),new Vector3(.078f,.055f,.078f),new Vector3(0,0,-90*side));
            }
            // Ember bed: this group is redrawn as it flickers, everything above is baked with the room.
            Transform bed=new Transform("Ember bed",oven,new Vector3(0,.70f,-.955f));Beds.Add(bed);
            Part("Ash","RoundBox",0x5A4148,Finish.Matte,bed,new Vector3(0,.006f,0),new Vector3(1.13f,.05f,.18f));
            Transform[] lumps=new Transform[24];
            for(int i=0;i<lumps.Length;i++)
            {
                float size=.088f+.045f*Vary(i*3+1);bool back=i%2==0;
                lumps[i]=Part("Coal","Coal",0x4A2F35,Finish.Matte,bed,new Vector3(-.51f+i*.0443f,.045f+(back?.028f:0)+.022f*Vary(i),back?.035f:-.040f),new Vector3(size,size*.82f,size),new Vector3(i*50,i*83,i*31));
            }
            coals.Add(lumps);
            Transform[] fire=new Transform[5];
            for(int i=0;i<fire.Length;i++)
                fire[i]=Part("Small flame","Petal",i%2==0?0xFF9A4E:0xFFD27C,Finish.Lamp,bed,new Vector3(-.40f+i*.165f,.12f,.03f-.02f*(i%2)),new Vector3(.12f,.24f,.09f));
            flames.Add(fire);
            Part("Wooden peel","Peel",0xD9A56E,Finish.Satin,oven,new Vector3(1.335f,.925f,-.875f),new Vector3(.60f,1.84f,.085f),new Vector3(5,9,8));
        }
        private static int Ember(float heat)
        {
            // Eight steps from charred to bright orange keep the colour tables few.
            float t=(int)(Mathf.Clamp(heat,0,.999f)*8)/7f;
            return (int)(74+181*Math.Min(1,t*1.25f))<<16|(int)(44+124*t*t)<<8|(int)(50+24*t*t);
        }
        /// <summary>Flicker. Embers breathe slowly out of step with each other; flames stretch and lean faster. Returns the glow, 0 to 1.</summary>
        public float Burn(int oven,float time,bool still)
        {
            float t=still?0:(int)(time*20)/20f+oven*3.7f,sum=0;
            Transform[] lumps=coals[oven];
            for(int i=0;i<lumps.Length;i++)
            {
                float heat=.42f+.30f*Mathf.Sin(t*(1.7f+Vary(i)*1.9f)+i*2.4f)+.22f*Mathf.Sin(t*5.3f+i*1.1f)*Vary(i+9)+(i%3==0?.18f:0);
                lumps[i].Tint=Ember(heat);lumps[i].Finish=heat>.45f?Finish.Lamp:Finish.Matte;sum+=heat;
            }
            Transform[] fire=flames[oven];
            for(int i=0;i<fire.Length;i++)
            {
                float lick=.80f+.28f*Mathf.Sin(t*(7.1f+i)+i*1.9f)+.14f*Mathf.Sin(t*13.7f+i*4);
                fire[i].localScale=new Vector3(.125f-.02f*lick,.25f*lick,.09f);fire[i].localPosition=new Vector3(fire[i].localPosition.x,.045f+.115f*lick,fire[i].localPosition.z);
                fire[i].localEulerAngles=new Vector3(0,0,9*Mathf.Sin(t*4.4f+i*2.2f));
            }
            return Mathf.Clamp(sum/lumps.Length*1.5f+.10f*Mathf.Sin(t*9.1f),0,1);
        }

        private static void Table(Transform table)
        {
            Hide(table,"Pedestal base");Hide(table,"Pedestal");
            Part("Table apron","RoundBox",ArtPalette.ColorOf("WoodHoney"),Finish.Satin,table,new Vector3(0,.775f,0),new Vector3(1.46f,.13f,1.22f));
            foreach(float x in new[]{-.66f,.66f})foreach(float z in new[]{-.53f,.53f})
            {
                Part("Turned leg","TableLeg",ArtPalette.ColorOf("Wood"),Finish.Satin,table,new Vector3(x,.505f,z),new Vector3(.185f,.62f,.185f));
                Part("Cast-iron foot","IronFoot",Iron,Finish.Iron,table,new Vector3(x,.125f,z),new Vector3(.25f,.25f,.25f),new Vector3(0,x*z>0?35:-35,0));
            }
            Transform stand=new Transform("Napkin holder",table,new Vector3(.52f,1.056f,.40f)){localEulerAngles=new Vector3(0,-14,0)};
            Part("Holder base","RoundBox",0xD8A48E,Finish.Metal,stand,new Vector3(0,.014f,0),new Vector3(.32f,.028f,.17f));
            foreach(float z in new[]{-.066f,.066f})Part("Holder plate","ArchFill",0xD8A48E,Finish.Metal,stand,new Vector3(0,.115f,z),new Vector3(.29f,.19f,.018f));
            Part("Folded napkins","NapkinFan",0xFFFAF1,Finish.Matte,stand,new Vector3(0,.150f,0),new Vector3(.25f,.25f,.105f));
        }

        private static void Window(Transform window)
        {
            Transform glass=Child(window,"Rose window frame");float w=glass.localScale.x,h=glass.localScale.y;
            Hide(window,"Glass reflection");
            Part("Moulded casing","WindowFrame",0xF3A9BA,Finish.Satin,window,new Vector3(0,.01f,-.045f),new Vector3(w*1.03f,h*1.03f,.30f));
            Transform sill=Child(window,"Window sill");
            Part("Sill nosing","RoundBox",ArtPalette.ColorOf("WoodSoft"),Finish.Satin,window,sill.localPosition+new Vector3(0,.055f,-.02f),new Vector3(w+.30f,.05f,.40f));
            foreach(int side in new[]{-1,1})
                Part("Sill bracket","ArchBrick",ArtPalette.ColorOf("Wood"),Finish.Satin,window,sill.localPosition+new Vector3(side*w*.36f,-.13f,.03f),new Vector3(.09f,.18f,.20f));
            // A small round latch where the glazing bars cross.
            Part("Brass latch","Rivet",0xFBC064,Finish.Metal,window,new Vector3(0,-.15f,-.17f),new Vector3(.12f,.06f,.12f),new Vector3(-90,0,0));
        }

        private static void Skirting(Transform wall)
        {
            Transform old=Child(wall,"Base molding");float width=old.localScale.x;old.SetActive(false);
            Part("Ogee baseboard","Baseboard",ArtPalette.ColorOf("Cream"),Finish.Satin,wall,new Vector3(0,.135f,-.20f),new Vector3(width,.27f,.20f));
        }

        // Tall planters become potted cherry trees: a bent trunk with three tiers of side branches, darker blossom low and pale on top.
        private static void Planter(Transform planter)
        {
            Transform pot=Child(planter,"Ceramic pot");float h=pot.localScale.y/.38f;
            if(h<.8f||planter.localPosition.y!=0)return;
            Hide(planter,"Leaf branch");int seed=(int)Math.Abs(planter.localPosition.x*13+planter.localPosition.z*7);
            Part("Pot rim band","Donut",0xFFDFE8,Finish.Glazed,planter,new Vector3(0,h*.33f,0),new Vector3(h*.47f,h*.10f,h*.47f));
            float foot=h*.32f,tall=h*.98f,spin=seed*41;
            Transform tree=new Transform("Potted sakura",planter,new Vector3(0,foot,0)){localEulerAngles=new Vector3(0,spin,0)};
            Part("Trunk","SakuraBranch",Bark,Finish.Matte,tree,new Vector3(0,tall*.5f,0),new Vector3(h*.72f,tall,h*.72f));
            int[] layer={0xF29DBB,0xFBB2CB,0xFFD3E0};
            for(int tier=0;tier<3;tier++)
            {
                float y=tall*(.42f+.24f*tier),reach=h*(.36f-.085f*tier);int arms=4-tier/2;
                for(int i=0;i<arms;i++)
                {
                    float a=(i*360f/arms+tier*47+Vary(seed+tier*5+i)*24)*Mathf.Deg2Rad,out_=reach*(.90f+.25f*Vary(i+tier*7+seed));
                    Vector3 from=new Vector3(h*.10f*Mathf.Sin(y/tall*4.2f),y,0),tip=from+new Vector3(out_*Mathf.Cos(a),h*(.15f+.05f*tier),out_*Mathf.Sin(a));
                    Transform arm=Part("Layered branch","SakuraBranch",Bark,Finish.Matte,tree,(from+tip)*.5f,new Vector3(h*.26f,(tip-from).magnitude*1.05f,h*.26f));
                    arm.localRotation=Quaternion.FromToRotation(Vector3.up,tip-from);
                    float puff=h*(.40f-.045f*tier)*(.88f+.24f*Vary(i*5+tier+seed));
                    Part("Blossom","BlossomPuff",layer[tier],Finish.Matte,tree,tip+Vector3.up*(h*.03f),new Vector3(puff,puff*.66f,puff),new Vector3(0,i*97+tier*31,0));
                    if((i+tier)%2==0)Part("Blossom tuft","BlossomPuff",layer[Math.Min(2,tier+1)],Finish.Matte,tree,tip+new Vector3(-out_*.32f*Mathf.Cos(a),h*.10f,-out_*.32f*Mathf.Sin(a)),new Vector3(puff*.66f,puff*.48f,puff*.66f),new Vector3(0,i*61,0));
                }
            }
            Part("Crown blossom","BlossomPuff",0xFFE3EB,Finish.Matte,tree,new Vector3(h*.02f,tall*1.06f,0),new Vector3(h*.42f,h*.30f,h*.40f));
            for(int i=0;i<7;i++)
            {
                float a=i*2.4f+seed,far=h*(.27f+.22f*Vary(i+seed));
                Part("Fallen petal","Petal",i%2==0?0xFEB6CE:0xFFDFE8,Finish.Matte,planter,new Vector3(far*Mathf.Cos(a),.008f,far*Mathf.Sin(a)),new Vector3(.055f,.085f,.05f),new Vector3(90,i*70,0));
            }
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
        // One model per guest on screen, so everyone can be posed once and drawn at the same time on different cores.
        private readonly Dictionary<int,List<Avatar>> wardrobe=new Dictionary<int,List<Avatar>>();
        private sealed class Actor { public Walker Body;public Avatar Model;public Crew Mate;public Sprite Picture=new Sprite(),Load=new Sprite();public Raster Sheet;public Transform[] Nodes=new Transform[12];public Pose[] Bases=new Pose[12];public int Count,Style=-1,Age;public float Near,Yaw;public FloorPoint At;public bool Drawn,Fresh; }
        private readonly List<Actor> cast=new List<Actor>();
        /// <summary>The four hired assistants. Each has a skinned model of their own; customers keep the simple toy bodies.</summary>
        private sealed class Crew { public HeroGirl Model;public readonly List<Transform> Pies=new List<Transform>(); }
        private static readonly string[] crewFiles={"Momo.bytes","Ren.bytes","Aki.bytes","Yuzu.bytes"}; // chef, cashier, waiter, cleaner
        private readonly Crew[] crew=new Crew[4];
        private Crew Mate(int style)
        {
            int i=style-9;if(i<0||i>=crew.Length)return null;
            if(crew[i]==null)crew[i]=new Crew{Model=new HeroGirl(crewFiles[i])};
            return crew[i];
        }
        /// <summary>A separate copy for the playtest, so posing it doesn't disturb whoever is at work.</summary>
        public static HeroGirl Assistant(int index){return new HeroGirl(crewFiles[index]);}
        private int castCount;
        private readonly SceneDetail detail;
        private readonly Raster bench=Raster.Offscreen(840,840,69*Raster.Fold);
        private readonly Dictionary<Transform,Sprite> pictures=new Dictionary<Transform,Sprite>();
        private readonly Transform[] one=new Transform[1];private readonly Pose[] oneBase=new Pose[1];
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
            detail=new SceneDetail(Art);detail.Dress(root);bench.Fine=true;
            pizza=Props.Pizza(Art,null,Vector3.zero,.68f);detail.Pizza(pizza);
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
            if(t.name=="Animated sliding panel"||t.name=="Animated oven fire"||t.name=="Ember bed"||t.name=="Used dishes"||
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
            foreach(Transform tree in extra.Children)if(tree.name=="Blossoming ornamental cherry tree")detail.Dress(tree);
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
            for(int i=0;i<detail.Beds.Count;i++)
            {
                if(!detail.Beds[i].Visible)continue;
                float glow=detail.Burn(i,cafe.Clock,cafe.Still);Vector3 mouth=detail.Beds[i].Matrix.origin;
                Frame.GlowFloor(mouth.x,mouth.z-.42f,1.25f,.35f+.55f*glow);
            }
            foreach(Transform node in dynamicPieces)
            {
                if(!node.Visible)continue;
                Uncover(node);DrawPiece(node,node.Parent.Matrix);
            }
            Hero.PoseNow(cafe.Player,cafe.Still,cafe.Clock);
            castCount=0;
            foreach(List<Avatar> list in wardrobe.Values)foreach(Avatar a in list)a.Busy=false;
            foreach(Visitor customer in cafe.Guests)Join(customer.Body,customer.Order.Id*.521f);
            foreach(Teammate employee in cafe.Team)Join(employee.Body,(float)employee.Role);
            for(int i=0;i<castCount;i++)
            {
                Avatar m=cast[i].Model;
                if(cast[i].Mate!=null)
                {
                    HeroGirl g=cast[i].Mate.Model;Ground(cast[i].Body,g.JointAt("LeftToes"),g.JointAt("RightToes"),g.ToeRest);continue;
                }
                Ground(cast[i].Body,m.Rig.LeftFoot.Matrix.Point(new Vector3(0,0,.05f)),m.Rig.RightFoot.Matrix.Point(new Vector3(0,0,.05f)),.115f);
            }
            Ground(cafe.Player,Hero.JointAt("LeftToes"),Hero.JointAt("RightToes"),.066f);
            Parallel.For(0,castCount,delegate(int i)
            {
                Actor c=cast[i];if(!c.Fresh)return;
                if(c.Mate!=null)
                {
                    c.Mate.Model.Print(c.Picture,Frame.Scale);c.Drawn=true;
                    if(c.Count>0){c.Sheet.Fine=true;c.Sheet.Rim=false;c.Sheet.Print(c.Load,c.Nodes,c.Bases,c.Count);}
                    return;
                }
                c.Sheet.Fine=true;c.Sheet.Rim=true;
                c.Drawn=c.Sheet.Print(c.Picture,c.Nodes,c.Bases,c.Count);
            });
            // Far to near, so soft edges blend with whoever stands behind.
            cast.Sort(0,castCount,Comparer<Actor>.Create(delegate(Actor x,Actor y){return x.Near.CompareTo(y.Near);}));
            float here=Raster.Near(cafe.Player.Pos.X,0,cafe.Player.Pos.Z);bool shown=false;
            for(int i=0;i<castCount;i++)
            {
                if(!shown&&cast[i].Near>here){DrawHero(cafe.Player);shown=true;}
                if(cast[i].Drawn){Frame.Blit(cast[i].Picture);if(cast[i].Mate!=null&&cast[i].Count>0)Frame.Blit(cast[i].Load);}
                else for(int k=0;k<cast[i].Count;k++)Frame.Draw(cast[i].Nodes[k],cast[i].Bases[k],true,false);
            }
            if(!shown)DrawHero(cafe.Player);
            foreach(FlyingPie flight in cafe.Arcs)
            {
                float t=Mathf.Clamp(flight.Age/.27f,0,1);
                Vector3 at=flight.ToHand?new Vector3(cafe.Player.Pos.X,1.11f,cafe.Player.Pos.Z):flight.To;
                pizza.localPosition=flight.From*(1-t)+at*t+Vector3.up*(Mathf.Sin(t*3.14159f)*.85f);
                pizza.localRotation=Quaternion.Euler(0,t*200,0);Show(pizza,true);one[0]=pizza;oneBase[0]=Pose.Identity;
                if(bench.Print(flying,one,oneBase,1))Frame.Blit(flying);
            }
            Frame.Grade();
        }
        private readonly FloorShade[] shade=new FloorShade[4];
        private readonly Sprite flying=new Sprite(),tray=new Sprite();
        private static void Show(Transform pie,bool toppings){pie.Children[pie.Children.Count-1].SetActive(toppings);}
        /// <summary>In a stack only the top pizza's toppings can be seen, so the others keep just their crust.</summary>
        private static void Uncover(Transform group)
        {
            List<Transform> all=group.Children;
            for(int i=0;i<all.Count;i++)
            {
                if(!all[i].activeSelf||all[i].name!="Pepperoni and basil pizza")continue;
                Vector3 p=all[i].localPosition;bool open=true;
                for(int k=0;k<all.Count&&open;k++)
                {
                    Vector3 q=all[k].localPosition;
                    if(k!=i&&all[k].activeSelf&&all[k].name==all[i].name&&q.y>p.y&&Math.Abs(q.x-p.x)<.05f&&Math.Abs(q.z-p.z)<.05f)open=false;
                }
                Show(all[i],open);
            }
        }
        /// <summary>Doors, food and fire. A piece is drawn once and its picture reused until something in it changes.</summary>
        private void DrawPiece(Transform node,Pose parent)
        {
            Sprite s;if(!pictures.TryGetValue(node,out s))pictures.Add(node,s=new Sprite());
            long key=Sprite.KeyOf(node,17);
            if(s.Key!=key)
            {
                one[0]=node;oneBase[0]=parent;
                if(!bench.Print(s,one,oneBase,1)){Frame.Draw(node,parent,true,false);return;}
                s.Key=key;
            }
            Frame.Blit(s);
        }
        /// <summary>Give a guest or worker a model of their own for this frame, pose it, and line up what they carry.</summary>
        private void Join(Walker body,float offset)
        {
            Crew mate=Mate(body.Style);if(mate!=null){JoinCrew(body,mate);return;}
            List<Avatar> list;if(!wardrobe.TryGetValue(body.Style,out list))wardrobe.Add(body.Style,list=new List<Avatar>());
            Avatar model=list.Find(delegate(Avatar a){return !a.Busy;});
            if(model==null)
            {
                model=new Avatar(Art,CharacterDesign.Customer(body.Style-1));list.Add(model);
                for(int i=0;i<6;i++){Transform pie=Props.Pizza(Art,null,Vector3.zero,.68f);detail.Pizza(pie);model.Pies.Add(pie);}
            }
            model.Busy=true;model.PoseNow(body,cafe.Still,cafe.Clock,offset);
            if(cast.Count==castCount)cast.Add(new Actor{Sheet=Raster.Offscreen(600,780,69*Raster.Fold)});
            Actor c=cast[castCount++];c.Model=model;c.Mate=null;
            // Someone standing still only breathes, less than a pixel. Their picture is redrawn every third frame, taking turns.
            bool still=c.Body==body&&c.Style==body.Style&&!body.Walking&&body.Weight<.02f&&body.Action==""&&!body.Seated&&body.CarryCount==0&&
                Math.Abs(body.Yaw-c.Yaw)<.2f&&FloorPoint.Distance(body.Pos,c.At)<.0005f;
            c.Age++;c.Fresh=!still||!c.Drawn||c.Age>=3;if(c.Fresh){c.Age=castCount%3==0&&still?1:0;c.Yaw=body.Yaw;c.At=body.Pos;c.Style=body.Style;}
            c.Body=body;c.Near=Raster.Near(body.Pos.X,0,body.Pos.Z);
            c.Nodes[0]=model.Root;c.Bases[0]=Pose.Identity;c.Count=1;
            Vector3 hands=model.Rig.Carry.Matrix.origin;
            for(int i=0;i<Math.Min(body.CarryCount,model.Pies.Count);i++)
            {
                Transform pie=model.Pies[i];pie.localPosition=hands+new Vector3(0,.121f*i,0);pie.localRotation=Quaternion.Euler(0,body.Yaw+i*15,0);
                Show(pie,i==body.CarryCount-1);c.Nodes[c.Count]=pie;c.Bases[c.Count++]=Pose.Identity;
            }
        }
        private void JoinCrew(Walker body,Crew mate)
        {
            HeroGirl g=mate.Model;g.PoseNow(body,cafe.Still,cafe.Clock);
            if(cast.Count==castCount)cast.Add(new Actor{Sheet=Raster.Offscreen(600,780,69*Raster.Fold)});
            Actor c=cast[castCount++];c.Mate=mate;c.Model=null;
            // Same saving as for guests: someone standing idle is redrawn every third frame.
            bool still=c.Body==body&&c.Style==body.Style&&!body.Walking&&body.Weight<.02f&&g.Speed<=0&&body.Action==""&&body.CarryCount==0&&c.Count==0&&
                Math.Abs(body.Yaw-c.Yaw)<.2f&&FloorPoint.Distance(body.Pos,c.At)<.0005f;
            c.Age++;c.Fresh=!still||!c.Drawn||c.Age>=3;if(c.Fresh){c.Age=castCount%3==0&&still?1:0;c.Yaw=body.Yaw;c.At=body.Pos;c.Style=body.Style;}
            c.Body=body;c.Near=Raster.Near(body.Pos.X,0,body.Pos.Z);c.Count=0;
            for(int i=0;i<body.CarryCount&&i<c.Nodes.Length;i++)
            {
                if(mate.Pies.Count==i){Transform made=Props.Pizza(Art,null,Vector3.zero,.68f);detail.Pizza(made);mate.Pies.Add(made);}
                Transform pie=mate.Pies[i];pie.localPosition=g.CarryPoint+new Vector3(0,.121f*i,0);pie.localRotation=Quaternion.Euler(0,body.Yaw+i*15,0);
                Show(pie,i==body.CarryCount-1);c.Nodes[c.Count]=pie;c.Bases[c.Count++]=Pose.Identity;
            }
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
        private readonly List<Transform> held=new List<Transform>();
        private void DrawHero(Walker body)
        {
            Hero.Draw(Frame);
            if(body.CarryCount==0)return;
            Transform[] nodes=new Transform[body.CarryCount];Pose[] bases=new Pose[body.CarryCount];
            for(int i=0;i<body.CarryCount;i++)
            {
                if(held.Count==i){Transform made=Props.Pizza(Art,null,Vector3.zero,.68f);detail.Pizza(made);held.Add(made);}
                held[i].localPosition=Hero.CarryPoint+new Vector3(0,.121f*i,0);held[i].localRotation=Quaternion.Euler(0,body.Yaw+i*15,0);
                Show(held[i],i==body.CarryCount-1);nodes[i]=held[i];bases[i]=Pose.Identity;
            }
            if(bench.Print(tray,nodes,bases,nodes.Length))Frame.Blit(tray);
        }
        public void Dispose(){background.Dispose();Frame.Dispose();}
    }
}
