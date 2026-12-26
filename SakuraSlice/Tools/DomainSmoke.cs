using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Web.Script.Serialization;
using SakuraSlice;

internal static class DomainSmoke
{
    private static int checks;

    private static void Assert(bool condition, string description)
    {
        if (!condition) throw new Exception("FAIL: " + description);
        checks++;
        Console.WriteLine("PASS " + description);
    }

    private static void CheckRoute(GridNavigator grid, FloorPoint from, FloorPoint to)
    {
        List<FloorPoint> route = grid.FindPath(from, to);
        if (route.Count == 0 || FloorPoint.Distance(route[route.Count - 1], to) > 0.05f)
            throw new Exception("Route cannot reach " + to + " from " + from);
        FloorPoint previous = from;
        foreach (FloorPoint point in route)
        {
            if (!grid.SegmentClear(previous, point))
                throw new Exception("Route crosses inflated furniture: " + previous + " -> " + point);
            previous = point;
        }
    }

    private static int ServeOne(RestaurantSimulation sim, int lane, bool waiter)
    {
        CustomerOrder order = sim.Orders.Join(lane, 1, sim.Economy.Served);
        if (order == null) throw new Exception("Test customer could not enter");
        sim.Orders.SetQueueArrival(order, true);
        sim.Tick(sim.Production.Period + 0.01f);
        sim.Production.Collect(0, sim.PlayerInventory);
        sim.Orders.Deposit(lane, sim.PlayerInventory);
        if (sim.Orders.TryServe(lane, waiter) != order) throw new Exception("Service failed");
        if (lane == 0)
        {
            sim.Orders.ArriveAtTable(order);
            if (waiter)
            {
                if (sim.Orders.TryClaimWaiter(91) != order || !sim.Orders.Deliver(order, 91))
                    throw new Exception("Waiter failed");
            }
            sim.Tick(sim.Rules.eatSeconds + 0.01f);
            if (!sim.Orders.TryClaimCleaning(order.Table, 1) ||
                !sim.Orders.AdvanceCleaning(order.Table, 1, sim.Rules.cleanSeconds + 0.01f))
                throw new Exception("Cleaning failed");
        }
        if (!sim.Orders.FinishExit(order)) throw new Exception("Exit failed");
        return sim.Economy.CollectCoins();
    }

