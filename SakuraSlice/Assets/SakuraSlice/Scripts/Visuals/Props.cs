using UnityEngine;

namespace SakuraSlice
{
    public static class Props
    {
        public static Transform Flower(ArtPalette a, Transform parent, Vector3 at, float size, string color = "Petal")
        {
            Transform f = a.Group("Five-petal sakura", parent, at);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 72f;
                float rad = angle * Mathf.Deg2Rad;
                a.Shape("Petal " + i, "Petal", color, f,
                    new Vector3(Mathf.Sin(rad) * size * .26f, Mathf.Cos(rad) * size * .26f, 0),
                    new Vector3(size * .44f, size * .68f, size * .48f), new Vector3(0, 0, -angle));
            }
            a.Ball("Pollen", "Gold", f, Vector3.forward * -.045f, Vector3.one * size * .25f);
            return f;
        }

        public static Transform Pizza(ArtPalette a, Transform parent, Vector3 at, float diameter = .76f)
        {
            Transform p = a.Group("Pepperoni and basil pizza", parent, at);
            a.Shape("Hand-shaped crust", "PizzaCrust", "Crust", p, Vector3.zero,
                new Vector3(diameter, .15f, diameter));
            a.Disc("Tomato sauce", "Tomato", p, new Vector3(0, .025f, 0),
                new Vector3(diameter * .83f, .04f, diameter * .83f));
            a.Disc("Melted cheese", "Cheese", p, new Vector3(0, .043f, 0),
                new Vector3(diameter * .77f, .045f, diameter * .77f));
            for (int i = 0; i < 6; i++)
            {
                float t = (i * 60f + 12f) * Mathf.Deg2Rad;
                Vector3 v = new Vector3(Mathf.Cos(t) * diameter * .25f, .072f, Mathf.Sin(t) * diameter * .25f);
                a.Disc("Pepperoni", "Pepperoni", p, v, new Vector3(diameter * .15f, .022f, diameter * .15f));
                if (i % 2 == 0)
                    a.Shape("Fresh basil", "Leaf", "DarkLeaf", p,
                        new Vector3(v.x * .54f, .082f, v.z * .54f),
                        new Vector3(.07f, .13f, .055f), new Vector3(90, i * 45, 0));
            }
            a.Disc("Central salami", "Pepperoni", p, new Vector3(.04f, .071f, -.025f),
                new Vector3(diameter * .15f, .02f, diameter * .15f));
            return p;
        }

        public static Transform Plant(ArtPalette a, Transform parent, Vector3 at, float height, bool bloom = false)
        {
            Transform p = a.Group(bloom ? "Flowering planter" : "Basil and fern pot", parent, at);
            a.Shape("Ceramic pot", "FlowerPot", bloom ? "Rose" : "Cream", p,
                Vector3.up * height * .19f, new Vector3(height * .42f, height * .38f, height * .42f));
            a.Disc("Soil", "Wood", p, Vector3.up * height * .34f, new Vector3(height * .33f, .05f, height * .33f));
            for (int i = 0; i < 7; i++)
            {
                float angle = 51.4f * i;
                Transform stem = a.Group("Leaf branch", p, new Vector3(0, height * .53f, 0));
                stem.localRotation = Quaternion.Euler(0, angle, -27 - 11 * (i % 3));
                a.Shape("Foliage", "Leaf", i % 3 == 0 ? "Mint" : i % 2 == 0 ? "DarkLeaf" : "Leaf", stem,
                    new Vector3(0, height * .19f, 0), new Vector3(height * .25f, height * .56f, height * .24f));
                if (bloom && i % 2 == 0)
                {
                    Transform flower = Flower(a, stem, new Vector3(0, height * .44f, 0), height * .28f, i % 4 == 0 ? "PetalLight" : "Petal");
                    flower.localEulerAngles = new Vector3(25, 0, 10);
                }
            }
            return p;
        }

