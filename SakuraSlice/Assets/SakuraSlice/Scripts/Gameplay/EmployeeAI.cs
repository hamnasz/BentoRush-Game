using UnityEngine;

namespace SakuraSlice
{
    public sealed class EmployeeAI : MonoBehaviour
    {
        private enum Job { Idle,Oven,Stock,Serve,Register,WaiterPickup,WaiterDelivery,Clean }
        private RestaurantManager restaurant;
        private NavigationMover mover;
        private ChibiMotion motion;
        private InventorySystem inventory;
        private CustomerOrder assignedOrder;
        private Job job;
        private int target,owner;
        private float workTimer,chooseTimer;
        private bool startedWork;
        public UpgradeId Role { get; private set; }
        public ChibiMotion Motion { get { return motion; } }
        public int Carried { get { return inventory.Count; } }
        public string Activity { get; private set; }

        public void Initialize(RestaurantManager manager,UpgradeId role,int ownerId)
        {
            restaurant=manager;Role=role;owner=ownerId;
            inventory=new InventorySystem(2);
            CharacterDesign design=CharacterDesign.Employee(role);
            motion=ChibiMotion.Create(manager.Art,transform,design,2);
            motion.SetReducedMotion(manager.ReducedMotion);
            Transform badge=manager.Art.Group("Employee name",transform,new Vector3(0,2.19f,0));
            badge.gameObject.AddComponent<Billboard>();
            manager.Art.Shape("Employee name backing",manager.Art.Mesh("Quad"),
                manager.Art.Textured("Panel",new Color(1,.95f,.89f,.93f)),badge,new Vector3(0,0,.01f),new Vector3(.87f,.27f,1));
            manager.Art.Text("Employee name",badge,new Vector3(0,0,-.017f),design.Name,.060f,ArtPalette.ColorOf("Ink"));
            mover=new NavigationMover(transform,manager,manager.Simulation.Rules.employeeSpeed,10+(int)role);
            Activity="Ready";
        }

        public void Tick(float dt)
        {
            motion.SetStack(inventory.Count);
            if(job==Job.Idle)
            {
                chooseTimer-=dt;
                if(chooseTimer>0)return;
                chooseTimer=.25f;
                ChooseJob();
                return;
            }
            if(!mover.Tick(dt))return;
            FaceStation(dt);
            if(!startedWork)
            {
                startedWork=true;
                motion.Act(job==Job.Clean?ChibiAction.Clean:job==Job.Serve||job==Job.WaiterDelivery?ChibiAction.Serve:ChibiAction.Pickup,
                    job==Job.Clean?restaurant.Simulation.Rules.cleanSeconds:.4f);
            }
            if(job==Job.Clean)
            {
                if(restaurant.Simulation.Orders.AdvanceCleaning(target,owner,dt))
                {restaurant.NoteProgress();EndJob();}
                return;
            }
            workTimer+=dt;
            if(workTimer<.38f)return;
            CompleteJob();
        }

        private void ChooseJob()
        {
            RestaurantSimulation s=restaurant.Simulation;
            switch(Role)
            {
                case UpgradeId.Chef:
                    if(inventory.Count>0)
                    {
                        int lane=SelectStockLane(s);
                        if(lane>=0)Begin(Job.Stock,lane,RestaurantLayout.CounterAccess[lane],"Stocking pizza");
                        return;
                    }
                    int oven=-1;float best=float.MaxValue;
                    for(int i=0;i<s.Production.Ovens.Length;i++)
                    {
                        if(!s.Production.Ovens[i].Enabled||s.Production.Ovens[i].Ready==0)continue;
                        float distance=Distance(RestaurantLayout.OvenAccess[i]);
                        if(distance<best){best=distance;oven=i;}
                    }
                    if(oven>=0)Begin(Job.Oven,oven,RestaurantLayout.OvenAccess[oven],"Collecting baked pizza");
                    break;
                case UpgradeId.Cashier:
                    if(s.Economy.Register>0)Begin(Job.Register,0,RestaurantLayout.Register,"Collecting till coins");
                    else
                    {
                        int lane=s.Orders.CanServe(0)?0:s.Orders.CanServe(1)?1:-1;
                        if(lane>=0)Begin(Job.Serve,lane,RestaurantLayout.CounterAccess[lane],"Serving guests");
                    }
                    break;
                case UpgradeId.Waiter:
                    assignedOrder=s.Orders.TryClaimWaiter(owner);
                    if(assignedOrder!=null)Begin(Job.WaiterPickup,0,RestaurantLayout.CounterAccess[0],"Picking up paid order");
                    break;
                case UpgradeId.Cleaner:
                    int dirty=-1;float nearest=float.MaxValue;
                    foreach(TableSlot table in s.Orders.Tables)
                    {
                        if(table.Phase!=TablePhase.Dirty)continue;
                        float d=Distance(RestaurantLayout.CleanAccess(table.Index));
                        if(d<nearest){nearest=d;dirty=table.Index;}
                    }
                    if(dirty>=0&&s.Orders.TryClaimCleaning(dirty,owner))
                        Begin(Job.Clean,dirty,RestaurantLayout.CleanAccess(dirty),"Cleaning a table");
                    break;
            }
        }