    private static void Main(string[] args)
    {
        var r = new GameRules();
        var sim = new RestaurantSimulation(r);
        Assert(sim.Economy.Coins == 0 && sim.PlayerInventory.Capacity == 3 && sim.Economy.Level == 1, "fresh shop starts at 0 coins, 3 carry, level 1");
        Assert(sim.Production.Ovens[0].Enabled && !sim.Production.Ovens[1].Enabled &&
            sim.Orders.Tables[0].Phase == TablePhase.Clean && sim.Orders.Tables[1].Phase == TablePhase.Clean &&
            sim.Orders.Tables[2].Phase == TablePhase.Disabled, "one oven and two dining tables enabled");
        sim.Tick(r.cookSeconds * 10);
        Assert(sim.Production.Ovens[0].Ready == r.ovenQueue, "production fills and caps its queue");
        Assert(sim.Production.Collect(0, sim.PlayerInventory, 99) == 3 && sim.PlayerInventory.Free == 0 &&
            sim.Production.Collect(0, sim.PlayerInventory) == 0, "pickup respects carrying capacity");
        Assert(sim.Orders.Deposit(0, sim.PlayerInventory) == 3 && sim.PlayerInventory.Count == 0 &&
            sim.Orders.Stock(0) == 3, "deposit conserves pizzas");
        var a = sim.Orders.Join(0, 2, 0);
        var b = sim.Orders.Join(0, 1, 1);
        sim.Orders.SetQueueArrival(b, true);
        Assert(sim.Orders.TryServe(0, false) == null, "customer cannot bypass the front of queue");
        sim.Orders.SetQueueArrival(a, true);
        Assert(sim.Orders.TryServe(0, false) == a && sim.Economy.Register == 20 &&
            sim.Orders.TryServe(0, false) == null, "first order consumes exact quantity, pays ten per pizza and invalidates shifted queue arrival");
        sim.Orders.SetQueueArrival(b, true);
        Assert(sim.Orders.TryServe(0, false) == b && a.Table != b.Table, "simultaneous diners receive exclusive table reservations");
        sim.Orders.ArriveAtTable(a);
        sim.Orders.ArriveAtTable(b);
        sim.Tick(r.eatSeconds + 0.01f);
        Assert(sim.Orders.Tables[a.Table].Phase == TablePhase.Dirty && sim.Orders.Tables[b.Table].Phase == TablePhase.Dirty, "diners leave dirty tables");
        Assert(sim.Orders.TryClaimCleaning(a.Table, 4) && !sim.Orders.TryClaimCleaning(a.Table, 1), "cleaners cannot claim the same task");
        sim.Orders.AdvanceCleaning(a.Table, 4, r.cleanSeconds);
        Assert(sim.Orders.Tables[a.Table].Phase == TablePhase.Clean, "assigned cleaning restores its table");
        sim.Orders.TryClaimCleaning(b.Table, 1);
        sim.Orders.ReleaseCleaning(b.Table, 1);
        Assert(sim.Orders.Tables[b.Table].Phase == TablePhase.Dirty, "interrupted cleaning releases its claim");
        sim.Orders.TryClaimCleaning(b.Table, 1);
        sim.Orders.AdvanceCleaning(b.Table, 1, r.cleanSeconds);
        sim.Orders.FinishExit(a);
        sim.Orders.FinishExit(b);
        Assert(sim.Economy.CollectCoins() == 30 && sim.Economy.CollectCoins() == 0, "register cannot pay twice");
        Assert(sim.Upgrades.TryBuy(UpgradeId.CookSpeed) && sim.Economy.Coins == 5 &&
            sim.Production.Period < r.cookSeconds, "first upgrade uses earned money and shortens cooking");
        Assert(!sim.Upgrades.TryBuy(UpgradeId.Chef) && sim.Economy.Coins == 5, "unaffordable upgrade has no side effects");

        var festival = new RestaurantSimulation(r);
        int rushEvents = 0;
        festival.Economy.RushStarted += delegate { rushEvents++; };
        for (int i = 0; i < 5; i++) ServeOne(festival, 0, false);
        Assert(rushEvents == 1 && festival.Economy.InRush &&
            festival.Economy.Coins == 54 && festival.Economy.Streak == 5, "five consecutive sales trigger rush and a four-coin tip");
        int before = festival.Economy.Coins;
        ServeOne(festival, 0, false);
        Assert(festival.Economy.Coins == before + 14, "active festival pays additional tips");
        festival.Tick(r.rushDuration + 0.01f);
        Assert(!festival.Economy.InRush, "festival expires");
        CustomerOrder impatient = festival.Orders.Join(0, 1, 0);
        festival.Tick(r.patience + 0.1f);
        Assert(impatient.Phase == CustomerPhase.Leaving && festival.Economy.Streak == 0, "expired patience clears order and streak");
        festival.Orders.FinishExit(impatient);

        var opening = new RestaurantSimulation(r);
        for (int i = 0; i < 9; i++) ServeOne(opening, 0, false);
        Assert(opening.Upgrades.TryBuy(UpgradeId.CookSpeed) && opening.Upgrades.TryBuy(UpgradeId.Chef),
            "fresh progression reaches faster cooking and first employee using only sales");
        while (opening.Economy.Coins < 65) ServeOne(opening, 0, false);
        Assert(opening.Upgrades.TryBuy(UpgradeId.Waiter), "waiter is affordable through regular play");
        CustomerOrder diner = opening.Orders.Join(0, 1, 4);
        opening.Orders.SetQueueArrival(diner, true);
        opening.Tick(r.cookSeconds);
        opening.Production.Collect(0, opening.PlayerInventory);
        opening.Orders.Deposit(0, opening.PlayerInventory);
        opening.Orders.TryServe(0, true);
        opening.Orders.ArriveAtTable(diner);
        Assert(diner.Phase == CustomerPhase.AwaitingWaiter && opening.Orders.TryClaimWaiter(7) == diner &&
            opening.Orders.TryClaimWaiter(8) == null, "paid table order is reserved by one waiter");
        Assert(!opening.Orders.Deliver(diner, 8) && opening.Orders.Deliver(diner, 7) &&
            !opening.Orders.Deliver(diner, 7), "waiter delivery is exactly once and owner-checked");
        opening.Tick(r.eatSeconds + 0.01f);
        opening.Orders.TryClaimCleaning(diner.Table, 1);
        opening.Orders.AdvanceCleaning(diner.Table, 1, r.cleanSeconds);
        opening.Orders.FinishExit(diner);
        opening.Economy.CollectCoins();
        foreach (UpgradeDefinition def in UpgradeManager.Catalog)
        {
            while (!opening.Upgrades.Maxed(def.Id))
            {
                while (!opening.Upgrades.CanBuy(def.Id)) ServeOne(opening, 0, false);
                if (!opening.Upgrades.TryBuy(def.Id)) throw new Exception("Cannot buy " + def.Name);
            }
        }
        Assert(opening.PlayerInventory.Capacity == 6 && opening.Production.Ovens[1].Enabled &&
            opening.Orders.TakeawayOpen && opening.Orders.Tables[4].Phase == TablePhase.Clean,
            "every upgrade tier is reachable, including capacity, second oven, takeaway and expansion");
        int oldServed = opening.Economy.Served;
        ServeOne(opening, 1, false);
        Assert(opening.Economy.Served == oldServed + 1, "separate takeaway lane can pay and leave");

        ProgressData data = opening.Capture(0.3f, 0.62f, true);
        var serializer = new JavaScriptSerializer();
        string file = args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "sakura-domain-test.json");
        SaveFile.Write(file, serializer.Serialize(data));
        SaveFile.Write(file, serializer.Serialize(data));
        ProgressData loaded;
        bool recovered;
        Func<string, ProgressData> decode = delegate(string text) {
            ProgressData save = serializer.Deserialize<ProgressData>(text);
            if (save == null || !text.Contains("\"version\"")) throw new FormatException("missing version");
            save.Validate();
            return save;
        };
        Assert(SaveFile.TryRead(file, decode, out loaded, out recovered) && !recovered, "atomic save reads the current snapshot");
        var restored = new RestaurantSimulation(r, loaded);
        Assert(restored.Economy.Coins == opening.Economy.Coins &&
            restored.Economy.Served == opening.Economy.Served && restored.Upgrades.Has(UpgradeId.Chef) &&
            restored.Orders.TakeawayOpen && restored.PlayerInventory.Capacity == 6 &&
            loaded.reducedMotion && Math.Abs(loaded.musicVolume - 0.3f) < 0.001f, "saved economy, staff, capacity, expansion and settings restore");
        File.WriteAllText(file, "{malformed");
        Assert(SaveFile.TryRead(file, decode, out loaded, out recovered) && recovered, "corrupt primary save falls back to backup");

