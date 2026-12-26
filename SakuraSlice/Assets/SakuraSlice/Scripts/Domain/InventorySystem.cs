using System;

namespace SakuraSlice
{
    public sealed class InventorySystem
    {
        public int Count { get; private set; }
        public int Capacity { get; private set; }
        public int Free { get { return Capacity - Count; } }

        public InventorySystem(int capacity, int count = 0)
        {
            Capacity = Math.Max(1, capacity);
            Count = Math.Max(0, Math.Min(Capacity, count));
        }

        public int Add(int amount)
        {
            int moved = Math.Max(0, Math.Min(Free, amount));
            Count += moved;
            return moved;
        }

        public int Remove(int amount)
        {
            int moved = Math.Max(0, Math.Min(Count, amount));
            Count -= moved;
            return moved;
        }

        public void IncreaseCapacity(int capacity)
        {
            Capacity = Math.Max(Capacity, capacity);
        }
    }
}