        public static void Chair(ArtPalette a, Transform parent, Vector3 p, float yaw, string cushion)
        {
            Transform root = a.Group("Rounded dining chair", parent, p);
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            foreach (float x in new[] { -.23f, .23f })
                foreach (float z in new[] { -.22f, .22f })
                    a.Block("Tapered wood leg", "Wood", root, new Vector3(x, .23f, z), new Vector3(.105f, .47f, .11f));
            a.Disc("Chair seat", "WoodLight", root, new Vector3(0, .48f, 0), new Vector3(.74f, .15f, .73f));
            a.Disc("Seat cushion", cushion, root, new Vector3(0, .56f, 0), new Vector3(.68f, .13f, .65f));
            a.Block("Back post left", "Wood", root, new Vector3(-.24f, .77f, -.27f), new Vector3(.10f, .64f, .1f));
            a.Block("Back post right", "Wood", root, new Vector3(.24f, .77f, -.27f), new Vector3(.10f, .64f, .1f));
            a.Block("Curved heart back", cushion, root, new Vector3(0, .99f, -.29f), new Vector3(.68f, .43f, .12f));
            a.Ball("Chair back button", "Cream", root, new Vector3(0, .99f, -.365f), new Vector3(.13f, .13f, .04f));
        }

        public static TableVisual Table(ArtPalette a, Transform parent, int index)
        {
            Transform root = a.Group("Sakura dining " + (index + 1), parent, ArtPalette.World(RestaurantLayout.TableCenters[index]));
            string cushion = index % 2 == 0 ? "Blush" : "Mint";
            a.Contact(root, new Vector3(0, .012f, 0), 2.25f, 2.1f);
            a.Disc("Pedestal base", "Wood", root, new Vector3(0, .12f, 0), new Vector3(.72f, .22f, .72f));
            a.Disc("Pedestal", "WoodHoney", root, new Vector3(0, .47f, 0), new Vector3(.34f, .77f, .34f));
            a.Block("Tabletop edge", "WoodLight", root, new Vector3(0, .88f, 0), new Vector3(1.72f, .18f, 1.5f));
            a.Block("Ivory tabletop", "Cream", root, new Vector3(0, .99f, 0), new Vector3(1.66f, .13f, 1.43f));
            a.Block("Sakura linen runner", cushion, root, new Vector3(0, 1.062f, 0), new Vector3(.50f, .024f, 1.36f));
            for (int i = -1; i <= 1; i++)
                a.Ball("Embroidered dot", "White", root, new Vector3(.18f, 1.08f, i * .22f), Vector3.one * .032f);
            Chair(a, root, new Vector3(0, 0, -1.27f), 0, cushion);
            Chair(a, root, new Vector3(0, 0, 1.16f), 180, cushion);
            Plant(a, root, new Vector3(-.48f, 1.08f, .43f), .42f, true);
            a.Disc("Clean porcelain saucer", "White", root, new Vector3(.38f, 1.079f, -.34f), new Vector3(.44f, .045f, .44f));
            Transform dinner = Pizza(a, root, new Vector3(0, 1.14f, -.22f), .66f);
            dinner.gameObject.SetActive(false);
            Transform dirt = a.Group("Used dishes", root, Vector3.zero);
            a.Disc("Used plate", "White", dirt, new Vector3(0, 1.08f, -.26f), new Vector3(.64f, .055f, .64f));
            a.Disc("Sauce stain", "Dirt", dirt, new Vector3(.03f, 1.113f, -.22f), new Vector3(.24f, .012f, .16f));
            a.Block("Crumpled napkin", "Paper", dirt, new Vector3(.38f, 1.13f, .09f), new Vector3(.23f, .10f, .20f));
            for (int i = 0; i < 5; i++)
            {
                float angle = i * .85f;
                a.Ball("Pizza crumb", "Crust", dirt, new Vector3(.25f * Mathf.Cos(angle), 1.12f, -.26f + .24f * Mathf.Sin(angle)), Vector3.one * .052f);
            }
            dirt.gameObject.SetActive(false);
            return new TableVisual(root, dinner, dirt);
        }

