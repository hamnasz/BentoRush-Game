using System;
using System.IO;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using R = SakuraSlice.RestaurantLayout;

namespace SakuraSlice
{
    public sealed class Walker
    {
        public FloorPoint Pos,Goal;
        public bool Walking,Seated;
        public float Yaw=161,Phase,Weight,Stride;
        public float ActionTime;
        public string Action="";
        public int CarryCount,Style;
        public string Name;
        public GridNavigator Grid;
        private List<FloorPoint> path;
        private int next;
        private bool hasGoal;
        public Walker(FloorPoint position,GridNavigator map){Pos=position;Grid=map;}
        public void PoseAction(string action,float seconds){Action=action;ActionTime=seconds;}
        public void Tick(float dt)
        {
            ActionTime-=dt;if(ActionTime<=0)Action="";
            Weight=Mathf.Lerp(Weight,Walking?1:0,1-Mathf.Exp(-dt*14));
            Walking=false;
        }
        public void Face(float x,float z,float dt)
        {
            if(x*x+z*z<.0002f)return;
            float desired=(float)(Math.Atan2(x,z)*180/Math.PI);
            float difference=desired-Yaw;
            while(difference<-180)difference+=360;
            while(difference>180)difference-=360;
            Yaw+=difference*(1-Mathf.Exp(-dt*17));
        }
        public void Stop(){path=null;hasGoal=false;Walking=false;}
        public void Replan(GridNavigator updated)
        {
            Grid=updated;
            if(!Grid.IsClear(Pos))
            {
                for(int ring=1;ring<12;ring++)
                {
                    for(int step=0;step<32;step++)
                    {
                        float a=step*(float)Math.PI/16;
                        FloorPoint candidate=new FloorPoint(Pos.X+.19f*ring*Mathf.Cos(a),Pos.Z+.19f*ring*Mathf.Sin(a));
                        if(Grid.IsClear(candidate)){Pos=candidate;break;}
                    }
                    if(Grid.IsClear(Pos))break;
                }
            }
            if(hasGoal)Go(Goal,true);
        }
        public bool Go(FloorPoint place,bool force=false)
        {
            if(hasGoal&&!force&&FloorPoint.Distance(place,Goal)<.01f)return true;
            Goal=place;next=0;path=Grid.FindPath(Pos,place);hasGoal=true;
            if(path.Count==0){Stop();return false;}
            return true;
        }
        public bool Navigating {get{return hasGoal&&path!=null&&next<path.Count;}}
        public bool Travel(float dt,float speed)
        {
            if(!hasGoal||path==null)return false;
            float remaining=dt*speed;
            while(next<path.Count&&remaining>0)
            {
                FloorPoint goal=path[next];
                float dx=goal.X-Pos.X,dz=goal.Z-Pos.Z;
                float distance=(float)Math.Sqrt(dx*dx+dz*dz);
                if(distance<.008f){next++;continue;}
                float advance=Math.Min(remaining,distance);
                FloorPoint desired=new FloorPoint(Pos.X+dx/distance*advance,Pos.Z+dz/distance*advance);
                if(!Grid.SegmentClear(Pos,desired))
                {
                    if(!Go(Goal,true))return false;
                    break;
                }
                Pos=desired;Face(dx,dz,dt);
                Gait(advance,speed);remaining-=advance;
                if(advance>=distance-.0001f)next++;
            }
            return next>=path.Count;
        }
        public void Steer(float x,float z,float dt,float speed)
        {
            Stop();
            float distance=(float)Math.Sqrt(x*x+z*z);
            if(distance<.035f)return;
            if(distance>1){x/=distance;z/=distance;}
            Face(x,z,dt);
            int steps=Math.Max(1,(int)Math.Ceiling(speed*dt/.07f));
            float length=speed*dt/steps;
            FloorPoint from=Pos;
            while(steps-->0)
            {
                FloorPoint horizontal=new FloorPoint(Pos.X+x*length,Pos.Z);
                if(Grid.IsClear(horizontal))Pos=horizontal;
                FloorPoint vertical=new FloorPoint(Pos.X,Pos.Z+z*length);
                if(Grid.IsClear(vertical))Pos=vertical;
            }
            Gait(FloorPoint.Distance(Pos,from),speed);
        }
        private void Gait(float distance,float speed)
        {
            if(distance<=.0001f)return;
            Walking=true;
            Stride=Mathf.Clamp(.37f+.06f*speed,.4f,.72f);
            Phase=(Phase+distance/(Stride*2))%1;
        }
    }