        private int SelectStockLane(RestaurantSimulation s)
        {
            int best=-1;int score=-1000;
            for(int i=0;i<2;i++)
            {
                if(s.Orders.FreeStock(i)<=0)continue;
                CustomerOrder front=s.Orders.Front(i);
                int candidate=s.Orders.FreeStock(i)+s.Orders.QueueCount(i)*3+(front!=null&&s.Orders.Stock(i)<front.Quantity?12:0);
                if(candidate>score){best=i;score=candidate;}
            }
            return best;
        }

        private void CompleteJob()
        {
            RestaurantSimulation s=restaurant.Simulation;
            switch(job)
            {
                case Job.Oven:
                    if(s.Production.Collect(target,inventory,inventory.Free)>0)
                    {
                        restaurant.Audio.Pickup();
                        restaurant.Effects.PizzaArc(ArtPalette.World(RestaurantLayout.OvenCenters[target])+Vector3.up*1.2f,
                            motion.CarryAnchor.position,motion.CarryAnchor);
                    }
                    break;
                case Job.Stock:
                    if(s.Orders.Deposit(target,inventory)>0)
                    {
                        restaurant.Audio.Play("pickup0",.38f);
                        restaurant.Effects.PizzaArc(motion.CarryAnchor.position,ArtPalette.World(RestaurantLayout.CounterCenters[target])+Vector3.up*1.37f);
                    }
                    break;
                case Job.Serve:s.Orders.TryServe(target,s.Upgrades.Has(UpgradeId.Waiter));break;
                case Job.Register:restaurant.CollectRegister(transform.position);break;
                case Job.WaiterPickup:
                    if(assignedOrder!=null&&assignedOrder.Phase==CustomerPhase.AwaitingWaiter)
                    {
                        inventory.Add(assignedOrder.Quantity);
                        Begin(Job.WaiterDelivery,assignedOrder.Table,RestaurantLayout.CleanAccess(assignedOrder.Table),"Delivering to table");
                        return;
                    }
                    break;
                case Job.WaiterDelivery:
                    if(s.Orders.Deliver(assignedOrder,owner))
                    {
                        inventory.Remove(inventory.Count);
                        restaurant.Audio.Play("happy",.55f);
                        restaurant.Effects.Label(ArtPalette.World(RestaurantLayout.TableCenters[target])+Vector3.up*1.75f,"Enjoy!","Berry");
                    }
                    assignedOrder=null;break;
            }
            restaurant.NoteProgress();
            EndJob();
        }

        private void Begin(Job next,int index,FloorPoint point,string description)
        {
            job=next;target=index;Activity=description;
            startedWork=false;workTimer=0;
            mover.SetTarget(point,true);
        }
        private void EndJob()
        {
            job=Job.Idle;Activity="Ready";chooseTimer=.12f;
            mover.Stop();startedWork=false;workTimer=0;
        }
        private void FaceStation(float dt)
        {
            FloorPoint place=job==Job.Oven?RestaurantLayout.OvenCenters[target]:
                job==Job.Clean||job==Job.WaiterDelivery?RestaurantLayout.TableCenters[target]:
                job==Job.Register?RestaurantLayout.CounterCenters[0]:RestaurantLayout.CounterCenters[job==Job.WaiterPickup?0:target];
            mover.Face(ArtPalette.World(place)-transform.position,dt);
        }
        private float Distance(FloorPoint point){return Vector3.Distance(transform.position,ArtPalette.World(point));}
        public void Repath(){mover.Repath();}
        private void OnDestroy()
        {
            if(restaurant==null||restaurant.Simulation==null)return;
            if(job==Job.Clean)restaurant.Simulation.Orders.ReleaseCleaning(target,owner);
            if(assignedOrder!=null)restaurant.Simulation.Orders.ReleaseWaiter(assignedOrder,owner);
        }
    }
}