        public static OvenVisual Oven(ArtPalette a, Transform parent, int index, int queueCapacity)
        {
            Transform root = a.Group("Rose-gold pizza oven " + (index + 1), parent, ArtPalette.World(RestaurantLayout.OvenCenters[index]));
            a.Contact(root, new Vector3(0, .012f, 0), 2.55f, 1.9f);
            a.Block("Cream foot", "Cream", root, new Vector3(0, .13f, 0), new Vector3(2.1f, .26f, 1.51f));
            a.Block("Terracotta oven cabinet", "OvenBrick", root, new Vector3(0, .82f, 0), new Vector3(2.08f, 1.55f, 1.51f));
            a.Shape("Domed upper shell", "ArchFill", "Rose", root, new Vector3(0, 1.64f, 0),
                new Vector3(2.08f, 1.37f, 1.51f));
            a.Shape("Shadow of baking chamber", "ArchFill", "OvenDark", root, new Vector3(0, 1.26f, -.779f),
                new Vector3(1.54f, 1.43f, .08f));
            a.Shape("Cream arched frame", "ArchRim", "Cream", root, new Vector3(0, 1.27f, -.835f),
                new Vector3(1.8f, 1.66f, .14f));
            a.Shape("Glowing firebrick interior", "ArchFill", "OvenDark", root, new Vector3(0, 1.20f, -.89f),
                new Vector3(1.20f, 1.06f, .034f));
            a.Block("Warm baking deck", "Glowing", root, new Vector3(0, .79f, -.88f), new Vector3(1.14f, .13f, .18f));
            Transform fire = a.Group("Animated oven fire", root, new Vector3(.29f, .93f, -.925f));
            a.Shape("Outer flame", "Petal", "Glowing", fire, new Vector3(.10f, .18f, 0), new Vector3(.25f, .52f, .18f), new Vector3(0, 0, 13));
            a.Shape("Golden flame", "Petal", "LightGlow", fire, new Vector3(-.10f, .12f, -.02f), new Vector3(.17f, .37f, .15f));
            a.Block("Baking tray lip", "Wood", root, new Vector3(0, .63f, -.84f), new Vector3(1.62f, .10f, .4f));
            a.Block("Oven nameplate", "Cream", root, new Vector3(0, .32f, -.785f), new Vector3(.94f, .25f, .08f));
            a.Text("Oven name", root, new Vector3(0, .32f, -.842f), index == 0 ? "SAKURA" : "MOMO", .037f, ArtPalette.ColorOf("Ink"));
            a.Disc("Chimney", "OvenBrick", root, new Vector3(.63f, 2.31f, .17f), new Vector3(.43f, .49f, .43f));
            a.Disc("Chimney cap", "Cream", root, new Vector3(.63f, 2.59f, .17f), new Vector3(.57f, .10f, .57f));
            a.Disc("Chimney dark opening", "OvenDark", root, new Vector3(.63f, 2.65f, .17f), new Vector3(.31f, .03f, .31f));
            Transform platform = a.Group("Baked pizza rack", root, new Vector3(-.51f, 2.30f, -.17f));
            a.Disc("Copper plate", "Gold", platform, Vector3.zero, new Vector3(.81f, .065f, .78f));
            Transform[] pizzas = new Transform[queueCapacity];
            for (int i = 0; i < pizzas.Length; i++)
                pizzas[i] = Pizza(a, platform, new Vector3(0, .11f + i * .135f, 0), .72f);
            Transform meter = a.Group("Oven timer anchor", root, new Vector3(0, 3.13f, -.13f));
            return new OvenVisual(root, pizzas, fire, meter, root.TransformPoint(new Vector3(.63f, 2.72f, .17f)));
        }

