using UnityEngine;

namespace SakuraSlice
{
    /// <summary>Builds the editable, cutaway cafe out of the original mesh and palette assets.</summary>
    public sealed class RestaurantView
    {
        public const int NavigationLayer = 8;
        public readonly Transform Root;
        public readonly ArtPalette Art;
        public readonly OvenVisual[] Ovens = new OvenVisual[2];
        public readonly CounterVisual[] Counters = new CounterVisual[2];
        public readonly TableVisual[] Tables = new TableVisual[5];
        public readonly StationMarker[] OvenPads = new StationMarker[2], CounterPads = new StationMarker[2], CleanPads = new StationMarker[5];
        public readonly StationMarker TillPad;
        public readonly OvenMeter[] OvenMeters = new OvenMeter[2];
        private Transform annex, limitedFence, decorOne, decorTwo, gardenPreview;
        private Transform leftDoor, rightDoor;
        private float doorOpen, doorUntil;

        public RestaurantView(Transform parent, ArtPalette art, GameRules rules)
        {
            Art = art;
            Root = art.Group("Sakura Slice · Cutaway restaurant", parent, Vector3.zero);
            BuildLandscape();
            BuildRoom();
            for (int i = 0; i < Ovens.Length; i++)
            {
                Ovens[i] = Props.Oven(Art, Root, i, rules.ovenQueue);
                FloorObstacle obstacle = RestaurantLayout.OvenObstacle(i);
                ColliderAt(Ovens[i].Root, Vector3.zero + Vector3.up, new Vector3(obstacle.Width, 2f, obstacle.Depth));
                OvenPads[i] = StationMarker.Create(Art, Root, RestaurantLayout.OvenAccess[i], "BAKE", "Mint", i == 0);
                OvenMeters[i] = OvenMeter.Create(Art, Ovens[i].MeterAnchor);
            }
            for (int i = 0; i < Counters.Length; i++)
            {
                Counters[i] = Props.Counter(Art, Root, i, rules.counterCapacity);
                FloorObstacle obstacle = RestaurantLayout.CounterObstacle(i);
                ColliderAt(Counters[i].Root, Vector3.up * .62f, new Vector3(obstacle.Width, 1.25f, obstacle.Depth));
                CounterPads[i] = StationMarker.Create(Art, Root, RestaurantLayout.CounterAccess[i], i == 0 ? "SERVE" : "TO GO", "Blush", i == 0);
            }
            for (int i = 0; i < Tables.Length; i++)
            {
                Tables[i] = Props.Table(Art, Root, i);
                FloorObstacle obstacle = RestaurantLayout.TableObstacle(i);
                ColliderAt(Tables[i].Root, Vector3.up * .53f, new Vector3(obstacle.Width, 1.05f, obstacle.Depth));
                CleanPads[i] = StationMarker.Create(Art, Root, RestaurantLayout.CleanAccess(i), "CLEAN", "Gold", false);
            }
            TillPad = StationMarker.Create(Art, Root, RestaurantLayout.Register, "TILL", "Gold", true);
            BuildDecorations();
        }

        public static void ColliderAt(Transform parent, Vector3 localPosition, Vector3 size)
        {
            Transform collision = new GameObject("Solid furniture / floor").transform;
            collision.SetParent(parent, false);
            collision.localPosition = localPosition;
            collision.gameObject.layer = NavigationLayer;
            BoxCollider box = collision.gameObject.AddComponent<BoxCollider>();
            box.size = size;
        }

