using System;
using System.Collections.Generic;

namespace SakuraSlice
{
    public struct FloorPoint
    {
        public readonly float X, Z;
        public FloorPoint(float x, float z) { X = x; Z = z; }
        public static float Distance(FloorPoint a, FloorPoint b)
        {
            float dx = a.X - b.X, dz = a.Z - b.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }
        public override string ToString() { return "(" + X.ToString("0.0") + ", " + Z.ToString("0.0") + ")"; }
    }

    public struct FloorObstacle
    {
        public readonly FloorPoint Center;
        public readonly float Width, Depth;
        public FloorObstacle(FloorPoint center, float width, float depth)
        {
            Center = center;
            Width = width;
            Depth = depth;
        }
        public bool Contains(FloorPoint point, float padding)
        {
            return Math.Abs(point.X - Center.X) < Width * 0.5f + padding &&
                   Math.Abs(point.Z - Center.Z) < Depth * 0.5f + padding;
        }
    }

    /// <summary>Floor plan shared by scene construction, navigation and offline route tests.</summary>
    public static class RestaurantLayout
    {
        public const float MinX = -7.8f, OriginalMaxX = 7.8f, ExpandedMaxX = 12.8f;
        public const float MinZ = -6.1f, MaxZ = 6.05f;
        public static readonly FloorPoint Start = new FloorPoint(-3.7f, 1.0f);
        public static readonly FloorPoint Entrance = new FloorPoint(2.15f, -5.65f);
        public static readonly FloorPoint Exit = new FloorPoint(3.30f, -5.65f);
        public static readonly FloorPoint Register = new FloorPoint(1.85f, 2.48f);
        public static readonly FloorPoint[] OvenCenters = { new FloorPoint(-5.8f, 4.45f), new FloorPoint(-2.8f, 4.45f) };
        public static readonly FloorPoint[] OvenAccess = { new FloorPoint(-5.8f, 3.10f), new FloorPoint(-2.8f, 3.10f) };
        public static readonly FloorPoint[] CounterCenters = { new FloorPoint(-0.25f, 1.35f), new FloorPoint(-6.1f, -1.32f) };
        public static readonly FloorPoint[] CounterAccess = { new FloorPoint(-0.25f, 2.35f), new FloorPoint(-6.1f, -0.24f) };
        public static readonly FloorPoint[] TableCenters =
        {
            new FloorPoint(4.55f, 3.65f), new FloorPoint(4.55f, -0.83f),
            new FloorPoint(-3.38f, -3.82f), new FloorPoint(10.18f, 3.65f), new FloorPoint(10.18f, -0.83f)
        };

        public static FloorPoint Queue(int lane, int index)
        {
            return lane == 0 ? new FloorPoint(-0.25f, 0.11f - 1.22f * index) :
                new FloorPoint(-6.1f, -2.56f - 1.18f * index);
        }

        public static FloorPoint Seat(int table)
        {
            FloorPoint p = TableCenters[table];
            return new FloorPoint(p.X, p.Z - 1.27f);
        }

        public static FloorPoint CleanAccess(int table)
        {
            FloorPoint p = TableCenters[table];
            return new FloorPoint(p.X - 1.38f, p.Z);
        }

        public static FloorObstacle OvenObstacle(int index) { return new FloorObstacle(OvenCenters[index], 2.08f, 1.52f); }
        public static FloorObstacle CounterObstacle(int index)
        {
            return new FloorObstacle(CounterCenters[index], index == 0 ? 3.25f : 2.15f, 1.06f);
        }
        public static FloorObstacle TableObstacle(int index) { return new FloorObstacle(TableCenters[index], 1.72f, 1.5f); }
        public static readonly FloorObstacle PrepShelf = new FloorObstacle(new FloorPoint(0.85f, 5.42f), 3.8f, 0.87f);
        public static readonly FloorObstacle SideShelf = new FloorObstacle(new FloorPoint(-7.22f, 0.65f), 0.75f, 1.55f);

        public static List<FloorObstacle> Obstacles(bool secondOven, bool extraTable, bool takeaway, bool expanded)
        {
            List<FloorObstacle> items = new List<FloorObstacle>();
            items.Add(OvenObstacle(0));
            if (secondOven) items.Add(OvenObstacle(1));
            items.Add(CounterObstacle(0));
            if (takeaway) items.Add(CounterObstacle(1));
            items.Add(PrepShelf);
            items.Add(SideShelf);
            items.Add(TableObstacle(0));
            items.Add(TableObstacle(1));
            if (extraTable) items.Add(TableObstacle(2));
            if (expanded)
            {
                items.Add(TableObstacle(3));
                items.Add(TableObstacle(4));
            }
            return items;
        }
    }
}