        public static CounterVisual Counter(ArtPalette a, Transform parent, int index, int capacity)
        {
            Transform root = a.Group(index == 0 ? "Strawberry serving counter" : "Takeaway counter", parent,
                ArtPalette.World(RestaurantLayout.CounterCenters[index]));
            float width = index == 0 ? 3.25f : 2.15f;
            a.Contact(root, new Vector3(0, .011f, 0), width + .4f, 1.45f);
            a.Block("Rose cabinetry", index == 0 ? "Rose" : "Mint", root, new Vector3(0, .57f, 0), new Vector3(width, 1.14f, 1.06f));
            a.Block("Wood baseboard", "Wood", root, new Vector3(0, .11f, 0), new Vector3(width, .18f, 1.09f));
            int panels = index == 0 ? 4 : 3;
            for (int i = 0; i < panels; i++)
            {
                float x = -width*.5f + (i+.5f)*width/panels;
                a.Block("Inset scalloped panel", index == 0 ? "Blush" : "Cream", root,
                    new Vector3(x, .58f, -.545f), new Vector3(width/panels-.12f, .69f, .065f));
                a.Disc("Brass knob", "Gold", root, new Vector3(x, .72f, -.59f), new Vector3(.10f, .07f, .10f));
            }
            a.Block("Polished counter edging", "Gold", root, new Vector3(0, 1.15f, 0), new Vector3(width+.12f, .09f, 1.19f));
            a.Block("Cream ceramic countertop", "Cream", root, new Vector3(0, 1.23f, 0), new Vector3(width+.16f, .14f, 1.22f));
            a.Block("Service emblem", "Berry", root, new Vector3(0, .95f, -.603f), new Vector3(index==0?1.62f:1.26f, .25f, .045f));
            a.Text("Service lettering", root, new Vector3(0,.95f,-.637f), index==0?"FRESH PIZZA":"TO GO", .049f, ArtPalette.ColorOf("Paper"));
            Transform[] pizzas = new Transform[capacity];
            Transform stock = a.Group("Prepared orders", root, new Vector3(index==0?-.91f:-.46f, 1.37f, -.05f));
            a.Block("Pizza board", "WoodLight", stock, Vector3.zero, new Vector3(index==0?1.35f:.88f,.07f,.92f));
            for (int i = 0; i < capacity; i++)
            {
                int column = index==0? i%2 : 0;
                int layer = index==0? i/2 : i;
                pizzas[i] = Pizza(a, stock, new Vector3((column-.35f)*.55f,.11f+layer*.13f,0), .59f);
            }
            if (index == 0)
            {
                Transform till = a.Group("Cash register", root, new Vector3(1.00f, 1.35f, .12f));
                a.Block("Register body", "Berry", till, new Vector3(0,.16f,0), new Vector3(.77f,.32f,.71f));
                a.Block("Angled screen housing", "Rose", till, new Vector3(0,.43f,-.13f), new Vector3(.63f,.39f,.24f));
                a.Block("Mint register screen", "Mint", till, new Vector3(0,.43f,-.267f), new Vector3(.48f,.24f,.045f));
                a.Text("Register screen", till, new Vector3(0,.43f,-.30f), "10", .054f, ArtPalette.ColorOf("Ink"));
                for (int i=0;i<4;i++)
                    a.Block("Register key", "Cream", till, new Vector3(-.21f+i*.14f,.33f,.17f), new Vector3(.1f,.055f,.1f));
            }
            else
            {
                for (int i=0;i<2;i++)
                {
                    a.Block("Takeaway pizza box", "Paper", root, new Vector3(.6f,1.39f+i*.08f,.15f), new Vector3(.58f,.075f,.58f));
                    a.Block("Strawberry label", "Blush", root, new Vector3(.6f,1.431f+i*.08f,.15f), new Vector3(.16f,.01f,.20f));
                }
            }
            return new CounterVisual(root, pizzas);
        }

        public static void Lantern(ArtPalette a, Transform parent, Vector3 at, bool small = false)
        {
            float s = small ? .65f : 1;
            Transform root = a.Group("Paper lantern", parent, at);
            root.localScale = Vector3.one * s;
            a.Block("Lantern cord", "Wood", root, new Vector3(0,.54f,0), new Vector3(.04f,.61f,.04f));
            a.Ball("Glowing paper", "LightGlow", root, Vector3.zero, new Vector3(.46f,.62f,.46f));
            for (int i=0;i<4;i++)
                a.Shape("Paper rib", "Donut", "Gold", root, new Vector3(0,-.18f+i*.12f,0),
                    new Vector3(.43f,.05f,.43f));
            a.Disc("Lantern brim", "Berry", root,new Vector3(0,.31f,0),new Vector3(.29f,.07f,.29f));
            a.Disc("Lantern bottom", "Rose", root,new Vector3(0,-.31f,0),new Vector3(.23f,.065f,.23f));
        }

