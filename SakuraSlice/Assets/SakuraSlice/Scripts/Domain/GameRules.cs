using System;

namespace SakuraSlice
{
    [Serializable]
    public sealed class GameRules
    {
        public int pizzaPrice = 10;
        public int baseCarry = 3;
        public int ovenQueue = 4;
        public int counterCapacity = 6;
        public float cookSeconds = 2.8f;
        public float walkSpeed = 3.7f;
        public float runSpeed = 5.1f;
        public float customerSpeed = 2.3f;
        public float employeeSpeed = 2.9f;
        public float customerInterval = 4.6f;
        public float patience = 46f;
        public float eatSeconds = 7f;
        public float cleanSeconds = 1.15f;
        public float pickupSeconds = 0.30f;
        public float serveSeconds = 0.36f;
        public float rushDuration = 25f;
        public int rushTip = 4;
        public int rushTarget = 5;
        public int xpPerCustomer = 10;
        public int xpPerLevel = 60;

        public int CarryCapacity(int level) { return baseCarry + level; }
        public float CookingTime(int level) { return cookSeconds / (1f + 0.34f * level); }
        public float MovementMultiplier(int level) { return 1f + 0.13f * level; }
    }
}
