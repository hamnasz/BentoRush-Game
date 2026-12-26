namespace SakuraSlice
{
    public sealed class RestaurantSimulation
    {
        public readonly GameRules Rules;
        public readonly EconomyManager Economy;
        public readonly UpgradeManager Upgrades;
        public readonly InventorySystem PlayerInventory;
        public readonly PizzaProduction Production;
        public readonly OrderManager Orders;
        public bool TutorialComplete;

        public RestaurantSimulation(GameRules rules, ProgressData data = null)
        {
            Rules = rules;
            if (data == null) data = new ProgressData();
            data.Validate();
            Economy = new EconomyManager(rules, data);
            Upgrades = new UpgradeManager(Economy, data.upgrades);
            PlayerInventory = new InventorySystem(rules.CarryCapacity(Upgrades.Level(UpgradeId.CarryCapacity)), data.carry);
            Production = new PizzaProduction(rules, Upgrades.Level(UpgradeId.CookSpeed), Upgrades.Has(UpgradeId.SecondOven), data.ovenReady);
            Orders = new OrderManager(rules, Economy, Upgrades, data);
            TutorialComplete = data.tutorialComplete;
            Upgrades.Purchased += ApplyUpgrade;
        }

        private void ApplyUpgrade(UpgradeId id)
        {
            if (id == UpgradeId.CarryCapacity)
                PlayerInventory.IncreaseCapacity(Rules.CarryCapacity(Upgrades.Level(id)));
            if (id == UpgradeId.CookSpeed) Production.SetSpeed(Upgrades.Level(id));
            if (id == UpgradeId.SecondOven) Production.EnableSecondOven();
            Orders.ApplyUpgrades(Upgrades);
        }

        public void Tick(float dt)
        {
            Production.Tick(dt);
            Orders.Tick(dt);
            Economy.Tick(dt);
        }

        public ProgressData Capture(float musicVolume, float soundVolume, bool reducedMotion)
        {
            ProgressData data = new ProgressData();
            data.coins = Economy.Coins;
            data.register = Economy.Register;
            data.experience = Economy.Experience;
            data.served = Economy.Served;
            data.streak = Economy.Streak;
            data.rushRemaining = Economy.RushRemaining;
            data.carry = PlayerInventory.Count;
            data.upgrades = Upgrades.Snapshot();
            for (int i = 0; i < 2; i++)
            {
                data.ovenReady[i] = Production.Ovens[i].Ready;
                data.counterStock[i] = Orders.Stock(i);
            }
            foreach (TableSlot table in Orders.Tables)
                data.dirtyTables[table.Index] = table.Phase == TablePhase.Dirty ||
                    table.Phase == TablePhase.Cleaning || table.Phase == TablePhase.Occupied;
            data.musicVolume = musicVolume;
            data.soundVolume = soundVolume;
            data.reducedMotion = reducedMotion;
            data.tutorialComplete = TutorialComplete;
            return data;
        }
    }
}
