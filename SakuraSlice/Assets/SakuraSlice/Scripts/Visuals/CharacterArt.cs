using UnityEngine;

namespace SakuraSlice
{
    public sealed class CharacterDesign
    {
        public string Name, Hair, HairShade, Skin, Shirt, Apron, Pants, Shoe;
        public int Style;
        public bool IsChef, Staff;

        public static CharacterDesign Player()
        {
            return new CharacterDesign { Name="Hana", Hair="PinkHair", HairShade="PinkShadow", Skin="Skin",
                Shirt="White", Apron="Apron", Pants="Plum", Shoe="Shoe", Style=0, IsChef=true, Staff=true };
        }

        public static CharacterDesign Customer(int index)
        {
            string[] names={"Mei","Sora","Niko","Rin","Haru","Emi","Kiko","Jun"};
            string[] hair={"HairChestnut","HairNavy","HairHoney","HairLilac","HairTeal","HairCocoa","PinkShadow","HairChestnut"};
            string[] skin={"Skin","Skin2","Skin","Skin","Skin3","Skin2","Skin2","Skin3"};
            string[] shirts={"Mint","Lavender","Gold","Blush","Sky","Rose","Cream","Peach"};
            string[] pants={"Slate","Plum","HairChestnut","Slate","Plum","Slate","Mint","HairCocoa"};
            int i=Mathf.Abs(index)%names.Length;
            return new CharacterDesign {Name=names[i],Hair=hair[i],HairShade=hair[i],Skin=skin[i],
                Shirt=shirts[i],Pants=pants[i],Shoe=i%2==0?"Cream":"Rose",Style=i+1};
        }

        public static CharacterDesign Employee(UpgradeId role)
        {
            switch(role)
            {
                case UpgradeId.Chef:
                    return new CharacterDesign{Name="Momo",Hair="HairChestnut",HairShade="HairCocoa",Skin="Skin2",
                        Shirt="Cream",Apron="Mint",Pants="Slate",Shoe="Mint",Style=2,IsChef=true,Staff=true};
                case UpgradeId.Cashier:
                    return new CharacterDesign{Name="Ren",Hair="HairNavy",HairShade="Slate",Skin="Skin3",
                        Shirt="White",Apron="Gold",Pants="Slate",Shoe="Cream",Style=3,Staff=true};
                case UpgradeId.Waiter:
                    return new CharacterDesign{Name="Aki",Hair="HairLilac",HairShade="Plum",Skin="Skin",
                        Shirt="White",Apron="Lavender",Pants="Plum",Shoe="Cream",Style=4,Staff=true};
                default:
                    return new CharacterDesign{Name="Yuzu",Hair="HairHoney",HairShade="Wood",Skin="Skin2",
                        Shirt="Cream",Apron="Rose",Pants="Slate",Shoe="Rose",Style=5,Staff=true};
            }
        }
    }

    public sealed class ChibiRig
    {
        public Transform Model, Body, Head, LeftArm, RightArm, LeftLeg, RightLeg, LeftFoot, RightFoot;
        public Transform LeftEye, RightEye, LeftBrow, RightBrow, Mouth, Carry;
        public Transform[] Pizzas;
    }