        var stopwatch = Stopwatch.StartNew();
        int routes = 0;
        for (int mask = 0; mask < 16; mask++)
        {
            bool second = (mask & 1) != 0, third = (mask & 2) != 0, takeaway = (mask & 4) != 0, annex = (mask & 8) != 0;
            var grid = new GridNavigator(second, third, takeaway, annex);
            CheckRoute(grid, RestaurantLayout.Start, RestaurantLayout.OvenAccess[0]); routes++;
            CheckRoute(grid, RestaurantLayout.OvenAccess[0], RestaurantLayout.CounterAccess[0]); routes++;
            CheckRoute(grid, RestaurantLayout.CounterAccess[0], RestaurantLayout.Register); routes++;
            CheckRoute(grid, RestaurantLayout.Entrance, RestaurantLayout.Queue(0, 3)); routes++;
            for (int i = 0; i < 5; i++)
            {
                if (i == 2 && !third || i > 2 && !annex) continue;
                CheckRoute(grid, RestaurantLayout.Queue(0, 0), RestaurantLayout.Seat(i)); routes++;
                CheckRoute(grid, RestaurantLayout.CounterAccess[0], RestaurantLayout.CleanAccess(i)); routes++;
                CheckRoute(grid, RestaurantLayout.Seat(i), RestaurantLayout.Exit); routes++;
            }
            if (second) { CheckRoute(grid, RestaurantLayout.OvenAccess[1], RestaurantLayout.CounterAccess[0]); routes++; }
            if (takeaway)
            {
                CheckRoute(grid, RestaurantLayout.Entrance, RestaurantLayout.Queue(1, 2)); routes++;
                CheckRoute(grid, RestaurantLayout.OvenAccess[0], RestaurantLayout.CounterAccess[1]); routes++;
                CheckRoute(grid, RestaurantLayout.Queue(1, 0), RestaurantLayout.Exit); routes++;
            }
        }
        stopwatch.Stop();
        Assert(routes > 150, "all " + routes + " routes across 16 floor-plan configurations avoid obstacles");
        Console.WriteLine("Route check CPU elapsed ms: " + stopwatch.ElapsedMilliseconds);
        Console.WriteLine("ALL " + checks + " ASSERTION GROUPS PASSED.");
    }
}