    public sealed class Visitor
    {
        public CustomerOrder Order;
        public Walker Body;
        public Visitor(CustomerOrder customer,GridNavigator map)
        {
            Order=customer;Body=new Walker(R.Entrance,map);
            Body.Style=customer.Design%8+1;Body.Yaw=0;
        }
        public bool Update(Cafe cafe,float dt)
        {
            var sim=cafe.Sim;var o=Order;
            Body.Tick(dt);
            Body.Seated=false;Body.CarryCount=0;
            switch(o.Phase)
            {
                case CustomerPhase.Queueing:
                    int offset=sim.Orders.QueueIndex(o);
                    if(offset>=0)
                    {
                        Body.Go(R.Queue(o.Lane,offset));
                        bool near=Body.Travel(dt,sim.Rules.customerSpeed);
                        sim.Orders.SetQueueArrival(o,near);
                        if(near)Body.Face(0,1,dt);
                    }
                    break;
                case CustomerPhase.ToSeat:
                    Body.Go(R.Seat(o.Table));
                    if(!o.NeedsWaiter)Body.CarryCount=o.Quantity;
                    if(Body.Travel(dt,sim.Rules.customerSpeed))sim.Orders.ArriveAtTable(o);
                    break;
                case CustomerPhase.AwaitingWaiter:
                case CustomerPhase.Eating:
                    Body.Seated=true;Body.Face(0,1,dt);break;
                case CustomerPhase.Leaving:
                    Body.Go(R.Exit);
                    if(o.Lane==1&&o.Paid)Body.CarryCount=o.Quantity;
                    if(FloorPoint.Distance(Body.Pos,R.Exit)<1.25f)cafe.OpenDoor();
                    if(Body.Travel(dt,sim.Rules.customerSpeed)){sim.Orders.FinishExit(o);return false;}
                    break;
                case CustomerPhase.Finished:return false;
            }
            return true;
        }
    }

