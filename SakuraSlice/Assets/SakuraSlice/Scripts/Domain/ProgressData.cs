using System;

namespace SakuraSlice
{
    [Serializable]
    public sealed class ProgressData
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public int coins, register, experience, served, streak, carry;
        public float rushRemaining;
        public int[] upgrades = new int[UpgradeManager.Catalog.Length];
        public int[] ovenReady = new int[2];
        public int[] counterStock = new int[2];
        public bool[] dirtyTables = new bool[5];
        public float musicVolume = 0.45f;
        public float soundVolume = 0.75f;
        public bool reducedMotion;
        public bool tutorialComplete;

        public void Validate()
        {
            if (version != CurrentVersion)
                throw new InvalidOperationException("Unsupported save data version " + version);
            coins = ClampAmount(coins);
            register = ClampAmount(register);
            experience = ClampAmount(experience);
            served = ClampAmount(served);
            streak = Math.Max(0, Math.Min(served, streak));
            carry = Math.Max(0, Math.Min(50, carry));
            rushRemaining = FiniteClamp(rushRemaining, 0, 600);
            musicVolume = FiniteClamp(musicVolume, 0, 1);
            soundVolume = FiniteClamp(soundVolume, 0, 1);
            Array.Resize(ref upgrades, UpgradeManager.Catalog.Length);
            Array.Resize(ref ovenReady, 2);
            Array.Resize(ref counterStock, 2);
            Array.Resize(ref dirtyTables, 5);
            for (int i = 0; i < upgrades.Length; i++)
                upgrades[i] = Math.Max(0, Math.Min(UpgradeManager.Catalog[i].Prices.Length, upgrades[i]));
        }

        private static int ClampAmount(int amount) { return Math.Max(0, Math.Min(50000000, amount)); }
        private static float FiniteClamp(float value, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return min;
            return Math.Max(min, Math.Min(max, value));
        }
    }
}