    public static class CharacterArt
    {
        public static ChibiRig Build(ArtPalette a, Transform actor, CharacterDesign design, int visibleCarry)
        {
            ChibiRig rig=new ChibiRig();
            a.Contact(actor,new Vector3(0,.032f,0),.94f,.85f);
            rig.Model=a.Group("Model",actor,Vector3.zero);
            rig.Body=a.Group("Body",rig.Model,Vector3.zero);
            a.Ball("Rounded torso",design.Shirt,rig.Body,new Vector3(0,.81f,0),new Vector3(.61f,.65f,.45f));
            a.Ball("Neck",design.Skin,rig.Body,new Vector3(0,1.10f,0),new Vector3(.22f,.25f,.24f));
            a.Ball("Hip and shorts",design.Pants,rig.Body,new Vector3(0,.50f,0),new Vector3(.51f,.29f,.38f));
            if(design.Staff) Apron(a,rig.Body,design);
            else CustomerClothes(a,rig.Body,design);
            rig.LeftArm=Arm(a,rig.Body,design,-1);
            rig.RightArm=Arm(a,rig.Body,design,1);
            rig.LeftLeg=a.Ball("LegL",design.Pants,rig.Model,new Vector3(-.17f,.32f,0),new Vector3(.19f,.43f,.21f));
            rig.RightLeg=a.Ball("LegR",design.Pants,rig.Model,new Vector3(.17f,.32f,0),new Vector3(.19f,.43f,.21f));
            rig.LeftFoot=Foot(a,rig.Model,design,-1);
            rig.RightFoot=Foot(a,rig.Model,design,1);
            rig.Head=a.Group("Head",rig.Body,new Vector3(0,1.34f,0));
            Head(a,rig,design);
            rig.Carry=a.Group("Carry",rig.Body,new Vector3(0,.91f,.54f));
            rig.Pizzas=new Transform[visibleCarry];
            for(int i=0;i<visibleCarry;i++)
            {
                rig.Pizzas[i]=Props.Pizza(a,rig.Carry,new Vector3(0,.115f*i,0),.63f);
                rig.Pizzas[i].gameObject.SetActive(false);
            }
            return rig;
        }

        private static Transform Arm(ArtPalette a,Transform body,CharacterDesign d,int side)
        {
            Transform arm=a.Group(side<0?"ArmL":"ArmR",body,new Vector3(side*.30f,.98f,0));
            arm.localRotation=Quaternion.Euler(0,0,side*13f);
            a.Ball("Puffed sleeve",d.Shirt,arm,new Vector3(0,-.09f,0),new Vector3(.25f,.27f,.26f));
            a.Ball("Forearm",d.Skin,arm,new Vector3(0,-.265f,.012f),new Vector3(.15f,.29f,.15f));
            a.Ball("Mitted hand",d.Skin,arm,new Vector3(0,-.39f,.025f),new Vector3(.20f,.18f,.18f));
            if(d.Staff) a.Block("Sleeve cuff","Cream",arm,new Vector3(0,-.18f,0),new Vector3(.19f,.07f,.20f));
            return arm;
        }

        private static Transform Foot(ArtPalette a,Transform parent,CharacterDesign design,int side)
        {
            Transform foot=a.Group(side<0?"FootL":"FootR",parent,new Vector3(.17f*side,.115f,0));
            a.Block("Sneaker sole","Cream",foot,new Vector3(0,-.067f,.061f),new Vector3(.245f,.096f,.36f));
            a.Block("Rounded sneaker",design.Shoe,foot,new Vector3(0,.016f,.055f),new Vector3(.24f,.16f,.36f));
            a.Ball("Toe cap","White",foot,new Vector3(0,.021f,.175f),new Vector3(.22f,.12f,.16f));
            for(int i=0;i<2;i++)
                a.Block("Shoe lace","White",foot,new Vector3(0,.091f,.03f+i*.055f),new Vector3(.14f,.021f,.027f));
            return foot;
        }

        private static void Apron(ArtPalette a,Transform body,CharacterDesign d)
        {
            a.Block("Apron bib",d.Apron,body,new Vector3(0,.79f,.225f),new Vector3(.47f,.42f,.09f));
            a.Block("Apron skirt",d.Apron,body,new Vector3(0,.51f,.15f),new Vector3(.57f,.32f,.27f));
            a.Block("Apron pocket","Cream",body,new Vector3(0,.51f,.295f),new Vector3(.30f,.15f,.035f));
            a.Block("Apron belt",d.Apron,body,new Vector3(0,.66f,-.013f),new Vector3(.60f,.075f,.47f));
            for(int i=-1;i<=1;i+=2)
            {
                Transform strap=a.Block("Apron shoulder strap",d.Apron,body,new Vector3(i*.145f,.98f,.20f),new Vector3(.09f,.29f,.052f));
                strap.localEulerAngles=new Vector3(0,0,i*11f);
            }
            Transform blossom=Props.Flower(a,body,new Vector3(0,.87f,.289f),.16f,"PetalLight");
            blossom.localRotation=Quaternion.Euler(0,180,0);
            a.Ball("Back apron tie","Rose",body,new Vector3(0,.65f,-.275f),new Vector3(.13f,.11f,.09f));
            for(int i=-1;i<=1;i+=2)
                a.Shape("Ribbon loop","Petal",d.Apron,body,new Vector3(i*.13f,.67f,-.27f),new Vector3(.14f,.24f,.12f),new Vector3(0,180,i*62f));
        }

