using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SakuraSlice
{
    public sealed class UIManager : MonoBehaviour
    {
        private enum Page { None,Upgrades,Team,Pause,Settings }
        private sealed class Row
        {
            public UpgradeDefinition Definition;
            public Button Button;
            public Text Price,Detail;
        }
        private RestaurantManager restaurant;
        private ArtPalette art;
        private Canvas canvas;
        private RectTransform safe,modal,interaction,toast,festival,streak;
        private RectTransform xpFill,interactionFill,festivalFill;
        private Text coins,level,xp,carry,till,hint,interactionText,toastText,festivalText,streakText;
        private Image[] petals;
        private VirtualJoystick joystick;
        private readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        private readonly List<Row> rows=new List<Row>();
        private Page page,settingsReturn;
        private float refreshAt,toastUntil;
        private Rect lastSafe;
        private Color cream,ink,berry,rose,blush,mint,gold;
        private RectTransform hud;
        private Button upgradesButton,teamButton;
        public Vector2 JoystickInput { get { return joystick==null?Vector2.zero:joystick.Value; } }
        public bool MenuOpen { get { return page!=Page.None; } }

        public void Initialize(RestaurantManager manager,ArtPalette palette)
        {
            restaurant=manager;art=palette;
            cream=ArtPalette.ColorOf("Paper");ink=ArtPalette.ColorOf("Ink");berry=ArtPalette.ColorOf("Berry");
            rose=ArtPalette.ColorOf("Rose");blush=ArtPalette.ColorOf("Blush");mint=ArtPalette.ColorOf("Mint");gold=ArtPalette.ColorOf("Gold");
            GameObject root=new GameObject("Sakura Slice mobile HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.transform.SetParent(transform,false);
            canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=30;
            CanvasScaler scaler=root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=.5f;
            safe=Rect("Safe area",root.transform);
            Stretch(safe,0,0,0,0);ApplySafeArea();
            hud=Rect("Gameplay HUD",safe);Stretch(hud,0,0,0,0);
            BuildHUD();
            if(EventSystem.current==null)
            {
                GameObject events=new GameObject("Input System UI events",typeof(EventSystem),typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform,false);
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            Refresh();
        }

        private void ApplySafeArea()
        {
            if(safe==null||Screen.width<=0||Screen.height<=0)return;
            Rect area=Screen.safeArea;
            if(lastSafe==area)return;
            lastSafe=area;
            safe.anchorMin=new Vector2(area.xMin/Screen.width,area.yMin/Screen.height);
            safe.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);
            safe.offsetMin=safe.offsetMax=Vector2.zero;
        }

        private void BuildHUD()
        {
            RectTransform brand=Panel("Restaurant identity",hud,cream,true);
            Anchor(brand,new Vector2(0,1),new Vector2(0,1),new Vector2(18,-16),new Vector2(248,104));
            Icon("flower",brand,new Vector2(0,1),new Vector2(0,1),new Vector2(9,-7),new Vector2(52,52));
            Label("Game title",brand,"Sakura Slice",26,berry,TextAnchor.MiddleLeft,true,
                new Vector2(0,1),new Vector2(0,1),new Vector2(62,-9),new Vector2(177,34));
            level=Label("Level",brand,"Lv. 1  ·  Little cafe",15,ink,TextAnchor.MiddleLeft,true,
                new Vector2(0,1),new Vector2(0,1),new Vector2(65,-43),new Vector2(175,23));
            RectTransform bar=Panel("Experience track",brand,blush,false);
            Anchor(bar,new Vector2(0,0),new Vector2(0,0),new Vector2(17,15),new Vector2(214,13));
            xpFill=Bar(bar,mint);
            xp=Label("Experience points",brand,"0 / 60 XP",12,ink,TextAnchor.MiddleRight,false,
                new Vector2(1,0),new Vector2(1,0),new Vector2(-17,30),new Vector2(120,19));

            RectTransform money=Panel("Coin purse",hud,cream,true);
            Anchor(money,new Vector2(1,1),new Vector2(1,1),new Vector2(-18,-16),new Vector2(174,60));
            Icon("coin",money,new Vector2(0,1),new Vector2(0,1),new Vector2(5,-6),new Vector2(50,50));
            coins=Label("Available coins",money,"0",29,berry,TextAnchor.MiddleLeft,true,
                new Vector2(0,1),new Vector2(0,1),new Vector2(59,-6),new Vector2(112,49));
            Button settings=IconButton("Settings",hud,"settings",cream,new Vector2(1,1),new Vector2(1,1),
                new Vector2(-201,-16),new Vector2(51,51),delegate{Open(Page.Settings);});
            Button pause=IconButton("Pause",hud,"pause",cream,new Vector2(1,1),new Vector2(1,1),
                new Vector2(-260,-16),new Vector2(51,51),delegate{Open(Page.Pause);});
            RectTransform stackCard=Panel("Carrying capacity",hud,cream,true);
            Anchor(stackCard,new Vector2(1,1),new Vector2(1,1),new Vector2(-18,-85),new Vector2(174,45));
            Icon("pizza",stackCard,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(9,0),new Vector2(36,36));
            carry=Label("Pizza stack",stackCard,"0 / 3",19,ink,TextAnchor.MiddleLeft,true,
                new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(49,0),new Vector2(118,40));
            till=Label("Pending till coins",hud,"",15,berry,TextAnchor.MiddleRight,true,
                new Vector2(1,1),new Vector2(1,1),new Vector2(-19,-134),new Vector2(200,25));

            streak=Panel("Sakura Rush counter",hud,cream,true);
            Anchor(streak,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-17),new Vector2(266,61));
            streakText=Label("Rush streak",streak,"Blossom Rush  ·  0 / 5",14,ink,TextAnchor.MiddleCenter,true,
                new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-4),new Vector2(250,22));
            petals=new Image[5];
            for(int i=0;i<5;i++)
                petals[i]=Icon("flower",streak,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2((i-2)*34,8),new Vector2(28,28));
            festival=Panel("Cherry Blossom Rush banner",hud,rose,true);
            Anchor(festival,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-16),new Vector2(298,65));
            Icon("flower",festival,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(10,0),new Vector2(47,47));
            festivalText=Label("Festival status",festival,"CHERRY BLOSSOM RUSH!",16,cream,TextAnchor.MiddleLeft,true,
                new Vector2(0,1),new Vector2(0,1),new Vector2(59,-7),new Vector2(235,33));
            RectTransform festivalBar=Panel("Festival duration",festival,ArtPalette.ColorOf("Berry"),false);
            Anchor(festivalBar,new Vector2(0,0),new Vector2(0,0),new Vector2(61,10),new Vector2(222,8));
            festivalFill=Bar(festivalBar,gold);
            festival.gameObject.SetActive(false);

            RectTransform joy=Panel("Virtual joystick",hud,new Color(1,.97f,.90f,.43f),false,"Circle");
            Anchor(joy,new Vector2(0,0),new Vector2(.5f,.5f),new Vector2(96,98),new Vector2(142,142));
            Panel("Joystick ring",joy,new Color(.74f,.44f,.57f,.28f),false,"Circle");
            RectTransform ring=joy.GetChild(0) as RectTransform;
            Anchor(ring,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(113,113));
            ring.GetComponent<Image>().raycastTarget=false;
            RectTransform thumb=Panel("Joystick thumb",joy,new Color(.87f,.40f,.52f,.78f),true,"Circle");
            Anchor(thumb,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(57,57));
            thumb.GetComponent<Image>().raycastTarget=false;
            joy.GetComponent<Image>().raycastTarget=true;
            joystick=joy.gameObject.AddComponent<VirtualJoystick>();joystick.Initialize(thumb);
            Label("Keyboard controls",hud,"WASD / arrows  ·  Shift to run",13,ink,TextAnchor.MiddleLeft,true,
                new Vector2(0,0),new Vector2(0,0),new Vector2(19,8),new Vector2(265,24));

            upgradesButton=ActionButton("Upgrades",hud,"upgrade","Upgrades",blush,new Vector2(1,0),new Vector2(1,0),
                new Vector2(-18,111),new Vector2(166,65),delegate{Open(Page.Upgrades);});
            teamButton=ActionButton("Team",hud,"people","Team",cream,new Vector2(1,0),new Vector2(1,0),
                new Vector2(-18,32),new Vector2(166,65),delegate{Open(Page.Team);});

            RectTransform tutorial=Panel("Gentle tutorial card",hud,new Color(1,.97f,.91f,.92f),true);
            Anchor(tutorial,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,17),new Vector2(462,61));
            Icon("chef",tutorial,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(10,0),new Vector2(42,42));
            hint=Label("Tutorial guidance",tutorial,"Walk to the mint BAKE pad.",15,ink,TextAnchor.MiddleLeft,true,
                new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(59,0),new Vector2(391,53));
            interaction=Panel("Proximity interaction",hud,cream,true);
            Anchor(interaction,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,90),new Vector2(348,53));
            interactionText=Label("Interaction instruction",interaction,"",16,ink,TextAnchor.MiddleCenter,true,
                new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-3),new Vector2(334,30));
            RectTransform track=Panel("Interaction track",interaction,blush,false);
            Anchor(track,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,8),new Vector2(306,9));
            interactionFill=Bar(track,mint);
            interaction.gameObject.SetActive(false);

            toast=Panel("Feedback toast",hud,cream,true);
            Anchor(toast,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-89),new Vector2(335,42));
            toastText=Label("Toast message",toast,"",16,berry,TextAnchor.MiddleCenter,true,
                new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(322,40));
            toast.gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            ApplySafeArea();
            if(Time.unscaledTime>=refreshAt)
            {
                refreshAt=Time.unscaledTime+.11f;
                Refresh();
            }
            if(toast!=null&&toast.gameObject.activeSelf&&Time.unscaledTime>=toastUntil)toast.gameObject.SetActive(false);
        }

        private void Refresh()
        {
            RestaurantSimulation s=restaurant.Simulation;
            coins.text=s.Economy.Coins.ToString("N0");
            level.text="Lv. "+s.Economy.Level+"  ·  "+(s.Economy.Level<3?"Little cafe":s.Economy.Level<6?"Sakura cafe":"Garden favorite");
            xp.text=(s.Economy.Experience%s.Rules.xpPerLevel)+" / "+s.Rules.xpPerLevel+" XP";
            SetBar(xpFill,s.Economy.LevelProgress);
            carry.text=s.PlayerInventory.Count+" / "+s.PlayerInventory.Capacity+" pizzas";
            till.text=s.Economy.Register>0?"+"+s.Economy.Register+" in the till":"";
            bool rush=s.Economy.InRush;
            streak.gameObject.SetActive(!rush);festival.gameObject.SetActive(rush);
            if(rush)
            {
                festivalText.text="CHERRY BLOSSOM RUSH!\n+"+s.Rules.rushTip+" tip  ·  "+Mathf.CeilToInt(s.Economy.RushRemaining)+"s";
                SetBar(festivalFill,s.Economy.RushRemaining/s.Rules.rushDuration);
            }
            else
            {
                int count=s.Economy.Streak%s.Rules.rushTarget;
                streakText.text="Blossom Rush  ·  "+count+" / "+s.Rules.rushTarget;
                for(int i=0;i<petals.Length;i++)petals[i].color=i<count?Color.white:new Color(1,1,1,.28f);
            }
            hint.text=restaurant.TutorialText();
            RefreshRows();
        }

        public void SetInteraction(string message,float amount)
        {
            bool visible=!string.IsNullOrEmpty(message);
            if(interaction.gameObject.activeSelf!=visible)interaction.gameObject.SetActive(visible);
            if(!visible)return;
            if(interactionText.text!=message)interactionText.text=message;
            SetBar(interactionFill,amount);
        }

        public void Toast(string message)
        {
            toastText.text=message;
            toastUntil=Time.unscaledTime+2.5f;
            toast.gameObject.SetActive(true);
        }

        public void HandlePause()
        {
            if(!MenuOpen)Open(Page.Pause);
            else if(page==Page.Settings&&settingsReturn==Page.Pause)Open(Page.Pause);
            else Close();
        }

        public void OpenUpgrades(){Open(Page.Upgrades);}
        public void OpenTeam(){Open(Page.Team);}

        private void Open(Page next)
        {
            if(next==Page.Settings)settingsReturn=page==Page.Pause?Page.Pause:Page.None;
            if(modal!=null){modal.gameObject.SetActive(false);Destroy(modal.gameObject);}
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(null);
            rows.Clear();page=next;
            restaurant.SetPaused(true);
            joystick.ResetStick();
            hud.gameObject.SetActive(false);
            modal=Rect("Modal overlay",safe);Stretch(modal,0,0,0,0);
            Image scrim=modal.gameObject.AddComponent<Image>();scrim.color=new Color(.25f,.13f,.20f,.42f);
            scrim.raycastTarget=true;
            RectTransform panel=Panel("Modal card",modal,cream,true);
            bool catalog=next==Page.Upgrades||next==Page.Team;
            Anchor(panel,new Vector2(catalog?1f:.5f,.5f),new Vector2(catalog?1f:.5f,.5f),
                new Vector2(catalog?-18:0,0),new Vector2(catalog?540:420,catalog?647:455));
            Icon(next==Page.Team?"people":next==Page.Upgrades?"upgrade":next==Page.Settings?"settings":"flower",panel,
                new Vector2(0,1),new Vector2(0,1),new Vector2(18,-15),new Vector2(50,50));
            Label("Page title",panel,next==Page.Team?"Your little team":next==Page.Upgrades?"Make it lovelier":
                next==Page.Settings?"Settings":"Take a tea break",28,berry,TextAnchor.MiddleLeft,true,
                new Vector2(0,1),new Vector2(0,1),new Vector2(78,-15),new Vector2(catalog?378:270,52));
            Button close=TextButton("Close menu",panel,"×",blush,ink,new Vector2(1,1),new Vector2(1,1),
                new Vector2(-17,-17),new Vector2(48,46),delegate{HandlePause();});
            if(catalog)
            {
                BuildCatalog(panel,next==Page.Team);
                foreach(Row row in rows)
                    if(row.Button.interactable){EventSystem.current.SetSelectedGameObject(row.Button.gameObject);break;}
            }
            else if(next==Page.Settings)BuildSettings(panel);
            else BuildPause(panel);
            if(EventSystem.current.currentSelectedGameObject==null)EventSystem.current.SetSelectedGameObject(close.gameObject);
        }

        private void Close()
        {
            if(modal!=null){modal.gameObject.SetActive(false);Destroy(modal.gameObject);}
            modal=null;rows.Clear();page=Page.None;
            hud.gameObject.SetActive(true);restaurant.SetPaused(false);
            joystick.ResetStick();
            EventSystem.current.SetSelectedGameObject(null);
            Refresh();
        }

        private void BuildCatalog(RectTransform panel,bool team)
        {
            RectTransform balance=Rect("Shop balance",panel);
            Anchor(balance,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-82),new Vector2(480,32));
            Icon("coin",balance,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(2,0),new Vector2(32,32));
            Text balanceText=Label("Coins in shop",balance,"Available "+restaurant.Simulation.Economy.Coins,19,ink,TextAnchor.MiddleLeft,true,
                new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(39,0),new Vector2(250,31));
            // Wallet is refreshed through the same event-driven purchase callback.
            RectTransform scroll=Rect("Scrollable catalog",panel);Stretch(scroll,20,20,20,126);
            ScrollRect scrollRect=scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal=false;scrollRect.vertical=true;scrollRect.movementType=ScrollRect.MovementType.Clamped;
            RectTransform viewport=Rect("Clipped catalog",scroll);Stretch(viewport,0,0,0,0);
            viewport.gameObject.AddComponent<RectMask2D>();
            Image scrollInput=viewport.gameObject.AddComponent<Image>();scrollInput.color=new Color(1,1,1,.005f);
            RectTransform content=Rect("Upgrade rows",viewport);
            content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(.5f,1);
            content.anchoredPosition=Vector2.zero;
            scrollRect.viewport=viewport;scrollRect.content=content;scrollRect.scrollSensitivity=42;
            int count=0;
            foreach(UpgradeDefinition definition in UpgradeManager.Catalog)
            {
                if(definition.IsEmployee!=team)continue;
                RectTransform row=Panel(definition.Name,content,ArtPalette.ColorOf("Cream"),false);
                row.anchorMin=new Vector2(0,1);row.anchorMax=new Vector2(1,1);row.pivot=new Vector2(.5f,1);
                row.anchoredPosition=new Vector2(0,-count*104);row.sizeDelta=new Vector2(0,96);
                Icon(definition.Icon,row,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(11,0),new Vector2(62,62));
                Label("Upgrade name",row,definition.Name,20,berry,TextAnchor.MiddleLeft,true,
                    new Vector2(0,1),new Vector2(0,1),new Vector2(81,-11),new Vector2(275,28));
                Text detail=Label("Upgrade detail",row,definition.Description,14,ink,TextAnchor.UpperLeft,false,
                    new Vector2(0,1),new Vector2(0,1),new Vector2(81,-41),new Vector2(263,50));
                UpgradeId id=definition.Id;
                Button buy=TextButton("Buy "+definition.Name,row,"",rose,cream,new Vector2(1,.5f),new Vector2(1,.5f),
                    new Vector2(-10,0),new Vector2(106,52),delegate{
                        if(restaurant.TryPurchase(id))
                        {balanceText.text="Available "+restaurant.Simulation.Economy.Coins;RefreshRows();}
                    });
                rows.Add(new Row{Definition=definition,Button=buy,Price=buy.GetComponentInChildren<Text>(),Detail=detail});
                count++;
            }
            content.sizeDelta=new Vector2(0,count*104);
            RefreshRows();
        }

        private void RefreshRows()
        {
            if(restaurant==null)return;
            UpgradeManager upgrades=restaurant.Simulation.Upgrades;
            foreach(Row row in rows)
            {
                UpgradeId id=row.Definition.Id;
                bool owned=upgrades.Maxed(id);
                row.Button.interactable=upgrades.CanBuy(id);
                row.Price.text=owned?(row.Definition.IsEmployee?"HIRED":"MAX"):upgrades.Cost(id)+" coins";
                Image image=row.Button.targetGraphic as Image;
                if(image!=null)image.color=owned?mint:upgrades.CanBuy(id)?rose:blush;
                row.Price.color=owned?ink:upgrades.CanBuy(id)?cream:ink;
                if(row.Definition.IsEmployee&&owned)
                    row.Detail.text=row.Definition.Description+"\n"+restaurant.EmployeeStatus(id);
                else if(!row.Definition.IsEmployee)
                    row.Detail.text=row.Definition.Description+"\nTier "+upgrades.Level(id)+" / "+row.Definition.Prices.Length;
            }
        }

        private void BuildSettings(RectTransform panel)
        {
            Slider music=SliderRow(panel,"Music",restaurant.Audio.MusicVolume,110,delegate(float value){
                restaurant.Audio.SetMusic(value);restaurant.NoteProgress();
            });
            Slider sfx=SliderRow(panel,"Sound effects",restaurant.Audio.SoundVolume,191,delegate(float value){
                restaurant.Audio.SetSound(value);restaurant.NoteProgress();
            });
            Button reduce=TextButton("Reduced motion",panel,restaurant.ReducedMotion?"Reduced motion: ON":"Reduced motion: OFF",
                blush,ink,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-268),new Vector2(340,53),null);
            reduce.onClick.AddListener(delegate{
                restaurant.SetReducedMotion(!restaurant.ReducedMotion);
                reduce.GetComponentInChildren<Text>().text=restaurant.ReducedMotion?"Reduced motion: ON":"Reduced motion: OFF";
            });
            TextButton("Save progress",panel,"Save progress",mint,ink,new Vector2(.5f,0),new Vector2(.5f,0),
                new Vector2(0,80),new Vector2(340,48),delegate{restaurant.SaveNow();});
            TextButton("Settings back",panel,"Back",cream,berry,new Vector2(.5f,0),new Vector2(.5f,0),
                new Vector2(0,22),new Vector2(340,47),delegate{HandlePause();});
            EventSystem.current.SetSelectedGameObject(music.gameObject);
        }

        private Slider SliderRow(RectTransform panel,string title,float value,float top,UnityEngine.Events.UnityAction<float> changed)
        {
            Label(title,panel,title,19,ink,TextAnchor.MiddleLeft,true,new Vector2(0,1),new Vector2(0,1),
                new Vector2(40,-top),new Vector2(340,28));
            RectTransform root=Rect(title+" slider",panel);
            Anchor(root,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-top-34),new Vector2(330,35));
            Slider slider=root.gameObject.AddComponent<Slider>();
            RectTransform background=Panel("Slider track",root,blush,false);Stretch(background,0,0,11,11);
            RectTransform fill=Panel("Slider fill",root,mint,false);Stretch(fill,0,0,11,11);
            RectTransform handleArea=Rect("Handle area",root);Stretch(handleArea,12,12,0,0);
            RectTransform handle=Panel("Slider thumb",handleArea,rose,true,"Circle");
            Anchor(handle,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(30,30));
            slider.fillRect=fill;slider.handleRect=handle;slider.targetGraphic=handle.GetComponent<Image>();
            slider.minValue=0;slider.maxValue=1;slider.value=value;slider.onValueChanged.AddListener(changed);
            return slider;
        }

        private void BuildPause(RectTransform panel)
        {
            Label("Pause copy",panel,"Your cafe will wait for you.",18,ink,TextAnchor.MiddleCenter,false,
                new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-80),new Vector2(365,53));
            Button resume=TextButton("Resume",panel,"Resume baking",rose,cream,new Vector2(.5f,1),new Vector2(.5f,1),
                new Vector2(0,-145),new Vector2(330,58),delegate{Close();});
            TextButton("Pause settings",panel,"Settings",blush,ink,new Vector2(.5f,1),new Vector2(.5f,1),
                new Vector2(0,-216),new Vector2(330,54),delegate{Open(Page.Settings);});
            TextButton("Save and exit",panel,Application.isEditor?"Save progress":"Save & quit",mint,ink,new Vector2(.5f,1),new Vector2(.5f,1),
                new Vector2(0,-283),new Vector2(330,54),delegate{restaurant.SaveNow();if(!Application.isEditor)Application.Quit();});
            Label("Control reminder",panel,"Move with WASD, arrows, or the touch stick.\nStand on colored pads to interact.",14,ink,TextAnchor.MiddleCenter,false,
                new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,22),new Vector2(345,53));
            EventSystem.current.SetSelectedGameObject(resume.gameObject);
        }

        private RectTransform Rect(string name,Transform parent)
        {
            GameObject obj=new GameObject(name,typeof(RectTransform));
            RectTransform r=obj.GetComponent<RectTransform>();r.SetParent(parent,false);return r;
        }
        private static void Anchor(RectTransform r,Vector2 anchor,Vector2 pivot,Vector2 position,Vector2 size)
        {r.anchorMin=r.anchorMax=anchor;r.pivot=pivot;r.anchoredPosition=position;r.sizeDelta=size;}
        private static void Stretch(RectTransform r,float left,float right,float bottom,float top)
        {r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(left,bottom);r.offsetMax=new Vector2(-right,-top);}

        private Sprite SpriteFor(string name)
        {
            Sprite sprite;
            if(sprites.TryGetValue(name,out sprite))return sprite;
            Texture2D texture=Resources.Load<Texture2D>("SakuraSlice/UI/"+name);
            if(texture==null)texture=Texture2D.whiteTexture;
            Vector4 border=name=="Panel"?new Vector4(24,24,24,24):Vector4.zero;
            sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,border);
            sprites[name]=sprite;return sprite;
        }
        private RectTransform Panel(string name,Transform parent,Color color,bool shadow,string sprite="Panel")
        {
            RectTransform r=Rect(name,parent);Image image=r.gameObject.AddComponent<Image>();
            image.sprite=SpriteFor(sprite);image.color=color;image.type=sprite=="Panel"?Image.Type.Sliced:Image.Type.Simple;
            image.raycastTarget=false;
            if(shadow)
            {
                Shadow effect=r.gameObject.AddComponent<Shadow>();effect.effectColor=new Color(.28f,.13f,.18f,.19f);
                effect.effectDistance=new Vector2(0,-4);effect.useGraphicAlpha=true;
            }
            return r;
        }
        private Image Icon(string icon,Transform parent,Vector2 anchor,Vector2 pivot,Vector2 position,Vector2 size)
        {
            RectTransform r=Rect(icon+" illustrated icon",parent);Anchor(r,anchor,pivot,position,size);
            Image image=r.gameObject.AddComponent<Image>();image.sprite=SpriteFor(icon);image.preserveAspect=true;image.raycastTarget=false;
            return image;
        }
        private Text Label(string name,Transform parent,string content,int size,Color color,TextAnchor alignment,bool strong,
            Vector2 anchor,Vector2 pivot,Vector2 position,Vector2 dimensions)
        {
            RectTransform r=Rect(name,parent);Anchor(r,anchor,pivot,position,dimensions);
            Text text=r.gameObject.AddComponent<Text>();text.text=content;text.font=strong?art.Bold:art.Regular;
            text.fontSize=size;text.color=color;text.alignment=alignment;text.raycastTarget=false;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;
            return text;
        }
        private RectTransform Bar(RectTransform parent,Color color)
        {RectTransform fill=Panel("Fill",parent,color,false);Stretch(fill,0,0,0,0);return fill;}
        private static void SetBar(RectTransform fill,float amount)
        {fill.anchorMin=Vector2.zero;fill.anchorMax=new Vector2(Mathf.Clamp01(amount),1);fill.offsetMin=fill.offsetMax=Vector2.zero;}
        private Button ButtonCore(RectTransform r,System.Action action)
        {
            Image image=r.GetComponent<Image>();image.raycastTarget=true;
            Button button=r.gameObject.AddComponent<Button>();button.targetGraphic=image;
            ColorBlock colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1,.95f,.91f,1);
            colors.pressedColor=new Color(.87f,.80f,.82f,1);colors.selectedColor=new Color(1,.90f,.88f,1);
            colors.disabledColor=new Color(.87f,.87f,.87f,.94f);button.colors=colors;
            if(action!=null)button.onClick.AddListener(delegate{restaurant.Audio.Play("ui",.7f);action();});
            return button;
        }
        private Button TextButton(string name,Transform parent,string text,Color fill,Color foreground,
            Vector2 anchor,Vector2 pivot,Vector2 position,Vector2 size,System.Action action)
        {
            RectTransform r=Panel(name,parent,fill,true);Anchor(r,anchor,pivot,position,size);
            Label(name+" label",r,text,18,foreground,TextAnchor.MiddleCenter,true,
                new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,size-new Vector2(8,4));
            return ButtonCore(r,action);
        }
        private Button IconButton(string name,Transform parent,string icon,Color fill,Vector2 anchor,Vector2 pivot,
            Vector2 position,Vector2 size,System.Action action)
        {
            RectTransform r=Panel(name,parent,fill,true);Anchor(r,anchor,pivot,position,size);
            Icon(icon,r,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,size*.73f);
            return ButtonCore(r,action);
        }
        private Button ActionButton(string name,Transform parent,string icon,string text,Color fill,Vector2 anchor,
            Vector2 pivot,Vector2 position,Vector2 size,System.Action action)
        {
            RectTransform r=Panel(name,parent,fill,true);Anchor(r,anchor,pivot,position,size);
            Icon(icon,r,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(8,0),new Vector2(48,48));
            Label(name+" label",r,text,19,berry,TextAnchor.MiddleLeft,true,new Vector2(0,.5f),new Vector2(0,.5f),
                new Vector2(59,0),new Vector2(size.x-64,size.y));
            return ButtonCore(r,action);
        }
    }
}
