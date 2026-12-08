using System.Collections.Generic;
using UnityEngine;

namespace CoLoa
{
    /// <summary>
    /// Thuật toán A* tìm đường ngắn nhất trên lưới 4 hướng.
    /// f(n) = g(n) + h(n), với g là chi phí đã đi, h là khoảng cách Manhattan tới đích (heuristic chấp nhận được).
    /// </summary>
    public static class Pathfinder
    {
        static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        public static List<Vector2Int> FindPath(GridMap map, Vector2Int start, Vector2Int goal)
        {
            var open = new PriorityQueue();
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            var g = new Dictionary<Vector2Int, int> { [start] = 0 };
            var closed = new HashSet<Vector2Int>();
            open.Push(start, Heuristic(start, goal));

            while (open.Count > 0)
            {
                var current = open.Pop();
                if (current == goal) return Reconstruct(cameFrom, current);
                if (!closed.Add(current)) continue;

                foreach (var d in Dirs)
                {
                    var next = current + d;
                    if (!map.IsWalkable(next) || closed.Contains(next)) continue;
                    int tentative = g[current] + 1;
                    if (g.TryGetValue(next, out int old) && tentative >= old) continue;
                    g[next] = tentative;
                    cameFrom[next] = current;
                    open.Push(next, tentative + Heuristic(next, goal));
                }
            }
            return null; // không có đường
        }

        static int Heuristic(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

        static List<Vector2Int> Reconstruct(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int current)
        {
            var path = new List<Vector2Int> { current };
            while (cameFrom.TryGetValue(current, out current)) path.Add(current);
            path.Reverse();
            return path;
        }

        /// <summary>Chuyển danh sách ô thành các điểm mốc (waypoint) thế giới, chỉ giữ các điểm rẽ.</summary>
        public static List<Vector3> ToWaypoints(GridMap map, List<Vector2Int> cells)
        {
            var pts = new List<Vector3>();
            if (cells == null || cells.Count == 0) return pts;
            pts.Add(map.ToWorld(cells[0]));
            for (int i = 1; i < cells.Count - 1; i++)
            {
                var dIn = cells[i] - cells[i - 1];
                var dOut = cells[i + 1] - cells[i];
                if (dIn != dOut) pts.Add(map.ToWorld(cells[i]));
            }
            pts.Add(map.ToWorld(cells[^1]));
            return pts;
        }

        /// <summary>Hàng đợi ưu tiên (binary min-heap) cho tập mở của A*.</summary>
        class PriorityQueue
        {
            readonly List<(Vector2Int node, int priority)> heap = new();
            public int Count => heap.Count;

            public void Push(Vector2Int node, int priority)
            {
                heap.Add((node, priority));
                int i = heap.Count - 1;
                while (i > 0)
                {
                    int parent = (i - 1) / 2;
                    if (heap[parent].priority <= heap[i].priority) break;
                    (heap[parent], heap[i]) = (heap[i], heap[parent]);
                    i = parent;
                }
            }

            public Vector2Int Pop()
            {
                var top = heap[0].node;
                heap[0] = heap[^1];
                heap.RemoveAt(heap.Count - 1);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, s = i;
                    if (l < heap.Count && heap[l].priority < heap[s].priority) s = l;
                    if (r < heap.Count && heap[r].priority < heap[s].priority) s = r;
                    if (s == i) break;
                    (heap[s], heap[i]) = (heap[i], heap[s]);
                    i = s;
                }
                return top;
            }
        }
    }
}