        private static void CustomerClothes(ArtPalette a,Transform body,CharacterDesign d)
        {
            if(d.Style%3==0)
            {
                a.Block("Cardigan front","Cream",body,new Vector3(0,.80f,.227f),new Vector3(.10f,.49f,.047f));
                for(int i=0;i<3;i++)
                    a.Ball("Cardigan button","Gold",body,new Vector3(0,.94f-i*.13f,.263f),Vector3.one*.05f);
            }
            else if(d.Style%3==1)
            {
                a.Ball("Hood collar",d.Shirt,body,new Vector3(0,1.05f,-.12f),new Vector3(.42f,.22f,.42f));
                a.Block("Hoodie pocket","Cream",body,new Vector3(0,.65f,.225f),new Vector3(.32f,.16f,.055f));
                a.Block("Left drawstring","Cream",body,new Vector3(-.08f,.92f,.244f),new Vector3(.029f,.18f,.026f));
                a.Block("Right drawstring","Cream",body,new Vector3(.08f,.92f,.244f),new Vector3(.029f,.18f,.026f));
            }
            else
            {
                a.Block("Overalls",d.Pants,body,new Vector3(0,.70f,.20f),new Vector3(.41f,.34f,.11f));
                foreach(float x in new[]{-.14f,.14f})
                {
                    a.Block("Overall strap",d.Pants,body,new Vector3(x,.97f,.19f),new Vector3(.07f,.28f,.055f));
                    a.Ball("Overall fastener","Gold",body,new Vector3(x,.81f,.276f),Vector3.one*.08f);
                }
            }
        }

