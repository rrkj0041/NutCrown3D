using System.Collections.Generic;

namespace NutCrown.Util
{
    /// <summary>
    /// Minimal binary min-heap keyed by an int priority. Unity's .NET profile has no
    /// PriorityQueue, so the solver uses this. Ties are broken by insertion order (FIFO)
    /// which keeps searches deterministic.
    /// </summary>
    public sealed class MinHeap<T>
    {
        private struct Entry
        {
            public int Priority;
            public long Order;
            public T Value;
        }

        private readonly List<Entry> _items = new List<Entry>();
        private long _counter;

        public int Count => _items.Count;

        public void Clear()
        {
            _items.Clear();
            _counter = 0;
        }

        public void Push(T value, int priority)
        {
            _items.Add(new Entry { Priority = priority, Order = _counter++, Value = value });
            int i = _items.Count - 1;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (!Less(i, parent)) break;
                Swap(i, parent);
                i = parent;
            }
        }

        public T Pop()
        {
            Entry top = _items[0];
            int last = _items.Count - 1;
            _items[0] = _items[last];
            _items.RemoveAt(last);
            int i = 0;
            int n = _items.Count;
            while (true)
            {
                int l = 2 * i + 1;
                int r = l + 1;
                int smallest = i;
                if (l < n && Less(l, smallest)) smallest = l;
                if (r < n && Less(r, smallest)) smallest = r;
                if (smallest == i) break;
                Swap(i, smallest);
                i = smallest;
            }
            return top.Value;
        }

        private bool Less(int a, int b)
        {
            Entry ea = _items[a];
            Entry eb = _items[b];
            if (ea.Priority != eb.Priority) return ea.Priority < eb.Priority;
            return ea.Order < eb.Order;
        }

        private void Swap(int a, int b)
        {
            Entry t = _items[a];
            _items[a] = _items[b];
            _items[b] = t;
        }
    }
}