        private void BuildLandscape()
        {
            Transform garden = Art.Group("Diorama garden and soft pathways", Root, Vector3.zero);
            Art.Block("Pastel garden ground", "Garden", garden, new Vector3(2,-.68f,0), new Vector3(42,.35f,29));
            Art.Block("Raised pavement", "GardenDark", garden, new Vector3(0,-.45f,-.25f), new Vector3(20,.22f,15.8f));
            Art.Block("Cream sidewalk", "Cream", garden, new Vector3(1,-.30f,-7.25f), new Vector3(21,.12f,2.18f));
            for(int i=0;i<12;i++)
                Art.Block("Stone paving seam","WoodSoft",garden,new Vector3(-8.5f+i*1.65f,-.231f,-7.25f),new Vector3(.027f,.012f,2.07f));
            Props.SakuraTree(Art,garden,new Vector3(-9.7f,-.40f,2.7f),.91f,71);
            Props.SakuraTree(Art,garden,new Vector3(-6.4f,-.40f,8.0f),.92f,82);
            Props.SakuraTree(Art,garden,new Vector3(8.2f,-.40f,7.8f),1.0f,13);
            Props.SakuraTree(Art,garden,new Vector3(13.9f,-.40f,-3.1f),.75f,27);
            for(int i=0;i<9;i++)
            {
                float x=-9.0f+i*2.55f;
                Art.Ball("Flowering groundcover",i%2==0?"Mint":"GardenDark",garden,new Vector3(x,-.25f,7.1f),new Vector3(1.05f,.57f,.83f));
                Transform clump=Props.Flower(Art,garden,new Vector3(x,-.01f,6.88f),.36f,i%2==0?"Petal":"PetalLight");
                clump.localEulerAngles=new Vector3(25,0,10);
            }
            gardenPreview=Art.Group("Garden expansion sign",garden,new Vector3(10.15f,-.39f,.9f));
            Art.Block("Sign board","Cream",gardenPreview,new Vector3(0,.79f,0),new Vector3(2.4f,1.1f,.15f));
            Art.Block("Sign post","Wood",gardenPreview,new Vector3(0,.34f,0),new Vector3(.15f,.7f,.17f));
            Art.Text("Garden sign lettering",gardenPreview,new Vector3(0,.9f,-.09f),"Garden\nroom",.12f,ArtPalette.ColorOf("Berry"));
            Props.Plant(Art,gardenPreview,new Vector3(-1.47f,0,0),.9f,true);
            Props.Plant(Art,gardenPreview,new Vector3(1.47f,0,0),.9f,true);
        }

        private void BuildRoom()
        {
            Transform baseRoom = Art.Group("Main cafe shell",Root,Vector3.zero);
            BuildFloor(baseRoom, RestaurantLayout.MinX, RestaurantLayout.OriginalMaxX);
            BuildWall(baseRoom,0,6.1f,15.85f,3.05f,0);
            BuildWall(baseRoom,-7.84f,0,12.19f,2.35f,-90);
            BuildWindows(baseRoom);
            BuildFront(baseRoom);
            BuildKitchenShelf(baseRoom);
            limitedFence=Art.Group("Original garden edge",Root,new Vector3(7.82f,0,0));
            Art.Block("Pink right sill","Blush",limitedFence,new Vector3(0,.18f,0),new Vector3(.18f,.36f,12.25f));
            ColliderAt(limitedFence,new Vector3(.04f,.95f,0),new Vector3(.20f,1.9f,12.2f));

            ColliderAt(baseRoom,new Vector3(RestaurantLayout.MinX-.09f,1f,0),new Vector3(.18f,2f,12.3f));
            ColliderAt(baseRoom,new Vector3(2.5f,1f,RestaurantLayout.MaxZ+.11f),new Vector3(20.9f,2f,.2f));
            ColliderAt(baseRoom,new Vector3(2.5f,1f,RestaurantLayout.MinZ-.11f),new Vector3(20.9f,2f,.2f));

            annex=Art.Group("Unlockable garden dining room",Root,Vector3.zero);
            BuildFloor(annex,RestaurantLayout.OriginalMaxX,RestaurantLayout.ExpandedMaxX);
            BuildWall(annex,10.3f,6.1f,5.15f,2.85f,0);
            Art.Block("Garden corner sill","Blush",annex,new Vector3(12.82f,.18f,0),new Vector3(.18f,.36f,12.25f));
            Art.Block("Annex front sill","Blush",annex,new Vector3(10.32f,.18f,-6.12f),new Vector3(5.15f,.36f,.19f));
            ColliderAt(annex,new Vector3(12.91f,1f,0),new Vector3(.19f,2f,12.3f));
            BackWindow(annex, new Vector3(10.28f,1.82f,5.94f), 2.5f, 1.85f);
            Props.Lantern(Art,annex,new Vector3(11.9f,2.3f,4.9f));
            Props.Plant(Art,annex,new Vector3(11.95f,0,-4.8f),1.06f,true);
        }