        public static void SakuraTree(ArtPalette a, Transform parent, Vector3 at, float scale, int seed)
        {
            Transform root = a.Group("Blossoming ornamental cherry tree", parent, at);
            root.localScale = Vector3.one * scale;
            a.Contact(root, new Vector3(0,.02f,0), 3.2f, 2.7f);
            a.Shape("Curved trunk", "BevelDisc", "Wood", root, new Vector3(0,1.08f,0),
                new Vector3(.39f,2.2f,.36f),new Vector3(0,0,-7));
            System.Random random = new System.Random(seed);
            for (int branch=0;branch<5;branch++)
            {
                float angle=branch*72*Mathf.Deg2Rad;
                Vector3 end=new Vector3(Mathf.Cos(angle)*.96f,2.65f+.23f*(branch%2),Mathf.Sin(angle)*.95f);
                Vector3 start=new Vector3(0,1.35f,0);
                Transform b=a.Shape("Cherry branch","BevelDisc","Wood",root,(start+end)*.5f,
                    new Vector3(.16f,(end-start).magnitude,.16f));
                b.localRotation=Quaternion.FromToRotation(Vector3.up,end-start);
                for(int j=0;j<5;j++)
                {
                    float x=(float)(random.NextDouble()-.5)*.95f, z=(float)(random.NextDouble()-.5)*.95f;
                    a.Ball("Blossom canopy",j%3==0?"PetalLight":j%2==0?"Blush":"Petal",root,
                        end+new Vector3(x,(float)random.NextDouble()*.42f,z),
                        new Vector3(.95f+(float)random.NextDouble()*.4f,.69f,.95f));
                }
            }
            a.Ball("Crown of blossoms","PetalLight",root,new Vector3(0,3.15f,0),new Vector3(1.75f,.97f,1.52f));
        }
    }

    public sealed class TableVisual
    {
        public readonly Transform Root;
        private readonly Transform food, dirty;
        private TablePhase last = (TablePhase)(-1);
        public TableVisual(Transform root, Transform food, Transform dirty)
        {
            Root = root;
            this.food = food;
            this.dirty = dirty;
        }
        public void Refresh(TableSlot slot, bool eating)
        {
            if (slot.Phase != last)
            {
                Root.gameObject.SetActive(slot.Phase != TablePhase.Disabled);
                dirty.gameObject.SetActive(slot.Phase == TablePhase.Dirty || slot.Phase == TablePhase.Cleaning);
                last = slot.Phase;
            }
            food.gameObject.SetActive(eating);
        }
    }

    public sealed class OvenVisual
    {
        public readonly Transform Root, Fire, MeterAnchor;
        public readonly Vector3 SteamOrigin;
        private readonly Transform[] ready;
        private int last = -1;
        public OvenVisual(Transform root, Transform[] ready, Transform fire, Transform meter, Vector3 steamOrigin)
        { Root = root; this.ready = ready; Fire = fire; MeterAnchor = meter; SteamOrigin = steamOrigin; }
        public void Refresh(OvenState state, float time)
        {
            if (Root.gameObject.activeSelf != state.Enabled) Root.gameObject.SetActive(state.Enabled);
            if (!state.Enabled) return;
            if (last != state.Ready)
            {
                for (int i=0;i<ready.Length;i++) ready[i].gameObject.SetActive(i < state.Ready);
                last = state.Ready;
            }
            Fire.localScale = new Vector3(1f + .04f*Mathf.Sin(time*7f), .91f+.15f*Mathf.Sin(time*5.1f), 1f);
        }
    }

    public sealed class CounterVisual
    {
        public readonly Transform Root;
        private readonly Transform[] stock;
        private int last = -1;
        public CounterVisual(Transform root, Transform[] stock) { Root = root; this.stock = stock; }
        public void Refresh(int count)
        {
            if (count == last) return;
            for(int i=0;i<stock.Length;i++) stock[i].gameObject.SetActive(i<count);
            last=count;
        }
    }
}