    public sealed class Teammate
    {
        private enum Task { Idle, Bake, Restock, TakePayment, Serve, GetTray, Deliver, Wash }
        private readonly Cafe cafe;
        public readonly Walker Body;
        public readonly UpgradeId Role;
        public readonly InventorySystem Bag=new InventorySystem(2);
        private readonly int id;
        private Task job;
        private int station;
        private float timer;
        private CustomerOrder tray;
        public string Activity {get{return job==Task.Idle?"Ready":job==Task.Bake?"At the oven":job==Task.Restock?"Stocking the counter":
            job==Task.TakePayment?"Banking coins":job==Task.Serve?"Serving guests":job==Task.GetTray?"Picking up orders":job==Task.Deliver?"Delivering pizza":"Cleaning tables";}}
        public Teammate(Cafe cafe,UpgradeId role,FloorPoint start)
        {
            this.cafe=cafe;Role=role;id=(int)role+30;
            Body=new Walker(start,cafe.Grid){Style=9+(int)role-(int)UpgradeId.Chef,Name=CharacterDesign.Employee(role).Name};
        }
        public void Tick(float dt)
        {
            RestaurantSimulation s=cafe.Sim;
            Body.Tick(dt);Body.CarryCount=Bag.Count;
            if(job==Task.Idle)
            {
                timer-=dt;
                if(timer<=0){timer=.22f;Choose(s);}
                return;
            }
            if(!Body.Travel(dt,s.Rules.employeeSpeed))return;
            Body.Face(job==Task.Wash||job==Task.Deliver?1:0,job==Task.Bake?1:-1,dt);
            if(job==Task.Wash)
            {
                Body.PoseAction("wipe",.18f);
                if(s.Orders.AdvanceCleaning(station,id,dt))Finish();
                return;
            }
            timer+=dt;
            if(timer<.28f)return;
            Body.PoseAction("reach",.35f);
            switch(job)
            {
                case Task.Bake: s.Production.Collect(station,Bag,Bag.Free);break;
                case Task.Restock: s.Orders.Deposit(station,Bag);break;
                case Task.TakePayment:cafe.Bank(Body.Pos);break;
                case Task.Serve: s.Orders.TryServe(station,s.Upgrades.Has(UpgradeId.Waiter));break;
                case Task.GetTray:
                    if(tray!=null&&tray.Phase==CustomerPhase.AwaitingWaiter)
                    {
                        Bag.Add(tray.Quantity);
                        Start(Task.Deliver,tray.Table,R.CleanAccess(tray.Table));
                        return;
                    }
                    break;
                case Task.Deliver:
                    if(s.Orders.Deliver(tray,id))cafe.Pop(R.TableCenters[station],"Enjoy!","Mint");
                    Bag.Remove(Bag.Count);tray=null;
                    break;
            }
            Finish();
        }
        private void Choose(RestaurantSimulation s)
        {
            switch(Role)
            {
                case UpgradeId.Chef:
                    if(Bag.Count>0)
                    {
                        int best=-1,score=-1;
                        for(int i=0;i<2;i++)
                        {
                            if(s.Orders.FreeStock(i)<=0)continue;
                            int priority=s.Orders.QueueCount(i)*3+s.Orders.FreeStock(i);
                            if(s.Orders.Front(i)!=null&&s.Orders.Stock(i)<s.Orders.Front(i).Quantity)priority+=10;
                            if(priority>score){score=priority;best=i;}
                        }
                        if(best>=0)Start(Task.Restock,best,R.CounterAccess[best]);
                        return;
                    }
                    int oven=-1;
                    for(int i=0;i<2;i++)
                        if(s.Production.Ovens[i].Ready>0&&(oven<0||s.Production.Ovens[i].Ready>s.Production.Ovens[oven].Ready))oven=i;
                    if(oven>=0)Start(Task.Bake,oven,R.OvenAccess[oven]);
                    break;
                case UpgradeId.Cashier:
                    if(s.Economy.Register>0)Start(Task.TakePayment,0,R.Register);
                    else for(int i=0;i<2;i++)if(s.Orders.CanServe(i)){Start(Task.Serve,i,R.CounterAccess[i]);break;}
                    break;
                case UpgradeId.Waiter:
                    tray=s.Orders.TryClaimWaiter(id);
                    if(tray!=null)Start(Task.GetTray,0,R.CounterAccess[0]);
                    break;
                case UpgradeId.Cleaner:
                    foreach(TableSlot table in s.Orders.Tables)
                        if(table.Phase==TablePhase.Dirty&&s.Orders.TryClaimCleaning(table.Index,id))
                        {Start(Task.Wash,table.Index,R.CleanAccess(table.Index));break;}
                    break;
            }
        }
        private void Start(Task newJob,int index,FloorPoint point)
        {
            station=index;job=newJob;timer=0;
            if(!Body.Go(point,true))
            {
                if(job==Task.Wash)cafe.Sim.Orders.ReleaseCleaning(station,id);
                if(tray!=null)cafe.Sim.Orders.ReleaseWaiter(tray,id);
                Finish();
            }
        }
        private void Finish(){job=Task.Idle;timer=.13f;Body.Stop();}
    }