        private void BuildFloor(Transform parent,float minX,float maxX)
        {
            float width=maxX-minX, center=(minX+maxX)*.5f, depth=RestaurantLayout.MaxZ-RestaurantLayout.MinZ;
            float zCenter=(RestaurantLayout.MaxZ+RestaurantLayout.MinZ)*.5f;
            Art.Shape("Rounded foundation","RoundBox","Berry",parent,new Vector3(center,-.25f,zCenter),new Vector3(width+.09f,.4f,depth+.11f));
            Art.Shape("Ivory platform trim","RoundBox","Cream",parent,new Vector3(center,-.108f,zCenter),new Vector3(width+.04f,.14f,depth+.04f));
            Art.Shape("Wood underlay","Cube","Wood",parent,new Vector3(center,-.04f,zCenter),new Vector3(width,.075f,depth));
            Transform planks=Art.Group("Warm offset plank flooring",parent,Vector3.zero);
            string[] wood={"WoodLight","WoodWarm","WoodHoney","WoodSoft","WoodRose","WoodWarm"};
            int rowCount=Mathf.CeilToInt(depth/.54f);
            float rowDepth=depth/rowCount;
            for(int row=0;row<rowCount;row++)
            {
                float z=RestaurantLayout.MinZ+(row+.5f)*rowDepth;
                float x=minX;
                int col=0;
                while(x<maxX-.01f)
                {
                    float nominal=col==0 ? 1.25f+(row%3)*.52f : 2.30f+.26f*((col+row)%3);
                    float length=Mathf.Min(nominal,maxX-x);
                    Art.Shape("Oak plank","Cube",wood[(row*5+col*3)%wood.Length],planks,
                        new Vector3(x+length*.5f,-.014f,z),new Vector3(length-.013f,.028f,rowDepth-.013f));
                    x+=length;
                    col++;
                }
            }
            ColliderAt(parent,new Vector3(center,-.10f,zCenter),new Vector3(width,.2f,depth));
        }

        private void BuildWall(Transform parent,float x,float z,float width,float height,float yaw)
        {
            Transform wall=Art.Group("Cream and rose wainscot",parent,new Vector3(x,0,z));
            wall.localRotation=Quaternion.Euler(0,yaw,0);
            Art.Block("Plaster wall","Wall",wall,new Vector3(0,height*.5f,0),new Vector3(width,height,.26f));
            Art.Block("Strawberry wainscot","Blush",wall,new Vector3(0,.45f,-.14f),new Vector3(width,.9f,.08f));
            Art.Block("Wood chair rail","WoodHoney",wall,new Vector3(0,.94f,-.18f),new Vector3(width,.095f,.12f));
            Art.Block("Wood cap molding","Wood",wall,new Vector3(0,height+.04f,0),new Vector3(width+.08f,.16f,.34f));
            Art.Block("Base molding","Cream",wall,new Vector3(0,.09f,-.18f),new Vector3(width,.15f,.11f));
            for(float p=-width*.5f+.4f;p<width*.5f-.1f;p+=.62f)
                Art.Block("Wainscot detail","Rose",wall,new Vector3(p,.40f,-.205f),new Vector3(.035f,.69f,.025f));
        }

        private void BackWindow(Transform parent,Vector3 at,float width,float height)
        {
            Transform window=Art.Group("Cherry garden arched window",parent,at);
            Art.Shape("Rose window frame","ArchFill","Rose",window,Vector3.zero,new Vector3(width,height,.12f));
            Art.Shape("Morning glass","ArchFill","Window",window,new Vector3(0,0,-.083f),new Vector3(width-.17f,height-.15f,.07f));
            Art.Block("Center window mullion","Cream",window,new Vector3(0,-.01f,-.13f),new Vector3(.10f,height-.22f,.07f));
            Art.Block("Horizontal window mullion","Cream",window,new Vector3(0,-.15f,-.13f),new Vector3(width-.24f,.10f,.07f));
            Art.Block("Window sill","WoodLight",window,new Vector3(0,-height*.48f,-.16f),new Vector3(width+.22f,.12f,.33f));
            Art.Block("Glass reflection","Paper",window,new Vector3(-width*.26f,height*.16f,-.121f),new Vector3(.07f,height*.36f,.015f));
        }

