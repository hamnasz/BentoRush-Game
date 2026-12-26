using UnityEngine;

namespace SakuraSlice
{
    public sealed class InteractionSystem
    {
        private enum Task { None, Pick, Deposit, Serve, Till, Clean }
        private const int PlayerOwner=1;
        private readonly RestaurantManager restaurant;
        private Task current;
        private int index=-1;
        private float elapsed;
        private StationMarker marker;

        public InteractionSystem(RestaurantManager restaurant){this.restaurant=restaurant;}

        public void Tick(float dt)
        {
            RestaurantSimulation sim=restaurant.Simulation;
            Vector3 player=restaurant.Player.transform.position;
            Task task=Task.None;
            int target=-1;
            float nearest=.96f;
            StationMarker pad=null;
            string prompt="";
            for(int i=0;i<2;i++)
            {
                if(sim.Production.Ovens[i].Enabled&&Near(player,RestaurantLayout.OvenAccess[i],ref nearest))
                {
                    target=i;pad=restaurant.View.OvenPads[i];
                    if(sim.PlayerInventory.Free==0){task=Task.None;prompt="Stack full · head to SERVE";}
                    else if(sim.Production.Ovens[i].Ready==0){task=Task.None;prompt="Baking a fresh pizza…";}
                    else {task=Task.Pick;prompt="Picking up fresh pizza";}
                }
                if(sim.Orders.LaneEnabled(i)&&Near(player,RestaurantLayout.CounterAccess[i],ref nearest))
                {
                    target=i;pad=restaurant.View.CounterPads[i];
                    if(sim.Orders.CanServe(i)){task=Task.Serve;prompt="Serving a waiting guest";}
                    else if(sim.PlayerInventory.Count>0&&sim.Orders.FreeStock(i)>0){task=Task.Deposit;prompt="Stocking the serving counter";}
                    else
                    {
                        task=Task.None;
                        prompt=i==0&&!sim.Orders.HasCleanTable?"Clean a table to welcome more guests":
                            sim.Orders.Stock(i)>0?"Fresh pizza is ready · waiting for a guest":"Bring pizza from the oven";
                    }
                }
            }
            if(Near(player,RestaurantLayout.Register,ref nearest))
            {
                target=0;pad=restaurant.View.TillPad;
                task=sim.Economy.Register>0?Task.Till:Task.None;
                prompt=task==Task.Till?"Collecting "+sim.Economy.Register+" coins":"The till is empty";
            }
            for(int i=0;i<sim.Orders.Tables.Length;i++)
            {
                TableSlot table=sim.Orders.Tables[i];
                if(table.Phase!=TablePhase.Dirty&&table.Phase!=TablePhase.Cleaning)continue;
                if(!Near(player,RestaurantLayout.CleanAccess(i),ref nearest))continue;
                target=i;pad=restaurant.View.CleanPads[i];
                bool claimed=table.Phase==TablePhase.Cleaning&&table.CleanerId!=PlayerOwner;
                task=claimed?Task.None:Task.Clean;
                prompt=claimed?"Yuzu is cleaning this table":"Wiping the table clean";
            }
            if(task!=current||index!=target||pad!=marker)
            {
                Release();
                current=task;index=target;marker=pad;elapsed=0;
                if(current==Task.Clean&&!sim.Orders.TryClaimCleaning(index,PlayerOwner))current=Task.None;
            }
            if(marker==null)
            {
                restaurant.UI.SetInteraction("",0);
                return;
            }
            if(current==Task.None)
            {
                marker.SetFocus(true);
                restaurant.UI.SetInteraction(prompt,0);
                return;
            }
            float duration=Duration(sim);
            elapsed+=dt;
            float progress=Mathf.Clamp01(elapsed/duration);
            if(current==Task.Clean)
            {
                restaurant.Player.Motion.Act(ChibiAction.Clean,.50f);
                bool completed=sim.Orders.AdvanceCleaning(index,PlayerOwner,dt);
                if(completed){elapsed=0;current=Task.None;progress=0;restaurant.NoteProgress();}
                else progress=sim.Orders.Tables[index].CleanProgress;
            }
            else if(elapsed>=duration)
            {
                Perform(sim);
                elapsed=0;progress=0;
            }
            marker.SetFocus(true,progress);
            restaurant.UI.SetInteraction(prompt,progress);
        }

        private void Perform(RestaurantSimulation sim)
        {
            Vector3 player=restaurant.Player.transform.position;
            if(current==Task.Pick)
            {
                if(sim.Production.Collect(index,sim.PlayerInventory)==0)return;
                restaurant.Player.Motion.Act(ChibiAction.Pickup,.32f);
                restaurant.Audio.Pickup();
                restaurant.Effects.PizzaArc(ArtPalette.World(RestaurantLayout.OvenCenters[index])+Vector3.up*1.20f,
                    player+Vector3.up,restaurant.Player.Motion.CarryAnchor);
                restaurant.Player.Motion.SetStack(sim.PlayerInventory.Count);
            }
            else if(current==Task.Deposit)
            {
                if(sim.Orders.Deposit(index,sim.PlayerInventory,1)==0)return;
                restaurant.Player.Motion.Act(ChibiAction.Serve,.34f);
                restaurant.Audio.Pickup();
                restaurant.Effects.PizzaArc(restaurant.Player.Motion.CarryAnchor.position,
                    ArtPalette.World(RestaurantLayout.CounterCenters[index])+Vector3.up*1.42f);
                restaurant.Player.Motion.SetStack(sim.PlayerInventory.Count);
            }
            else if(current==Task.Serve)
            {
                if(sim.Orders.TryServe(index,sim.Upgrades.Has(UpgradeId.Waiter))!=null)
                    restaurant.Player.Motion.Act(ChibiAction.Serve,.42f);
            }
            else if(current==Task.Till)restaurant.CollectRegister(player);
            restaurant.NoteProgress();
        }

        private float Duration(RestaurantSimulation sim)
        {
            if(current==Task.Pick)return sim.Rules.pickupSeconds;
            if(current==Task.Serve)return sim.Rules.serveSeconds;
            if(current==Task.Clean)return sim.Rules.cleanSeconds;
            return current==Task.Till?.24f:.24f;
        }

        private static bool Near(Vector3 player,FloorPoint point,ref float nearest)
        {
            float x=player.x-point.X,z=player.z-point.Z,distance=Mathf.Sqrt(x*x+z*z);
            if(distance>=nearest)return false;
            nearest=distance;return true;
        }

        private void Release()
        {
            if(current==Task.Clean)restaurant.Simulation.Orders.ReleaseCleaning(index,PlayerOwner);
            if(marker!=null)marker.SetFocus(false);
        }
    }
}
