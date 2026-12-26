using UnityEngine;

namespace SakuraSlice
{
    public sealed class CustomerAI : MonoBehaviour
    {
        private RestaurantManager restaurant;
        private NavigationMover mover;
        private ChibiMotion motion;
        private OrderBubble bubble;
        private CustomerPhase previous=(CustomerPhase)(-1);
        private bool departing;
        public CustomerOrder Order { get; private set; }
        public ChibiMotion Motion { get { return motion; } }

        public void Initialize(RestaurantManager manager,CustomerOrder order)
        {
            restaurant=manager;Order=order;
            motion=ChibiMotion.Create(manager.Art,transform,CharacterDesign.Customer(order.Design),2);
            motion.SetReducedMotion(manager.ReducedMotion);
            bubble=OrderBubble.Create(manager.Art,transform);
            mover=new NavigationMover(transform,manager,manager.Simulation.Rules.customerSpeed,
                30+order.Id%48);
        }

        public bool Tick(float dt)
        {
            CustomerPhase phase=Order.Phase;
            if(phase!=previous)
            {
                if(phase==CustomerPhase.Leaving)
                {
                    motion.SetSeated(false);
                    departing=true;
                }
                else if(phase==CustomerPhase.ToSeat)motion.Act(ChibiAction.Pickup,.35f);
                previous=phase;
            }
            switch(phase)
            {
                case CustomerPhase.Queueing:
                    int place=restaurant.Simulation.Orders.QueueIndex(Order);
                    if(place>=0)
                    {
                        mover.SetTarget(RestaurantLayout.Queue(Order.Lane,place));
                        bool arrived=mover.Tick(dt);
                        restaurant.Simulation.Orders.SetQueueArrival(Order,arrived);
                        if(arrived)mover.Face(Vector3.forward,dt);
                    }
                    break;
                case CustomerPhase.ToSeat:
                    mover.SetTarget(RestaurantLayout.Seat(Order.Table));
                    if(mover.Tick(dt))restaurant.Simulation.Orders.ArriveAtTable(Order);
                    break;
                case CustomerPhase.AwaitingWaiter:
                case CustomerPhase.Eating:
                    mover.Stop();mover.Face(Vector3.forward,dt);motion.SetSeated(true);
                    break;
                case CustomerPhase.Leaving:
                    mover.SetTarget(RestaurantLayout.Exit);
                    if(mover.Tick(dt))
                    {
                        restaurant.PulseDoor();
                        restaurant.Simulation.Orders.FinishExit(Order);
                        return false;
                    }
                    break;
                case CustomerPhase.Finished:return false;
            }
            bool carrying=Order.Paid&&(phase==CustomerPhase.ToSeat&&!Order.NeedsWaiter||
                phase==CustomerPhase.Leaving&&Order.Lane==1);
            motion.SetStack(carrying?Order.Quantity:0);
            motion.SetMood(Order.Mood(restaurant.Simulation.Economy.InRush));
            bubble.Refresh(Order,restaurant.Simulation.Economy.InRush);
            if(departing&&Vector3.Distance(transform.position,ArtPalette.World(RestaurantLayout.Exit))<1.8f)
            { restaurant.View.PulseDoor(Time.time);departing=false; }
            return true;
        }

        public void Repath(){mover.Repath();}
    }
}