        private void BuildWindows(Transform parent)
        {
            BackWindow(parent,new Vector3(4.75f,1.93f,5.95f),2.71f,1.95f);
            BackWindow(parent,new Vector3(7.02f,1.92f,5.95f),1.25f,1.91f);
            Transform menu=Art.Group("Kitchen menu board",parent,new Vector3(-.08f,2.12f,5.92f));
            Art.Block("Menu board frame","Wood",menu,Vector3.zero,new Vector3(2.48f,1.33f,.18f));
            Art.Block("Hand-lettered chalkboard","Ink",menu,new Vector3(0,0,-.105f),new Vector3(2.3f,1.16f,.045f));
            Art.Text("Menu title",menu,new Vector3(0,.27f,-.147f),"PIZZA  •  10",.102f,ArtPalette.ColorOf("Cream"));
            Art.Text("Menu subtitle",menu,new Vector3(0,-.07f,-.147f),"Freshly baked with love",.052f,ArtPalette.ColorOf("PetalLight"));
            Transform motif=Props.Flower(Art,menu,new Vector3(.0f,-.38f,-.158f),.24f);
            motif.localRotation=Quaternion.identity;
            Transform sign=Art.Group("Illuminated cafe brand",parent,new Vector3(2.43f,2.68f,5.85f));
            Art.Block("Brand lightbox","Berry",sign,Vector3.zero,new Vector3(2.1f,.88f,.15f));
            Art.Block("Warm face of lightbox","LightGlow",sign,new Vector3(0,0,-.092f),new Vector3(1.97f,.76f,.05f));
            Art.Text("Sakura Slice sign",sign,new Vector3(0,0,-.136f),"SAKURA\nSLICE",.102f,ArtPalette.ColorOf("Berry"));
            Props.Lantern(Art,parent,new Vector3(3.12f,2.38f,4.88f),true);
            Props.Lantern(Art,parent,new Vector3(6.68f,2.38f,4.77f),true);
            Transform awning=Art.Group("Kitchen tiled backsplash",parent,new Vector3(-5.85f,1.4f,5.91f));
            for(int i=0;i<8;i++)
                for(int j=0;j<4;j++)
                    Art.Block("Glazed tile",(i+j)%2==0?"Cream":"Paper",awning,new Vector3((i-3.5f)*.43f,(j-1.5f)*.33f,0),
                        new Vector3(.411f,.312f,.035f));
        }

        private void BuildFront(Transform parent)
        {
            Art.Block("Left front threshold","Blush",parent,new Vector3(-3.43f,.16f,-6.10f),new Vector3(8.75f,.31f,.19f));
            Art.Block("Right front threshold","Blush",parent,new Vector3(5.8f,.16f,-6.10f),new Vector3(4.15f,.31f,.19f));
            Transform doorway=Art.Group("Sliding shoji cafe entrance",parent,new Vector3(2.17f,0,-6.05f));
            foreach(float side in new[]{-1f,1f})
            {
                Art.Block("Entry post","Wood",doorway,new Vector3(side*1.05f,1.30f,0),new Vector3(.18f,2.61f,.28f));
                Art.Block("Pink post footing","Rose",doorway,new Vector3(side*1.05f,.20f,0),new Vector3(.28f,.38f,.32f));
            }
            Art.Block("Entry lintel","Wood",doorway,new Vector3(0,2.59f,0),new Vector3(2.30f,.21f,.31f));
            Art.Block("Entry name awning","Rose",doorway,new Vector3(0,2.76f,0),new Vector3(2.33f,.30f,.41f));
            Art.Text("Welcome lettering",doorway,new Vector3(0,2.76f,-.23f),"WELCOME",.073f,ArtPalette.ColorOf("Cream"));
            leftDoor=Door(doorway,-.48f);
            rightDoor=Door(doorway,.48f);
            for(int i=0;i<4;i++)
                for(int j=0;j<3;j++)
                    Art.Shape("Entry woven rug tile","Cube",(i+j)%2==0?"Rose":"Cream",doorway,
                        new Vector3((i-1.5f)*.45f,.017f,.54f+j*.26f),new Vector3(.447f,.025f,.257f));
            Props.Plant(Art,parent,new Vector3(1.00f,0,-5.87f),.62f,true);
            Props.Plant(Art,parent,new Vector3(4.10f,0,-5.85f),.62f,true);
        }

