using System;

namespace SakuraSlice
{
    public sealed class EconomyManager
    {
        private readonly GameRules rules;
        public int Coins { get; private set; }
        public int Register { get; private set; }
        public int Experience { get; private set; }
        public int Served { get; private set; }
        public int Streak { get; private set; }
        public float RushRemaining { get; private set; }
        public int Level { get { return 1 + Experience / rules.xpPerLevel; } }
        public float LevelProgress { get { return (Experience % rules.xpPerLevel) / (float)rules.xpPerLevel; } }
        public bool InRush { get { return RushRemaining > 0f; } }
        public event Action Changed;
        public event Action RushStarted;

        public EconomyManager(GameRules rules, ProgressData data)
        {
            this.rules = rules;
            Coins = Math.Max(0, data.coins);
            Register = Math.Max(0, data.register);
            Experience = Math.Max(0, data.experience);
            Served = Math.Max(0, data.served);
            Streak = Math.Max(0, Math.Min(Served, data.streak));
            RushRemaining = Math.Max(0, Math.Min(rules.rushDuration, data.rushRemaining));
        }

        public int RecordSale(int pizzas)
        {
            if (pizzas <= 0) return 0;
            Served++;
            Experience += rules.xpPerCustomer;
            Streak++;
            bool activated = Streak % Math.Max(1, rules.rushTarget) == 0;
            if (activated) RushRemaining = rules.rushDuration;
            int amount = pizzas * rules.pizzaPrice + (InRush ? rules.rushTip : 0);
            Register += amount;
            if (activated && RushStarted != null) RushStarted();
            RaiseChanged();
            return amount;
        }

        public void MissedCustomer()
        {
            if (Streak == 0) return;
            Streak = 0;
            RaiseChanged();
        }

        public int CollectCoins()
        {
            int amount = Register;
            if (amount == 0) return 0;
            Register = 0;
            Coins += amount;
            RaiseChanged();
            return amount;
        }

        public bool CanSpend(int amount) { return amount >= 0 && Coins >= amount; }

        public bool TrySpend(int amount)
        {
            if (!CanSpend(amount)) return false;
            Coins -= amount;
            RaiseChanged();
            return true;
        }

        public void Tick(float dt)
        {
            if (!InRush) return;
            RushRemaining = Math.Max(0, RushRemaining - Math.Max(0, dt));
        }

        private void RaiseChanged() { if (Changed != null) Changed(); }
    }
}
