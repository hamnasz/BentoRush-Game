using NUnit.Framework;

namespace SakuraSlice.Tests
{
    public sealed class RestaurantRuleTests
    {
        [Test]
        public void PizzaTransferIsLimitedAndConserved()
        {
            RestaurantSimulation s=new RestaurantSimulation(new GameRules());
            s.Tick(40);
            Assert.AreEqual(4,s.Production.Ovens[0].Ready);
            Assert.AreEqual(3,s.Production.Collect(0,s.PlayerInventory,10));
            Assert.AreEqual(1,s.Production.Ovens[0].Ready);
            Assert.AreEqual(0,s.Production.Collect(0,s.PlayerInventory,10));
            Assert.AreEqual(3,s.Orders.Deposit(0,s.PlayerInventory));
            Assert.AreEqual(0,s.PlayerInventory.Count);
            Assert.AreEqual(3,s.Orders.Stock(0));
        }

        [Test]
        public void OrderAndTableClaimsAreExclusive()
        {
            RestaurantSimulation s=new RestaurantSimulation(new GameRules());
            s.Tick(9);s.Production.Collect(0,s.PlayerInventory,3);s.Orders.Deposit(0,s.PlayerInventory);
            CustomerOrder first=s.Orders.Join(0,1,0),second=s.Orders.Join(0,1,1);
            s.Orders.SetQueueArrival(first,true);s.Orders.SetQueueArrival(second,true);
            Assert.AreSame(first,s.Orders.TryServe(0,true));
            Assert.IsNull(s.Orders.TryServe(0,true));
            s.Orders.ArriveAtTable(first);
            Assert.AreSame(first,s.Orders.TryClaimWaiter(10));
            Assert.IsNull(s.Orders.TryClaimWaiter(11));
            Assert.IsFalse(s.Orders.Deliver(first,11));
            Assert.IsTrue(s.Orders.Deliver(first,10));
            Assert.IsFalse(s.Orders.Deliver(first,10));
            s.Tick(s.Rules.eatSeconds+.1f);
            Assert.IsTrue(s.Orders.TryClaimCleaning(first.Table,1));
            Assert.IsFalse(s.Orders.TryClaimCleaning(first.Table,2));
            Assert.IsTrue(s.Orders.AdvanceCleaning(first.Table,1,s.Rules.cleanSeconds+.1f));
            Assert.AreEqual(TablePhase.Clean,s.Orders.Tables[first.Table].Phase);
            Assert.AreEqual(10,s.Economy.CollectCoins());
            Assert.AreEqual(0,s.Economy.CollectCoins());
        }

        [Test]
        public void FifthSaleTriggersTimedBlossomRush()
        {
            RestaurantSimulation s=new RestaurantSimulation(new GameRules());
            for(int i=0;i<4;i++)Assert.AreEqual(10,s.Economy.RecordSale(1));
            Assert.IsFalse(s.Economy.InRush);
            Assert.AreEqual(14,s.Economy.RecordSale(1));
            Assert.IsTrue(s.Economy.InRush);
            s.Economy.Tick(30);
            Assert.IsFalse(s.Economy.InRush);
            s.Economy.MissedCustomer();
            Assert.AreEqual(0,s.Economy.Streak);
        }

        [Test]
        public void AllExpandedStationsHaveClearPaths()
        {
            GridNavigator grid=new GridNavigator(true,true,true,true);
            for(int i=0;i<5;i++)
            {
                FloorPoint to=RestaurantLayout.Seat(i);
                var path=grid.FindPath(RestaurantLayout.Entrance,to);
                Assert.IsNotEmpty(path);
                Assert.Less(FloorPoint.Distance(path[path.Count-1],to),.05f);
            }
        }
    }
}