        private Transform Door(Transform parent,float x)
        {
            Transform door=Art.Group("Animated sliding panel",parent,new Vector3(x,0,.02f));
            Art.Block("Shoji panel frame","WoodHoney",door,new Vector3(0,1.05f,0),new Vector3(.90f,2.10f,.11f));
            Art.Block("Frosted panel","Window",door,new Vector3(0,1.06f,-.067f),new Vector3(.78f,1.94f,.04f));
            Art.Block("Panel lower wood","Blush",door,new Vector3(0,.33f,-.100f),new Vector3(.79f,.53f,.045f));
            Art.Block("Panel crossbar","Wood",door,new Vector3(0,1.21f,-.112f),new Vector3(.8f,.055f,.04f));
            Art.Block("Panel vertical bar","Wood",door,new Vector3(0,1.53f,-.112f),new Vector3(.055f,.74f,.04f));
            return door;
        }

        private void BuildKitchenShelf(Transform parent)
        {
            FloorObstacle data=RestaurantLayout.PrepShelf;
            Transform shelf=Art.Group("Ingredient and plate station",parent,ArtPalette.World(data.Center));
            Art.Block("Prep cabinet","Mint",shelf,new Vector3(0,.55f,0),new Vector3(data.Width,1.10f,data.Depth));
            Art.Block("Prep worktop","Cream",shelf,new Vector3(0,1.16f,0),new Vector3(data.Width+.10f,.14f,data.Depth+.10f));
            ColliderAt(shelf,Vector3.up*.55f,new Vector3(data.Width,1.1f,data.Depth));
            for(int i=0;i<4;i++)
            {
                float x=-1.4f+i*.93f;
                Art.Block("Cupboard door","Garden",shelf,new Vector3(x,.56f,-.45f),new Vector3(.77f,.77f,.065f));
                Art.Ball("Wood drawer knob","Gold",shelf,new Vector3(x,.56f,-.506f),Vector3.one*.11f);
            }
            for(int i=0;i<4;i++)
                Art.Disc("Stacked china","Paper",shelf,new Vector3(-1.38f,1.27f+i*.065f,0),new Vector3(.55f,.085f,.55f));
            Art.Shape("Flour jar","FlowerPot","Cream",shelf,new Vector3(-.64f,1.46f,0),new Vector3(.45f,.48f,.45f));
            Art.Disc("Flour jar lid","Wood",shelf,new Vector3(-.64f,1.72f,0),new Vector3(.48f,.095f,.48f));
            Art.Block("Tomato prep board","WoodLight",shelf,new Vector3(.2f,1.25f,0),new Vector3(.79f,.055f,.57f));
            for(int i=0;i<3;i++)
            {
                Art.Ball("Heirloom tomato","Tomato",shelf,new Vector3(-.02f+i*.21f,1.39f,0),Vector3.one*.23f);
                Art.Ball("Tomato stem","Leaf",shelf,new Vector3(-.02f+i*.21f,1.51f,0),new Vector3(.11f,.04f,.11f));
            }
            Props.Plant(Art,shelf,new Vector3(1.24f,1.24f,0),.59f);
            FloorObstacle sideData=RestaurantLayout.SideShelf;
            Transform side=Art.Group("Left display shelf",parent,ArtPalette.World(sideData.Center));
            Art.Block("Rounded display cabinet","Rose",side,new Vector3(0,.62f,0),new Vector3(sideData.Width,1.23f,sideData.Depth));
            Art.Block("Cream shelf top","Cream",side,new Vector3(0,1.28f,0),new Vector3(.87f,.13f,1.66f));
            ColliderAt(side,Vector3.up*.62f,new Vector3(sideData.Width,1.24f,sideData.Depth));
            Props.Plant(Art,side,new Vector3(0,1.37f,.36f),.54f,true);
            for(int i=0;i<3;i++) Art.Disc("Ceramic dish","White",side,new Vector3(0,1.4f+i*.06f,-.42f),new Vector3(.51f,.07f,.51f));
        }

