using System;

namespace SakuraSlice
{
    public enum UpgradeId
    {
        CookSpeed, CarryCapacity, Movement, ExtraTable, Chef, Cashier, Waiter, Cleaner,
        Decor, SecondOven, Takeaway, Expansion
    }

    public sealed class UpgradeDefinition
    {
        public readonly UpgradeId Id;
        public readonly string Name;
        public readonly string Description;
        public readonly string Icon;
        public readonly int[] Prices;

        public UpgradeDefinition(UpgradeId id, string name, string description, string icon, params int[] prices)
        {
            Id = id;
            Name = name;
            Description = description;
            Icon = icon;
            Prices = prices;
        }

        public bool IsEmployee
        {
            get { return Id == UpgradeId.Chef || Id == UpgradeId.Cashier || Id == UpgradeId.Waiter || Id == UpgradeId.Cleaner; }
        }
    }

    public sealed class UpgradeManager
    {
        public static readonly UpgradeDefinition[] Catalog =
        {
            new UpgradeDefinition(UpgradeId.CookSpeed, "A toastier oven", "+34% cooking speed each tier", "oven", 25, 55, 95),
            new UpgradeDefinition(UpgradeId.CarryCapacity, "Bigger pizza stack", "+1 pizza carrying capacity", "pizza", 30, 60, 95),
            new UpgradeDefinition(UpgradeId.Movement, "Cloud-soft sneakers", "+13% movement speed each tier", "shoe", 30, 65, 105),
            new UpgradeDefinition(UpgradeId.ExtraTable, "Window-side table", "Add a third dining table", "table", 45),
            new UpgradeDefinition(UpgradeId.Chef, "Hire Momo", "Chef · collects and stocks pizzas", "chef", 55),
            new UpgradeDefinition(UpgradeId.Cashier, "Hire Ren", "Cashier · serves and collects coins", "coin", 45),
            new UpgradeDefinition(UpgradeId.Waiter, "Hire Aki", "Waiter · delivers paid orders to tables", "tray", 65),
            new UpgradeDefinition(UpgradeId.Cleaner, "Hire Yuzu", "Cleaner · resets dirty dining tables", "sparkle", 50),
            new UpgradeDefinition(UpgradeId.Decor, "Sakura decorations", "Add blossoms, lanterns and flowering planters", "flower", 35, 75),
            new UpgradeDefinition(UpgradeId.SecondOven, "A second oven", "Double the baking stations", "oven", 100),
            new UpgradeDefinition(UpgradeId.Takeaway, "Takeaway window", "Open a separate takeaway queue", "bag", 110),
            new UpgradeDefinition(UpgradeId.Expansion, "Garden dining room", "Expand the restaurant with two more tables", "table", 180)
        };

        private readonly int[] levels = new int[Catalog.Length];
        private readonly EconomyManager economy;
        public event Action<UpgradeId> Purchased;

        public UpgradeManager(EconomyManager economy, int[] savedLevels)
        {
            this.economy = economy;
            if (savedLevels == null) return;
            for (int i = 0; i < levels.Length && i < savedLevels.Length; i++)
                levels[i] = Math.Max(0, Math.Min(Catalog[i].Prices.Length, savedLevels[i]));
        }

        public int Level(UpgradeId id) { return levels[(int)id]; }
        public bool Has(UpgradeId id) { return Level(id) > 0; }
        public int[] Snapshot() { return (int[])levels.Clone(); }
        public bool Maxed(UpgradeId id) { return Level(id) >= Catalog[(int)id].Prices.Length; }
        public int Cost(UpgradeId id) { return Maxed(id) ? 0 : Catalog[(int)id].Prices[Level(id)]; }
        public bool CanBuy(UpgradeId id) { return !Maxed(id) && economy.CanSpend(Cost(id)); }

        public bool TryBuy(UpgradeId id)
        {
            if (!CanBuy(id) || !economy.TrySpend(Cost(id))) return false;
            levels[(int)id]++;
            if (Purchased != null) Purchased(id);
            return true;
        }
    }
}
