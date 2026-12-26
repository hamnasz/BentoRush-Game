using System;
using System.Collections.Generic;

namespace SakuraSlice
{
    /// <summary>A small, obstacle-inflated floor grid used for route checking and as an offline navigation fallback.</summary>
    public sealed class GridNavigator
    {
        private const float Step = 0.36f;
        private const float Radius = 0.29f;
        private readonly List<FloorObstacle> obstacles;
        private readonly float maxX;
        private readonly int columns, rows;
        private readonly bool[] walkable;
        private static readonly int[] DX = { -1, 1, 0, 0, -1, -1, 1, 1 };
        private static readonly int[] DZ = { 0, 0, -1, 1, -1, 1, -1, 1 };

        public GridNavigator(bool secondOven, bool extraTable, bool takeaway, bool expanded)
        {
            obstacles = RestaurantLayout.Obstacles(secondOven, extraTable, takeaway, expanded);
            maxX = expanded ? RestaurantLayout.ExpandedMaxX : RestaurantLayout.OriginalMaxX;
            columns = (int)Math.Floor((maxX - RestaurantLayout.MinX) / Step) + 1;
            rows = (int)Math.Floor((RestaurantLayout.MaxZ - RestaurantLayout.MinZ) / Step) + 1;
            walkable = new bool[columns * rows];
            for (int i = 0; i < walkable.Length; i++) walkable[i] = IsClear(Position(i));
        }

        public bool IsClear(FloorPoint p)
        {
            if (p.X < RestaurantLayout.MinX + Radius || p.X > maxX - Radius ||
                p.Z < RestaurantLayout.MinZ + Radius || p.Z > RestaurantLayout.MaxZ - Radius)
                return false;
            foreach (FloorObstacle obstacle in obstacles)
                if (obstacle.Contains(p, Radius)) return false;
            return true;
        }

        public bool SegmentClear(FloorPoint start, FloorPoint end)
        {
            float distance = FloorPoint.Distance(start, end);
            int samples = Math.Max(1, (int)Math.Ceiling(distance / 0.10f));
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                if (!IsClear(new FloorPoint(start.X + (end.X - start.X) * t,
                    start.Z + (end.Z - start.Z) * t))) return false;
            }
            return true;
        }

        public List<FloorPoint> FindPath(FloorPoint start, FloorPoint destination)
        {
            List<FloorPoint> result = new List<FloorPoint>();
            if (SegmentClear(start, destination))
            {
                result.Add(destination);
                return result;
            }
            int source = Nearest(start);
            int goal = Nearest(destination);
            if (source < 0 || goal < 0) return result;

            int count = walkable.Length;
            float[] g = new float[count];
            int[] parent = new int[count];
            bool[] closed = new bool[count];
            bool[] opened = new bool[count];
            List<int> open = new List<int>();
            for (int i = 0; i < count; i++) { g[i] = float.PositiveInfinity; parent[i] = -1; }
            open.Add(source);
            opened[source] = true;
            g[source] = 0f;
            while (open.Count > 0)
            {
                int bestIndex = 0;
                float best = float.PositiveInfinity;
                for (int i = 0; i < open.Count; i++)
                {
                    int candidate = open[i];
                    float score = g[candidate] + FloorPoint.Distance(Position(candidate), Position(goal));
                    if (score < best) { best = score; bestIndex = i; }
                }
                int current = open[bestIndex];
                open.RemoveAt(bestIndex);
                opened[current] = false;
                if (current == goal) break;
                closed[current] = true;
                int cx = current % columns, cz = current / columns;
                for (int k = 0; k < DX.Length; k++)
                {
                    int nx = cx + DX[k], nz = cz + DZ[k];
                    if (!InGrid(nx, nz)) continue;
                    int next = nz * columns + nx;
                    if (!walkable[next] || closed[next]) continue;
                    bool diagonal = DX[k] != 0 && DZ[k] != 0;
                    if (diagonal && (!walkable[cz * columns + nx] || !walkable[nz * columns + cx])) continue;
                    float newCost = g[current] + (diagonal ? Step * 1.41421356f : Step);
                    if (newCost >= g[next]) continue;
                    g[next] = newCost;
                    parent[next] = current;
                    if (!opened[next]) { opened[next] = true; open.Add(next); }
                }
            }
            if (source != goal && parent[goal] < 0) return result;
            List<FloorPoint> raw = new List<FloorPoint>();
            for (int cursor = goal; cursor >= 0; cursor = parent[cursor])
            {
                raw.Add(Position(cursor));
                if (cursor == source) break;
            }
            raw.Reverse();
            if (SegmentClear(raw[raw.Count - 1], destination)) raw.Add(destination);

            FloorPoint from = start;
            int waypoint = 0;
            while (waypoint < raw.Count)
            {
                int farthest = waypoint;
                for (int i = waypoint + 1; i < raw.Count; i++)
                {
                    if (!SegmentClear(from, raw[i])) break;
                    farthest = i;
                }
                result.Add(raw[farthest]);
                from = raw[farthest];
                waypoint = farthest + 1;
            }
            return result;
        }

        private bool InGrid(int x, int z) { return x >= 0 && z >= 0 && x < columns && z < rows; }
        private FloorPoint Position(int index)
        {
            return new FloorPoint(RestaurantLayout.MinX + (index % columns) * Step,
                RestaurantLayout.MinZ + (index / columns) * Step);
        }

        private int Nearest(FloorPoint location)
        {
            int index = -1;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < walkable.Length; i++)
            {
                if (!walkable[i]) continue;
                float candidate = FloorPoint.Distance(location, Position(i));
                if (candidate < distance) { index = i; distance = candidate; }
            }
            return index;
        }
    }
}