        private void BuildDecorations()
        {
            Transform initial=Art.Group("Always available blossoms",Root,Vector3.zero);
            Props.Plant(Art,initial,new Vector3(-7.04f,0,4.9f),.87f,true);
            Props.Plant(Art,initial,new Vector3(7.08f,0,4.99f),.99f,true);
            Props.Plant(Art,initial,new Vector3(6.89f,0,-4.76f),.94f,true);
            decorOne=Art.Group("Sakura decorations tier I",Root,Vector3.zero);
            for(int i=0;i<5;i++)
                Props.Lantern(Art,decorOne,new Vector3(-6.9f+i*1.38f,2.3f,5.06f),true);
            Props.Plant(Art,decorOne,new Vector3(-7.03f,0,-4.84f),1.02f,true);
            Props.Plant(Art,decorOne,new Vector3(1.32f,0,4.3f),.67f,true);
            decorTwo=Art.Group("Sakura decorations tier II",Root,Vector3.zero);
            for(int i=0;i<7;i++)
            {
                Transform floral=Props.Flower(Art,decorTwo,new Vector3(-5.1f+i*1.72f,2.98f,5.85f),.42f,
                    i%2==0?"Petal":"PetalLight");
                floral.localEulerAngles=new Vector3(0,0,(i%2==0?8:-8));
            }
            Props.Lantern(Art,decorTwo,new Vector3(6.59f,2.42f,-3.89f));
            Props.Lantern(Art,decorTwo,new Vector3(-6.6f,2.45f,-3.9f));
        }

        public void Sync(RestaurantSimulation sim)
        {
            bool expanded=sim.Upgrades.Has(UpgradeId.Expansion);
            annex.gameObject.SetActive(expanded);
            limitedFence.gameObject.SetActive(!expanded);
            gardenPreview.gameObject.SetActive(!expanded);
            Ovens[1].Root.gameObject.SetActive(sim.Production.Ovens[1].Enabled);
            OvenPads[1].gameObject.SetActive(sim.Production.Ovens[1].Enabled);
            Counters[1].Root.gameObject.SetActive(sim.Orders.TakeawayOpen);
            CounterPads[1].gameObject.SetActive(sim.Orders.TakeawayOpen);
            for(int i=0;i<Tables.Length;i++)
                Tables[i].Root.gameObject.SetActive(sim.Orders.Tables[i].Phase!=TablePhase.Disabled);
            decorOne.gameObject.SetActive(sim.Upgrades.Level(UpgradeId.Decor)>=1);
            decorTwo.gameObject.SetActive(sim.Upgrades.Level(UpgradeId.Decor)>=2);
        }

        public void PulseDoor(float now) { doorUntil=now+1.6f; }

        public void Tick(RestaurantSimulation sim,float dt)
        {
            float desired=Time.time<doorUntil?1:0;
            doorOpen=Mathf.Lerp(doorOpen,desired,1-Mathf.Exp(-dt*8));
            leftDoor.localPosition=new Vector3(-.48f-.84f*doorOpen,0,.02f);
            rightDoor.localPosition=new Vector3(.48f+.84f*doorOpen,0,.02f);
            for(int i=0;i<Ovens.Length;i++)
            {
                Ovens[i].Refresh(sim.Production.Ovens[i],Time.time);
                if(sim.Production.Ovens[i].Enabled)
                    OvenMeters[i].Set(sim.Production.Progress(i),sim.Production.Ovens[i].Ready,sim.Rules.ovenQueue);
                Counters[i].Refresh(sim.Orders.Stock(i));
            }
            for(int i=0;i<Tables.Length;i++)
            {
                TableSlot table=sim.Orders.Tables[i];
                bool eating=false;
                if(table.Phase==TablePhase.Occupied)
                    foreach(CustomerOrder c in sim.Orders.Customers)
                        if(c.Id==table.CustomerId && c.Phase==CustomerPhase.Eating){eating=true;break;}
                Tables[i].Refresh(table,eating);
                CleanPads[i].gameObject.SetActive(table.Phase==TablePhase.Dirty||table.Phase==TablePhase.Cleaning);
                CleanPads[i].SetBaseProgress(table.CleanProgress);
            }
        }
    }
}
