using System;

namespace SakuraSlice
{
    public sealed class OvenState
    {
        public bool Enabled { get; internal set; }
        public int Ready { get; internal set; }
        public float Elapsed { get; internal set; }
    }

    public sealed class PizzaProduction
    {
        private readonly GameRules rules;
        public readonly OvenState[] Ovens = { new OvenState(), new OvenState() };
        public int SpeedLevel { get; private set; }
        public float Period { get { return rules.CookingTime(SpeedLevel); } }

        public PizzaProduction(GameRules rules, int speedLevel, bool extraOven, int[] ready)
        {
            this.rules = rules;
            Ovens[0].Enabled = true;
            Ovens[1].Enabled = extraOven;
            SetSpeed(speedLevel);
            if (ready == null) return;
            for (int i = 0; i < Ovens.Length && i < ready.Length; i++)
                if (Ovens[i].Enabled)
                    Ovens[i].Ready = Math.Max(0, Math.Min(rules.ovenQueue, ready[i]));
        }

        public void SetSpeed(int level)
        {
            float previousPeriod = rules.CookingTime(SpeedLevel);
            SpeedLevel = Math.Max(0, level);
            foreach (OvenState oven in Ovens)
                oven.Elapsed = oven.Elapsed / previousPeriod * Period;
        }

        public void EnableSecondOven() { Ovens[1].Enabled = true; }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            foreach (OvenState oven in Ovens)
            {
                if (!oven.Enabled || oven.Ready >= rules.ovenQueue) continue;
                oven.Elapsed += dt;
                while (oven.Elapsed >= Period && oven.Ready < rules.ovenQueue)
                {
                    oven.Elapsed -= Period;
                    oven.Ready++;
                }
                if (oven.Ready == rules.ovenQueue) oven.Elapsed = 0f;
            }
        }

        public float Progress(int ovenIndex)
        {
            OvenState oven = Ovens[ovenIndex];
            if (oven.Ready >= rules.ovenQueue) return 1f;
            return Math.Max(0f, Math.Min(1f, oven.Elapsed / Period));
        }

        public int Collect(int ovenIndex, InventorySystem inventory, int limit = 1)
        {
            if (ovenIndex < 0 || ovenIndex >= Ovens.Length || !Ovens[ovenIndex].Enabled)
                return 0;
            OvenState oven = Ovens[ovenIndex];
            int moved = inventory.Add(Math.Min(oven.Ready, Math.Max(0, limit)));
            oven.Ready -= moved;
            return moved;
        }
    }
}