        private static void Head(ArtPalette a,ChibiRig r,CharacterDesign d)
        {
            Transform head=r.Head;
            a.Ball("Face",d.Skin,head,Vector3.zero,new Vector3(.92f,.83f,.79f));
            a.Ball("Back hair",d.HairShade,head,new Vector3(0,.105f,-.15f),new Vector3(.98f,.88f,.76f));
            foreach(int side in new[]{-1,1})
            {
                a.Ball("Ear",d.Skin,head,new Vector3(side*.445f,-.06f,.005f),new Vector3(.17f,.20f,.155f));
                a.Ball("Ear blush","Petal",head,new Vector3(side*.47f,-.067f,.068f),new Vector3(.084f,.105f,.044f));
                a.Shape("Glossy side lock","HairLock",d.Hair,head,new Vector3(side*.408f,.08f,.125f),
                    new Vector3(.27f,d.Style%2==0?.60f:.45f,.35f),new Vector3(0,0,side*17));
                a.Ball("Soft cheek blush","Petal",head,new Vector3(side*.275f,-.145f,.325f),new Vector3(.18f,.085f,.036f));
            }
            a.Ball("Crown of hair",d.Hair,head,new Vector3(0,.24f,-.06f),new Vector3(.97f,.48f,.79f));
            int locks=d.Style%3==0?4:5;
            for(int i=0;i<locks;i++)
            {
                float x=(i-(locks-1)*.5f)*.18f;
                float sweep=d.Style%3==1?16:-8;
                float length=.49f-.07f*Mathf.Abs(x)/.37f;
                a.Shape("Sculpted fringe","HairLock",d.Hair,head,new Vector3(x,.27f,.302f),
                    new Vector3(.28f,length,.29f),new Vector3(-11,0,sweep-x*30));
            }
            if(d.Style==0||d.Style%4==0||d.Style==5)
                foreach(int side in new[]{-1,1})
                {
                    a.Ball("Soft tied hair bun",d.Hair,head,new Vector3(side*.43f,.22f,-.22f),new Vector3(.34f,.36f,.34f));
                    a.Ball("Hair tie","Cream",head,new Vector3(side*.47f,.24f,-.03f),new Vector3(.13f,.135f,.10f));
                }
            else if(d.Style%4==1)
            {
                a.Ball("Swept ponytail",d.Hair,head,new Vector3(.31f,-.05f,-.37f),new Vector3(.46f,.67f,.43f));
                a.Ball("Ponytail tie","Rose",head,new Vector3(.20f,.18f,-.33f),new Vector3(.17f,.18f,.18f));
            }
            else if(d.Style%4==2)
                a.Shape("Side swept forelock","HairLock",d.Hair,head,new Vector3(.15f,.43f,.06f),
                    new Vector3(.30f,.52f,.38f),new Vector3(0,0,-48));

            r.LeftEye=Eye(a,head,-1);
            r.RightEye=Eye(a,head,1);
            r.LeftBrow=Brow(a,head,-1);
            r.RightBrow=Brow(a,head,1);
            a.Ball("Tiny nose",d.Skin,head,new Vector3(0,-.095f,.394f),new Vector3(.085f,.065f,.053f));
            r.Mouth=a.Ball("Expressive mouth","EyeBrown",head,new Vector3(0,-.235f,.345f),new Vector3(.125f,.055f,.034f));
            if(d.IsChef)
            {
                Transform cap=a.Group("Puffy pastry chef hat",head,new Vector3(0,.51f,-.04f));
                a.Shape("Chef cap","ChefCap","White",cap,new Vector3(0,.05f,0),new Vector3(.78f,.55f,.66f));
                a.Disc("Pink hat band",d.Apron,cap,new Vector3(0,-.16f,0),new Vector3(.66f,.15f,.57f));
                for(int i=0;i<3;i++)
                    a.Ball("Chef hat fold","Cream",cap,new Vector3((i-1)*.21f,.18f,.10f),new Vector3(.31f,.34f,.42f));
                Transform flower=Props.Flower(a,cap,new Vector3(.17f,-.14f,.301f),.14f,"Petal");
                flower.localRotation=Quaternion.Euler(0,180,0);
            }
            else if(d.Style%2==0||d.Staff)
            {
                Transform clip=Props.Flower(a,head,new Vector3(-.35f,.32f,.28f),.18f,d.Staff?"Gold":"PetalLight");
                clip.localRotation=Quaternion.Euler(0,180,-17);
            }
        }

        private static Transform Eye(ArtPalette a,Transform head,int side)
        {
            Transform eye=a.Group(side<0?"EyeL":"EyeR",head,new Vector3(side*.185f,-.035f,.351f));
            eye.localRotation=Quaternion.Euler(0,side*9,0);
            a.Ball("Soft eye outline","EyeBrown",eye,Vector3.zero,new Vector3(.245f,.285f,.078f));
            a.Ball("Eye white","Paper",eye,new Vector3(0,-.009f,.03f),new Vector3(.212f,.247f,.055f));
            a.Ball("Chocolate iris","EyeBrown",eye,new Vector3(side*-.009f,-.008f,.055f),new Vector3(.153f,.218f,.049f));
            a.Ball("Warm lower iris","EyeLight",eye,new Vector3(0,-.061f,.08f),new Vector3(.124f,.099f,.026f));
            a.Ball("Deep anime pupil","EyeDark",eye,new Vector3(0,-.014f,.081f),new Vector3(.076f,.151f,.035f));
            a.Ball("Eye highlight large","White",eye,new Vector3(-.035f,.051f,.104f),new Vector3(.069f,.069f,.025f));
            a.Ball("Eye highlight tiny","White",eye,new Vector3(.044f,-.058f,.097f),new Vector3(.029f,.029f,.019f));
            a.Block("Lash tip","EyeBrown",eye,new Vector3(side*.112f,.094f,.033f),new Vector3(.078f,.034f,.04f)).localEulerAngles=new Vector3(0,0,side*26);
            return eye;
        }

        private static Transform Brow(ArtPalette a,Transform head,int side)
        {
            return a.Block(side<0?"BrowL":"BrowR","EyeBrown",head,new Vector3(side*.18f,.142f,.346f),
                new Vector3(.139f,.037f,.035f));
        }
    }
}
