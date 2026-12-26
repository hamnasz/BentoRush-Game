using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SakuraSlice
{
    public enum CustomerPhase { Queueing, ToSeat, AwaitingWaiter, Eating, Leaving, Finished }
    public enum CustomerMood { Happy, Neutral, Impatient, Satisfied }
    public enum TablePhase { Disabled, Clean, Reserved, Occupied, Dirty, Cleaning }

    public sealed class CustomerOrder
    {
        public readonly int Id, Lane, Quantity, Design;
        public readonly float Patience;
        public CustomerPhase Phase { get; internal set; }
        public int Table { get; internal set; }
        public float Waited { get; internal set; }
        public float EatingTime { get; internal set; }
        public bool AtQueuePoint { get; internal set; }
        public bool Paid { get; internal set; }
        public bool NeedsWaiter { get; internal set; }
        public int WaiterClaim { get; internal set; }
        public int PaidAmount { get; internal set; }

        internal CustomerOrder(int id, int lane, int quantity, int design, float patience)
        {
            Id = id;
            Lane = lane;
            Quantity = quantity;
            Design = design;
            Patience = patience;
            Table = -1;
            Phase = CustomerPhase.Queueing;
        }

        public CustomerMood Mood(bool festival)
        {
            if (Paid) return Phase == CustomerPhase.AwaitingWaiter ? CustomerMood.Happy : CustomerMood.Satisfied;
            if (Phase == CustomerPhase.Leaving || Waited >= Patience * 0.68f) return CustomerMood.Impatient;
            return festival || Waited < Patience * 0.22f ? CustomerMood.Happy : CustomerMood.Neutral;
        }
    }

    public sealed class TableSlot
    {
        public readonly int Index;
        public TablePhase Phase { get; internal set; }
        public int CustomerId { get; internal set; }
        public int CleanerId { get; internal set; }
        public float CleanProgress { get; internal set; }

        internal TableSlot(int index)
        {
            Index = index;
            Phase = TablePhase.Disabled;
        }
    }

    /// <summary>Owns all queues, payments, table reservations and claims.</summary>
    public sealed class OrderManager
    {
        private readonly GameRules rules;
        private readonly EconomyManager economy;
        private readonly List<CustomerOrder>[] lanes = { new List<CustomerOrder>(4), new List<CustomerOrder>(3) };
        private readonly List<CustomerOrder> customers = new List<CustomerOrder>(12);
        private readonly ReadOnlyCollection<CustomerOrder> readOnlyCustomers;
        private readonly int[] stock = new int[2];
        private int nextId = 1;
        public readonly TableSlot[] Tables = { new TableSlot(0), new TableSlot(1), new TableSlot(2), new TableSlot(3), new TableSlot(4) };
        public bool TakeawayOpen { get; private set; }
        public IList<CustomerOrder> Customers { get { return readOnlyCustomers; } }
        public int ActiveCount { get { return customers.Count; } }
        public event Action<CustomerOrder> Served;
        public event Action<CustomerOrder> DepartedUnserved;
        public event Action<int> TableCleaned;

        public OrderManager(GameRules rules, EconomyManager economy, UpgradeManager upgrades, ProgressData data)
        {
            this.rules = rules;
            this.economy = economy;
            readOnlyCustomers = customers.AsReadOnly();
            ApplyUpgrades(upgrades);
            for (int lane = 0; lane < 2; lane++)
                if (LaneEnabled(lane))
                    stock[lane] = Math.Max(0, Math.Min(rules.counterCapacity, data.counterStock[lane]));
            foreach (TableSlot table in Tables)
                if (table.Phase != TablePhase.Disabled && data.dirtyTables[table.Index])
                    table.Phase = TablePhase.Dirty;
        }

        public void ApplyUpgrades(UpgradeManager upgrades)
        {
            EnableTable(0);
            EnableTable(1);
            if (upgrades.Has(UpgradeId.ExtraTable)) EnableTable(2);
            if (upgrades.Has(UpgradeId.Expansion))
            {
                EnableTable(3);
                EnableTable(4);
            }
            TakeawayOpen = upgrades.Has(UpgradeId.Takeaway);
        }

        private void EnableTable(int index)
        {
            if (Tables[index].Phase == TablePhase.Disabled) Tables[index].Phase = TablePhase.Clean;
        }

        public bool LaneEnabled(int lane) { return lane == 0 || (lane == 1 && TakeawayOpen); }
        public int Stock(int lane) { return stock[lane]; }
        public int FreeStock(int lane) { return LaneEnabled(lane) ? rules.counterCapacity - stock[lane] : 0; }
        public int QueueCount(int lane) { return lanes[lane].Count; }
        public int QueueIndex(CustomerOrder customer) { return lanes[customer.Lane].IndexOf(customer); }
        public CustomerOrder Front(int lane) { return lanes[lane].Count > 0 ? lanes[lane][0] : null; }
        public bool HasCleanTable { get { return FindCleanTable() >= 0; } }

        public CustomerOrder Join(int lane, int quantity, int design, float patienceScale = 1f)
        {
            if (!LaneEnabled(lane) || customers.Count >= 12 || lanes[lane].Count >= (lane == 0 ? 4 : 3))
                return null;
            CustomerOrder order = new CustomerOrder(nextId++, lane, Math.Max(1, Math.Min(2, quantity)), design,
                rules.patience * Math.Max(0.7f, patienceScale));
            customers.Add(order);
            lanes[lane].Add(order);
            return order;
        }

        public void SetQueueArrival(CustomerOrder order, bool arrived)
        {
            if (order.Phase == CustomerPhase.Queueing) order.AtQueuePoint = arrived;
        }

        public int Deposit(int lane, InventorySystem inventory, int limit = int.MaxValue)
        {
            if (!LaneEnabled(lane)) return 0;
            int moved = inventory.Remove(Math.Min(FreeStock(lane), Math.Max(0, limit)));
            stock[lane] += moved;
            return moved;
        }

        public bool CanServe(int lane)
        {
            if (!LaneEnabled(lane)) return false;
            CustomerOrder front = Front(lane);
            return front != null && front.AtQueuePoint && stock[lane] >= front.Quantity &&
                (lane == 1 || HasCleanTable);
        }

        public CustomerOrder TryServe(int lane, bool withWaiter)
        {
            if (!CanServe(lane)) return null;
            CustomerOrder order = Front(lane);
            stock[lane] -= order.Quantity;
            RemoveFromQueue(order);
            order.Paid = true;
            if (lane == 0)
            {
                int tableIndex = FindCleanTable();
                TableSlot table = Tables[tableIndex];
                table.Phase = TablePhase.Reserved;
                table.CustomerId = order.Id;
                order.Table = tableIndex;
                order.NeedsWaiter = withWaiter;
                order.Phase = CustomerPhase.ToSeat;
            }
            else
            {
                order.Phase = CustomerPhase.Leaving;
            }
            order.PaidAmount = economy.RecordSale(order.Quantity);
            if (Served != null) Served(order);
            return order;
        }

        public void ArriveAtTable(CustomerOrder order)
        {
            if (order.Phase != CustomerPhase.ToSeat || order.Table < 0) return;
            TableSlot table = Tables[order.Table];
            if (table.CustomerId != order.Id || table.Phase != TablePhase.Reserved) return;
            table.Phase = TablePhase.Occupied;
            if (order.NeedsWaiter) order.Phase = CustomerPhase.AwaitingWaiter;
            else StartEating(order);
        }

        public CustomerOrder TryClaimWaiter(int actorId)
        {
            if (actorId == 0) return null;
            foreach (CustomerOrder order in customers)
            {
                if (order.Phase != CustomerPhase.AwaitingWaiter || order.WaiterClaim != 0) continue;
                order.WaiterClaim = actorId;
                return order;
            }
            return null;
        }

        public bool Deliver(CustomerOrder order, int actorId)
        {
            if (order == null || order.Phase != CustomerPhase.AwaitingWaiter ||
                actorId == 0 || order.WaiterClaim != actorId) return false;
            order.WaiterClaim = 0;
            StartEating(order);
            return true;
        }

        public void ReleaseWaiter(CustomerOrder order, int actorId)
        {
            if (order != null && order.WaiterClaim == actorId) order.WaiterClaim = 0;
        }

        private void StartEating(CustomerOrder order)
        {
            order.EatingTime = 0;
            order.Phase = CustomerPhase.Eating;
        }

        public bool TryClaimCleaning(int index, int actorId)
        {
            if (actorId == 0 || index < 0 || index >= Tables.Length) return false;
            TableSlot table = Tables[index];
            if (table.Phase == TablePhase.Cleaning) return table.CleanerId == actorId;
            if (table.Phase != TablePhase.Dirty) return false;
            table.Phase = TablePhase.Cleaning;
            table.CleanerId = actorId;
            table.CleanProgress = 0;
            return true;
        }

        public bool AdvanceCleaning(int index, int actorId, float dt)
        {
            if (index < 0 || index >= Tables.Length) return false;
            TableSlot table = Tables[index];
            if (actorId == 0 || table.Phase != TablePhase.Cleaning || table.CleanerId != actorId)
                return false;
            table.CleanProgress += Math.Max(0, dt) / rules.cleanSeconds;
            if (table.CleanProgress < 1) return false;
            table.Phase = TablePhase.Clean;
            table.CleanerId = 0;
            table.CleanProgress = 0;
            if (TableCleaned != null) TableCleaned(index);
            return true;
        }

        public void ReleaseCleaning(int index, int actorId)
        {
            if (index < 0 || index >= Tables.Length) return;
            TableSlot table = Tables[index];
            if (table.Phase != TablePhase.Cleaning || table.CleanerId != actorId) return;
            table.Phase = TablePhase.Dirty;
            table.CleanerId = 0;
            table.CleanProgress = 0;
        }

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            foreach (CustomerOrder order in customers)
            {
                if (order.Phase == CustomerPhase.Queueing)
                {
                    order.Waited += dt;
                    if (order.Waited < order.Patience) continue;
                    RemoveFromQueue(order);
                    order.Phase = CustomerPhase.Leaving;
                    economy.MissedCustomer();
                    if (DepartedUnserved != null) DepartedUnserved(order);
                }
                else if (order.Phase == CustomerPhase.Eating)
                {
                    order.EatingTime += dt;
                    if (order.EatingTime < rules.eatSeconds) continue;
                    TableSlot table = Tables[order.Table];
                    table.Phase = TablePhase.Dirty;
                    table.CustomerId = 0;
                    order.Phase = CustomerPhase.Leaving;
                }
            }
        }

        public bool FinishExit(CustomerOrder order)
        {
            if (order.Phase != CustomerPhase.Leaving) return false;
            order.Phase = CustomerPhase.Finished;
            return customers.Remove(order);
        }

        private void RemoveFromQueue(CustomerOrder order)
        {
            List<CustomerOrder> lane = lanes[order.Lane];
            int index = lane.IndexOf(order);
            if (index < 0) return;
            lane.RemoveAt(index);
            for (int i = index; i < lane.Count; i++) lane[i].AtQueuePoint = false;
        }

        private int FindCleanTable()
        {
            foreach (TableSlot table in Tables)
                if (table.Phase == TablePhase.Clean) return table.Index;
            return -1;
        }
    }
}
