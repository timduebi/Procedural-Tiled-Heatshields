namespace AblatorDecals
{
    // Grid cells (packed long key) to the ints put into them, read back in the order they were added. One flat hash table instead of a
    // Dictionary of Lists: the closest point, ray and cover queries spend most of their time looking up cells, and a list per cell was
    // most of what a build left to the garbage collector.
    internal sealed class CellMap
    {
        public struct Entry { public int Value, Next; } // Next: the cell's next entry, 0 = last
        public Entry[] Entries;                          // from 1 on
        private long[] keys;
        private int[] first, last;                       // 0 = empty slot
        private int used = 1, mask, shift;

        public int Cells { get; private set; }

        public CellMap(int entries = 64)
        {
            Entries = new Entry[entries + 1];
            Table(8);
        }

        private void Table(int bits)
        {
            keys = new long[1 << bits];
            first = new int[1 << bits];
            last = new int[1 << bits];
            mask = (1 << bits) - 1;
            shift = 64 - bits;
        }

        private int Slot(long key)
        {
            int i = (int)((ulong)key * 0x9E3779B97F4A7C15UL >> shift);
            while (first[i] != 0 && keys[i] != key) i = i + 1 & mask;
            return i;
        }

        public void Add(long key, int value)
        {
            if (used == Entries.Length) System.Array.Resize(ref Entries, used * 2);
            Entries[used].Value = value;
            int i = Slot(key);
            if (first[i] == 0)
            {
                keys[i] = key;
                first[i] = used;
                Cells++;
            }
            else Entries[last[i]].Next = used;
            last[i] = used++;
            if (Cells * 2 > mask) Grow();
        }

        private void Grow()
        {
            long[] k = keys;
            int[] f = first, l = last;
            Table(66 - shift); // four times as many slots
            for (int j = 0; j < k.Length; j++)
            {
                if (f[j] == 0) continue;
                int i = Slot(k[j]);
                keys[i] = k[j]; first[i] = f[j]; last[i] = l[j];
            }
        }

        // The cell's first entry (index into Entries), 0 = nothing there.
        public int First(long key) => first[Slot(key)];

        public static long Key(int x, int y, int z) =>
            ((long)(x & 0x1FFFFF) << 42) | ((long)(y & 0x1FFFFF) << 21) | (uint)(z & 0x1FFFFF);
    }
}