    public sealed class Popup
    {
        public FloorPoint Spot;
        public float Life=1.55f;
        public string Text,Tint;
    }
    public sealed class FlyingPie
    {
        public Vector3 From,To;
        public float Age;
        public bool ToHand;
    }
    public enum Station { None, Oven, Counter, Till, Clean }

    public class Cafe
    {
        public readonly RestaurantSimulation Sim;
        public GridNavigator Grid;
        public readonly Walker Player;
        public readonly List<Visitor> Guests=new List<Visitor>();
        public readonly List<Teammate> Team=new List<Teammate>();
        public readonly List<Popup> Bubbles=new List<Popup>();
        public readonly List<FlyingPie> Arcs=new List<FlyingPie>();
        public readonly string SavePath;
        public Action<string> Sound;
        public float Music,Effects,Clock,DoorOpen,LastUpgrade=-10,LastSale=-10,LastStep,LastSave;
        public bool Still,Started,WorldChanged=true,IsQA;
        public string Banner="",ActionText="";
        public float BannerRemaining,Progress;
        public Station Current;
        public int Index=-1,CustomerIndex;
        public bool HasWalkTarget;
        public FloorPoint WalkTarget;
        public float SteeringX,SteeringZ;
        public bool Run;
        public bool UseOverlay;
        public float LastRegisterTime=-10;
        public event Action OnRoomChanged;
        private float spawnAt=.25f,doorUntil=0,interaction;
        private const int Human=1;
        private int lastJob=-1;
        private readonly JavaScriptSerializer json=new JavaScriptSerializer();

