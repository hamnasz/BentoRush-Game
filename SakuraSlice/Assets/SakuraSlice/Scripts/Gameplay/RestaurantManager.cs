using System;
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SakuraSlice
{
    /// <summary>Composition root for the cafe, its live simulation and the Unity scene.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class RestaurantManager : MonoBehaviour
    {
        [SerializeField] private RestaurantConfig config;
        private readonly List<CustomerAI> customers=new List<CustomerAI>(12);
        private readonly List<EmployeeAI> employees=new List<EmployeeAI>(4);
        private readonly int[] lastReady={0,0};
        private readonly float[] steamTimer={0,0};
        private InteractionSystem interaction;
        private SaveManager save;
        private NavMeshSurface navSurface;
        private float spawnTimer,autosaveTimer;
        private int spawnNumber;
        private bool progressDirty,initialized,qa;
        public static string TestSaveOverride { get; set; }
        public RestaurantSimulation Simulation { get; private set; }
        public ArtPalette Art { get; private set; }
        public RestaurantView View { get; private set; }
        public PlayerController Player { get; private set; }
        public AudioManager Audio { get; private set; }
        public EffectsManager Effects { get; private set; }
        public UIManager UI { get; private set; }
        public Camera ViewCamera { get; private set; }
        public GridNavigator Grid { get; private set; }
        public bool Paused { get; private set; }
        public bool ReducedMotion { get; private set; }
        public int EmployeeCount { get { return employees.Count; } }
        public int CustomerCount { get { return customers.Count; } }
        public string SavePath { get { return save.PathName; } }

        public void SetConfig(RestaurantConfig value){config=value;}

        private void Awake()
        {
            if(initialized)return;
            Time.timeScale=1f;
            Application.targetFrameRate=60;
            QualitySettings.vSyncCount=0;
            QualitySettings.shadowDistance=36f;
            Application.runInBackground=true;
            string qaDirectory=ArgumentValue("-sakura-qa");
            bool reloadOnly=false;
            if(string.IsNullOrEmpty(qaDirectory))
            {
                qaDirectory=ArgumentValue("-sakura-reload");
                reloadOnly=!string.IsNullOrEmpty(qaDirectory);
            }
            qa=!string.IsNullOrEmpty(qaDirectory);
            if(qa)Directory.CreateDirectory(qaDirectory);
            save=new SaveManager(qa?Path.Combine(qaDirectory,"qa-progress.json"):TestSaveOverride);
            ProgressData data=save.Load();
            if(qa&&!reloadOnly)data=new ProgressData();
            if(config==null)config=Resources.Load<RestaurantConfig>("SakuraSlice/Config/RestaurantRules");
            GameRules rules=config!=null?config.rules:new GameRules();
            Simulation=new RestaurantSimulation(rules,data);
            Art=new ArtPalette();
            ReducedMotion=data.reducedMotion;
            BuildLighting();
            View=new RestaurantView(transform,Art,rules);
            View.Sync(Simulation);
            BuildNavigation();
            Transform playerRoot=Art.Group("Hana · pizza chef",transform,ArtPalette.World(RestaurantLayout.Start)+Vector3.up*.025f);
            Player=playerRoot.gameObject.AddComponent<PlayerController>();
            BuildCamera();
            Player.Initialize(this,Art);
            Player.Motion.SetReducedMotion(ReducedMotion);
            Player.Motion.SetStack(Simulation.PlayerInventory.Count);
            Audio=gameObject.AddComponent<AudioManager>();Audio.Initialize(data.musicVolume,data.soundVolume);
            Effects=gameObject.AddComponent<EffectsManager>();Effects.Initialize(Art);Effects.ReducedMotion=ReducedMotion;
            UI=gameObject.AddComponent<UIManager>();UI.Initialize(this,Art);
            interaction=new InteractionSystem(this);
            Simulation.Economy.Changed+=NoteProgress;
            Simulation.Economy.RushStarted+=OnRush;
            Simulation.Orders.Served+=OnServed;
            Simulation.Orders.DepartedUnserved+=OnDeparture;
            Simulation.Orders.TableCleaned+=OnClean;
            Simulation.Upgrades.Purchased+=OnUpgrade;
            foreach(UpgradeDefinition entry in UpgradeManager.Catalog)
                if(entry.IsEmployee&&Simulation.Upgrades.Has(entry.Id))SpawnEmployee(entry.Id,false);
            spawnTimer=.45f;autosaveTimer=6f;
            if(data.served>0||data.coins>0)UI.Toast(save.Status);
            initialized=true;
            if(qa)
            {
                SakuraPlaytestRunner runner=gameObject.AddComponent<SakuraPlaytestRunner>();
                runner.Initialize(this,qaDirectory,reloadOnly);
            }
        }

        private void BuildLighting()
        {
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=ArtPalette.ColorOf("#F9E9E5");
            RenderSettings.ambientEquatorColor=ArtPalette.ColorOf("#E9D5E2");
            RenderSettings.ambientGroundColor=ArtPalette.ColorOf("#C6B7D0");
            RenderSettings.ambientIntensity=1.0f;
            RenderSettings.fog=false;
            Transform sun=Art.Group("Warm afternoon light",transform,new Vector3(-3,11,-5));
            sun.localRotation=Quaternion.Euler(48,-31,0);
            Light key=sun.gameObject.AddComponent<Light>();
            key.type=LightType.Directional;key.color=ArtPalette.ColorOf("#FFF1DD");
            key.intensity=1.17f;key.shadows=LightShadows.Soft;key.shadowStrength=.76f;
            key.shadowBias=.05f;key.shadowNormalBias=.35f;
            RenderSettings.sun=key;
        }

        private void BuildCamera()
        {
            Camera camera=Camera.main;
            if(camera==null)
            {
                Transform t=Art.Group("Main Camera",transform,Vector3.zero);
                t.gameObject.tag="MainCamera";
                camera=t.gameObject.AddComponent<Camera>();
                t.gameObject.AddComponent<AudioListener>();
            }
            ViewCamera=camera;
            if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)
            {
                UniversalAdditionalCameraData cameraData=camera.GetUniversalAdditionalCameraData();
                cameraData.renderPostProcessing=true;
                Transform volumeObject=Art.Group("Warm bloom volume",transform,Vector3.zero);
                Volume volume=volumeObject.gameObject.AddComponent<Volume>();
                volume.isGlobal=true;
                VolumeProfile profile=ScriptableObject.CreateInstance<VolumeProfile>();
                Bloom bloom=profile.Add<Bloom>(true);
                bloom.threshold.Override(1.02f);
                bloom.intensity.Override(.21f);
                bloom.scatter.Override(.58f);
                volume.profile=profile;
            }
            FollowCamera follow=gameObject.AddComponent<FollowCamera>();
            follow.Initialize(this,camera);
        }

        private void BuildNavigation()
        {
            UpgradeManager u=Simulation.Upgrades;
            Grid=new GridNavigator(u.Has(UpgradeId.SecondOven),u.Has(UpgradeId.ExtraTable),u.Has(UpgradeId.Takeaway),u.Has(UpgradeId.Expansion));
            if(navSurface==null)
            {
                navSurface=View.Root.gameObject.AddComponent<NavMeshSurface>();
                navSurface.collectObjects=CollectObjects.Children;
                navSurface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
                navSurface.layerMask=1<<RestaurantView.NavigationLayer;
                navSurface.ignoreNavMeshAgent=true;
                navSurface.ignoreNavMeshObstacle=true;
            }
            Physics.SyncTransforms();
            navSurface.BuildNavMesh();
            foreach(CustomerAI c in customers)c.Repath();
            foreach(EmployeeAI e in employees)e.Repath();
            if(Player!=null)Player.ResolveNewFurniture(Grid);
        }

        private void Update()
        {
            if(!initialized)return;
            UI.Tick(Time.unscaledDeltaTime);
            if(Player.PausePressed())UI.HandlePause();
            if(Paused)return;
            float dt=Time.deltaTime;
            if(dt<=0)return;
            Player.Tick(dt);
            Simulation.Tick(dt);
            interaction.Tick(dt);
            spawnTimer-=dt;
            if(spawnTimer<=0)
            {
                SpawnCustomer();
                spawnTimer=Simulation.Rules.customerInterval;
            }
            for(int i=customers.Count-1;i>=0;i--)
            {
                if(customers[i].Tick(dt))continue;
                Destroy(customers[i].gameObject);customers.RemoveAt(i);
            }
            foreach(EmployeeAI employee in employees)employee.Tick(dt);
            View.Tick(Simulation,dt);
            for(int i=0;i<2;i++)
            {
                OvenState oven=Simulation.Production.Ovens[i];
                if(!oven.Enabled)continue;
                if(oven.Ready>lastReady[i])Audio.Oven();
                lastReady[i]=oven.Ready;
                steamTimer[i]-=dt;
                if(steamTimer[i]<=0)
                {
                    steamTimer[i]=oven.Ready>=Simulation.Rules.ovenQueue?.94f:.43f;
                    Effects.Steam(View.Ovens[i].SteamOrigin);
                }
            }
            Effects.FestivalTick(Simulation.Economy.InRush,Simulation.Upgrades.Has(UpgradeId.Expansion),dt);
            if(!Simulation.TutorialComplete&&Simulation.Upgrades.Has(UpgradeId.CookSpeed)&&employees.Count>0)
            {
                Simulation.TutorialComplete=true;UI.Toast("Your sakura cafe is growing!");NoteProgress();
            }
            autosaveTimer-=dt;
            if(autosaveTimer<=0)
            {
                autosaveTimer=6f;
                // Cooking and dining can change the snapshot without a purchase.
                if(progressDirty||Simulation.Economy.Served>0||Simulation.PlayerInventory.Count>0)SaveNow(false);
            }
        }

        private void SpawnCustomer()
        {
            int alternate=Simulation.Orders.TakeawayOpen&&spawnNumber%3==2?1:0;
            int quantity=Simulation.Economy.Served>=8&&spawnNumber%4==3?2:1;
            CustomerOrder order=Simulation.Orders.Join(alternate,quantity,spawnNumber,1f+(spawnNumber%3-1)*.05f);
            if(order==null&&Simulation.Orders.TakeawayOpen)
                order=Simulation.Orders.Join(1-alternate,quantity,spawnNumber);
            if(order==null)return;
            Transform root=Art.Group("Guest "+order.Id+" · "+CharacterDesign.Customer(order.Design).Name,transform,
                ArtPalette.World(RestaurantLayout.Entrance)+Vector3.up*.025f);
            CustomerAI customer=root.gameObject.AddComponent<CustomerAI>();
            customer.Initialize(this,order);customers.Add(customer);
            spawnNumber++;
            PulseDoor();
        }

        private void SpawnEmployee(UpgradeId role,bool celebrate)
        {
            foreach(EmployeeAI existing in employees)if(existing.Role==role)return;
            int ordinal=employees.Count;
            Vector3 spawn=ArtPalette.World(RestaurantLayout.Start)+new Vector3(-.50f+(ordinal%2)*.8f,.02f,-.57f-(ordinal/2)*.75f);
            Transform actor=Art.Group("Employee · "+CharacterDesign.Employee(role).Name,transform,spawn);
            EmployeeAI employee=actor.gameObject.AddComponent<EmployeeAI>();
            employee.Initialize(this,role,100+(int)role);employees.Add(employee);
            if(celebrate)
            {
                employee.Motion.Act(ChibiAction.Celebrate,1.0f);
                Effects.Celebration(actor.position);
                UI.Toast(CharacterDesign.Employee(role).Name+" joined the team!");
            }
        }

        public string EmployeeStatus(UpgradeId id)
        {
            foreach(EmployeeAI employee in employees)
                if(employee.Role==id)return employee.Activity;
            return "Available to hire";
        }

        public bool TryPurchase(UpgradeId id)
        {
            if(Simulation.Upgrades.TryBuy(id))return true;
            UI.Toast("Keep serving to earn more coins!");
            return false;
        }

        private void OnUpgrade(UpgradeId id)
        {
            View.Sync(Simulation);
            if(id==UpgradeId.SecondOven||id==UpgradeId.ExtraTable||id==UpgradeId.Takeaway||id==UpgradeId.Expansion)
                BuildNavigation();
            if(UpgradeManager.Catalog[(int)id].IsEmployee)SpawnEmployee(id,true);
            else UI.Toast(UpgradeManager.Catalog[(int)id].Name+" unlocked!");
            Player.Motion.Act(ChibiAction.Celebrate,.96f);
            Effects.Celebration(Player.transform.position);
            Audio.Play("upgrade");
            SaveNow(false);
        }

        private void OnServed(CustomerOrder order)
        {
            Audio.Play("register",.83f);
            Vector3 point=ArtPalette.World(RestaurantLayout.CounterCenters[order.Lane])+Vector3.up*1.86f;
            Effects.Label(point,"+"+order.PaidAmount+" to till",Simulation.Economy.InRush?"Berry":"DarkLeaf");
            if(order.Paid)Audio.Play("happy",.32f);
            NoteProgress();
        }

        private void OnDeparture(CustomerOrder order)
        {Audio.Play("impatient",.27f);NoteProgress();}

        private void OnClean(int index)
        {Effects.Clean(ArtPalette.World(RestaurantLayout.TableCenters[index]));Audio.Play("clean",.75f);NoteProgress();}

        private void OnRush()
        {
            Effects.Celebration(Player.transform.position);
            Audio.Play("rush");
            UI.Toast("Cherry Blossom Rush! Bonus tips for every order.");
            NoteProgress();
        }

        public void CollectRegister(Vector3 at)
        {
            int amount=Simulation.Economy.CollectCoins();
            if(amount==0)return;
            Effects.Coins(at,amount);Audio.Play("coin");
            NoteProgress();SaveNow(false);
        }
        public void PulseDoor(){View.PulseDoor(Time.time);Audio.Door();}
        public void SetPaused(bool value){Paused=value;Time.timeScale=value?0f:1f;}

        public void SetReducedMotion(bool value)
        {
            ReducedMotion=value;Effects.ReducedMotion=value;Player.Motion.SetReducedMotion(value);
            foreach(CustomerAI c in customers)c.Motion.SetReducedMotion(value);
            foreach(EmployeeAI e in employees)e.Motion.SetReducedMotion(value);
            NoteProgress();
        }

        public string TutorialText()
        {
            RestaurantSimulation s=Simulation;
            if(s.TutorialComplete)
            {
                if(s.Economy.Register>0)return "The till has "+s.Economy.Register+" coins to collect.";
                return s.Economy.InRush?"Blossom Rush! Every completed order earns bonus tips.":"Keep the ovens stocked and the dining tables sparkling.";
            }
            if(s.Economy.Served==0)
            {
                if(s.Orders.Stock(0)>0)return "Stay on SERVE to hand pizza to the first guest.";
                if(s.PlayerInventory.Count>0)return "Walk to the pink SERVE pad behind the counter.";
                return "Walk to the mint BAKE pad. The oven bakes pizzas automatically.";
            }
            if(s.Economy.Coins==0&&s.Economy.Register>0)return "Stand on the gold TILL pad to collect your first coins.";
            if(!s.Orders.HasCleanTable)return "Visit a CLEAN pad to reset a used table.";
            if(!s.Upgrades.Has(UpgradeId.CookSpeed))
                return s.Economy.Coins>=25?"Open Upgrades and buy a toastier oven!":"Serve a few more guests for your first oven upgrade.";
            if(employees.Count==0)return "Save coins, then open Team to hire your first helper.";
            return "Five successful guests in a row unlock Cherry Blossom Rush.";
        }

        public void NoteProgress(){progressDirty=true;}
        public void SaveNow(){SaveNow(true);}
        public void SaveNow(bool notify)
        {
            if(save==null||Simulation==null||Audio==null)return;
            bool ok=save.Save(Simulation.Capture(Audio.MusicVolume,Audio.SoundVolume,ReducedMotion));
            if(ok)progressDirty=false;
            if(notify&&UI!=null)UI.Toast(ok?"Progress saved!":"Couldn't save progress. See the log.");
        }
        private void OnApplicationPause(bool paused){if(paused&&initialized)SaveNow(false);}
        private void OnApplicationQuit(){if(initialized)SaveNow(false);}
        private void OnDestroy()
        {
            if(initialized&&Application.isPlaying)SaveNow(false);
            if(navSurface!=null)navSurface.RemoveData();
            Time.timeScale=1f;
        }

        private static string ArgumentValue(string key)
        {
            string[] args=Environment.GetCommandLineArgs();
            for(int i=0;i<args.Length-1;i++)if(args[i]==key)return args[i+1];
            return null;
        }
    }
}