        public Cafe(string path,bool fresh)
        {
            SavePath=path;
            ProgressData data=null;bool recovered=false;
            if(!fresh&&SaveFile.TryRead<ProgressData>(path,Decode,out data,out recovered)&&recovered)Message("Restored your backup save");
            if(data==null)data=new ProgressData();
            Sim=new RestaurantSimulation(new GameRules(),data);
            Music=data.musicVolume;Effects=data.soundVolume;Still=data.reducedMotion;
            RebuildGrid();
            Player=new Walker(RestaurantLayout.Start,Grid){Style=0};
            Player.CarryCount=Sim.PlayerInventory.Count;
            Sim.Economy.RushStarted+=delegate {Message("Cherry Blossom Rush!  +4 per sale");Play("rush");};
            Sim.Orders.Served+=delegate(CustomerOrder order)
            {
                Play("serve");LastSale=Clock;
                Pop(R.CounterCenters[order.Lane],"+"+order.PaidAmount+"  in till","Gold");
                if(order.Lane==1)Pop(R.CounterAccess[1],"Thank you!","Mint");
            };
            Sim.Orders.DepartedUnserved+=delegate(CustomerOrder order){Play("impatient");};
            Sim.Orders.TableCleaned+=delegate(int i){Pop(R.TableCenters[i],"Fresh!","Mint");Play("clean");};
            Sim.Upgrades.Purchased+=Purchased;
            foreach(UpgradeDefinition u in UpgradeManager.Catalog)
                if(u.IsEmployee&&Sim.Upgrades.Has(u.Id))Hire(u.Id);
            AddVisitor();
            spawnAt=Sim.Rules.customerInterval;
        }
        private ProgressData Decode(string raw)
        {
            if(!raw.Contains("\"version\""))throw new FormatException("Unknown save data");
            ProgressData p=json.Deserialize<ProgressData>(raw);if(p!=null)p.Validate();return p;
        }
        public bool Save()
        {
            if(!Started&&Clock<=0)return true;
            try
            {
                ProgressData data=Sim.Capture(Music,Effects,Still);
                foreach(Teammate employee in Team)
                {
                    if(employee.Role!=UpgradeId.Chef||employee.Bag.Count==0)continue;
                    int extra=employee.Bag.Count;
                    for(int i=0;i<2&&extra>0;i++)
                    {
                        if(!Sim.Production.Ovens[i].Enabled)continue;
                        int restored=Math.Min(extra,Sim.Rules.ovenQueue-data.ovenReady[i]);
                        data.ovenReady[i]+=restored;extra-=restored;
                    }
                    for(int i=0;i<2&&extra>0;i++)
                    {
                        if(!Sim.Orders.LaneEnabled(i))continue;
                        int deposited=Math.Min(extra,Sim.Rules.counterCapacity-data.counterStock[i]);
                        data.counterStock[i]+=deposited;extra-=deposited;
                    }
                }
                SaveFile.Write(SavePath,json.Serialize(data));LastSave=Clock;return true;
            }
            catch(Exception ex){Message("Save unavailable • "+ex.Message);return false;}
        }
        public void Play(string clip){if(Sound!=null)Sound(clip);}
        public void Message(string text){BannerRemaining=2.4f;Banner=text;}
        public void Pop(FloorPoint p,string text,string color){Bubbles.Add(new Popup{Spot=p,Text=text,Tint=color});}
        public void OpenDoor(){doorUntil=Clock+1.9f;}
        public void Bank(FloorPoint at)
        {
            int coins=Sim.Economy.CollectCoins();
            if(coins>0){LastRegisterTime=Clock;Pop(at,"+"+coins+" coins","Gold");Play("coin");Save();}
        }
        public FloorPoint Guide(out string hint)
        {
            var s=Sim;
            var order=s.Orders.Front(0);
            if(s.Economy.Register>0&&!s.Upgrades.Has(UpgradeId.Cashier))
            {hint="Collect your coins at the till";return R.Register;}
            if(!s.Orders.HasCleanTable)
            {
                foreach(TableSlot table in s.Orders.Tables)
                    if(table.Phase==TablePhase.Dirty||table.Phase==TablePhase.Cleaning)
                    {hint="Clean a used table";return R.CleanAccess(table.Index);}
            }
            int needed=order==null?1:order.Quantity;
            if(s.Orders.Stock(0)>=needed&&order!=null&&s.Orders.HasCleanTable)
            {hint="Serve your next guest";return R.CounterAccess[0];}
            if(s.PlayerInventory.Count>0&&s.Orders.FreeStock(0)>0)
            {hint="Bring pizzas to the counter";return R.CounterAccess[0];}
            foreach(TableSlot t in s.Orders.Tables)
                if(t.Phase==TablePhase.Dirty)
                {hint="Clean a used table";return R.CleanAccess(t.Index);}
            hint="Pick up pizza at the oven";
            return R.OvenAccess[s.Production.Ovens[1].Ready>s.Production.Ovens[0].Ready?1:0];
        }

        private void Purchased(UpgradeId id)
        {
            UpgradeDefinition entry=UpgradeManager.Catalog[(int)id];
            if(entry.IsEmployee)Hire(id);
            else if(id==UpgradeId.ExtraTable||id==UpgradeId.SecondOven||id==UpgradeId.Expansion||
                    id==UpgradeId.Takeaway||id==UpgradeId.Decor)
            {
                RebuildGrid();WorldChanged=true;
                if(OnRoomChanged!=null)OnRoomChanged();
            }
            Play("upgrade");LastUpgrade=Clock;Player.PoseAction("cheer",.93f);
            Message(entry.Name+"  •  "+(entry.IsEmployee?"Welcome!":"Unlocked!"));
            Sim.TutorialComplete=true; Save();
        }
        private void Hire(UpgradeId role)
        {
            FloorPoint p=new FloorPoint(1.8f+.52f*Team.Count,4.3f);
            if(!Grid.IsClear(p))p=R.Start;
            var worker=new Teammate(this,role,p);
            worker.Body.PoseAction("cheer",.86f);
            Team.Add(worker);
        }
        private void RebuildGrid()
        {
            var u=Sim.Upgrades;
            Grid=new GridNavigator(u.Has(UpgradeId.SecondOven),u.Has(UpgradeId.ExtraTable),u.Has(UpgradeId.Takeaway),u.Has(UpgradeId.Expansion));
            if(Player!=null)Player.Replan(Grid);
            foreach(Visitor guest in Guests)guest.Body.Replan(Grid);
            foreach(Teammate staff in Team)staff.Body.Replan(Grid);
        }
        private void AddVisitor()
        {
            int lane=Sim.Orders.TakeawayOpen&&CustomerIndex%3==2?1:0;
            int quantity=Sim.Economy.Served>=7&&CustomerIndex%4==2?2:1;
            CustomerOrder order=Sim.Orders.Join(lane,quantity,CustomerIndex,CustomerIndex<3?1.6f:1.0f);
            if(order==null&&Sim.Orders.TakeawayOpen)order=Sim.Orders.Join(1-lane,quantity,CustomerIndex);
            if(order==null)return;
            Guests.Add(new Visitor(order,Grid));CustomerIndex++;OpenDoor();
            if(Clock>.2f)Play("door");
        }
        public void Walk(FloorPoint pos)
        {
            Started=true;
            HasWalkTarget=Player.Go(pos,true);
            WalkTarget=pos;
        }
        public void CancelWalk(){HasWalkTarget=false;Player.Stop();}
        public void Tick(float dt)
        {
            Clock+=dt;Time.time=Clock;
            if(Started)Sim.Tick(dt);else Sim.Production.Tick(dt);
            DoorOpen=Mathf.Lerp(DoorOpen,Clock<doorUntil?1:0,1-Mathf.Exp(-dt*8));
            if(Started&&Clock>=spawnAt){AddVisitor();spawnAt=Clock+Sim.Rules.customerInterval;}
            Player.Tick(dt);
            float rate=(Run?Sim.Rules.runSpeed:Sim.Rules.walkSpeed)*Sim.Rules.MovementMultiplier(Sim.Upgrades.Level(UpgradeId.Movement));
            if(SteeringX*SteeringX+SteeringZ*SteeringZ>.01f)
            {
                Started=true;HasWalkTarget=false;
                Player.Steer(SteeringX,SteeringZ,dt,rate);
            }
            else if(HasWalkTarget&&Player.Travel(dt,rate))HasWalkTarget=false;
            if(Player.Walking)
            {
                LastStep+=dt;
                if(LastStep>(Run?.26f:.33f)){LastStep=0;Play("step"+((int)(Clock*4)%3));}
            }
            Interact(dt);
            for(int i=Guests.Count-1;i>=0;i--)if(!Guests[i].Update(this,dt))Guests.RemoveAt(i);
            foreach(Teammate e in Team)e.Tick(dt);
            Player.CarryCount=Sim.PlayerInventory.Count;
            for(int i=0;i<2;i++)
                if(Sim.Production.Ovens[i].Enabled&&Sim.Production.Ovens[i].Ready>0&&Sim.Production.Ovens[i].Elapsed<dt&&
                   Sim.Production.Ovens[i].Ready<Sim.Rules.ovenQueue)Play("oven");
            if(Started&&Clock-LastSave>=7)Save();
            BannerRemaining=Math.Max(0,BannerRemaining-dt);
            for(int i=Bubbles.Count-1;i>=0;i--){Bubbles[i].Life-=dt;if(Bubbles[i].Life<=0)Bubbles.RemoveAt(i);}
            for(int i=Arcs.Count-1;i>=0;i--){Arcs[i].Age+=dt;if(Arcs[i].Age>.27f)Arcs.RemoveAt(i);}
        }
        private bool Near(FloorPoint place,ref float distance)
        {
            float d=FloorPoint.Distance(Player.Pos,place);if(d>=distance)return false;distance=d;return true;
        }
        private void Interact(float dt)
        {
            var s=Sim;
            Station nearest=Station.None;int selected=-1;float distance=.93f;
            for(int i=0;i<2;i++)
            {
                if(s.Production.Ovens[i].Enabled&&Near(R.OvenAccess[i],ref distance)){nearest=Station.Oven;selected=i;}
                if(s.Orders.LaneEnabled(i)&&Near(R.CounterAccess[i],ref distance)){nearest=Station.Counter;selected=i;}
            }
            if(Near(R.Register,ref distance)){nearest=Station.Till;selected=0;}
            foreach(TableSlot t in s.Orders.Tables)
            {
                if((t.Phase==TablePhase.Dirty||t.Phase==TablePhase.Cleaning)&&Near(R.CleanAccess(t.Index),ref distance))
                {nearest=Station.Clean;selected=t.Index;}
            }
            if(Current!=nearest||Index!=selected)
            {
                if(Current==Station.Clean)s.Orders.ReleaseCleaning(Index,Human);
                Current=nearest;Index=selected;interaction=0;lastJob=-1;
            }
            ActionText="";Progress=0;
            if(nearest==Station.None)return;
            if(nearest==Station.Clean)
            {
                if(!s.Orders.TryClaimCleaning(selected,Human)){ActionText="Yuzu is cleaning";return;}
                Player.PoseAction("wipe",.15f);
                s.Orders.AdvanceCleaning(selected,Human,dt);
                ActionText="Cleaning table";Progress=s.Orders.Tables[selected].CleanProgress;
                return;
            }
            int job=0;
            float seconds=.24f;
            if(nearest==Station.Oven)
            {
                if(s.PlayerInventory.Free==0)ActionText="Stack full";
                else if(s.Production.Ovens[selected].Ready<=0)ActionText="Baking  •  "+
                    Math.Max(1,(int)Math.Ceiling((1-s.Production.Progress(selected))*s.Production.Period))+"s";
                else {job=1;ActionText="Picking up";seconds=s.Rules.pickupSeconds;}
                Player.Face(0,1,dt);
            }
            else if(nearest==Station.Counter)
            {
                if(s.Orders.CanServe(selected)){job=2;ActionText="Serving";seconds=s.Rules.serveSeconds;}
                else if(s.PlayerInventory.Count>0&&s.Orders.FreeStock(selected)>0){job=3;ActionText="Stocking";}
                else if(selected==0&&!s.Orders.HasCleanTable)ActionText="Tables full";
                else ActionText=s.Orders.Stock(selected)==0?"Bring a pizza":"Waiting for a guest";
                Player.Face(0,-1,dt);
            }
            else if(s.Economy.Register>0){job=4;ActionText="Collecting coins";}
            else ActionText="Till empty";
            if(lastJob!=job){lastJob=job;interaction=0;}
            if(job==0)return;
            interaction+=dt;
            Progress=interaction/seconds;
            if(interaction<seconds)return;
            interaction=0;Progress=0;
            if(job==1&&s.Production.Collect(selected,s.PlayerInventory)>0)
            {
                FloorPoint bake=R.OvenCenters[selected];
                Flight(new Vector3(bake.X,1.72f,bake.Z-.6f),Vector3.zero,true);
                Player.PoseAction("reach",.29f);
                Play("pickup"+(s.PlayerInventory.Count%3));
            }
            if(job==2&&s.Orders.TryServe(selected,s.Upgrades.Has(UpgradeId.Waiter))!=null)Player.PoseAction("reach",.37f);
            if(job==3&&s.Orders.Deposit(selected,s.PlayerInventory,1)>0)
            {
                FloorPoint counter=R.CounterCenters[selected];
                Flight(new Vector3(Player.Pos.X,1.05f,Player.Pos.Z),new Vector3(counter.X-.55f,1.47f,counter.Z),false);
                Player.PoseAction("reach",.34f);Play("pickup0");
            }
            if(job==4)Bank(R.Register);
        }
        private void Flight(Vector3 from,Vector3 to,bool hand)
        {if(!Still)Arcs.Add(new FlyingPie{From=from,To=to,ToHand=hand});}
    }
}
