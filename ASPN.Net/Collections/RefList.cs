using System.Collections;

namespace ASPN.Net.Collections;
internal class RefList<T> : IList<T> where T : IEquatable<T>
{
    private T[] buffer = CreateArray(32);

    private Span<T> array => buffer.AsSpan()[0..Count];

    public ref T this[int index] { get => ref buffer[index]; }

    T IList<T>.this[int index] { get => buffer[index]; set => buffer[index] = value; }

    public int Count { get; private set; } = 0;
    public int Capacity => buffer.Length;
    public bool IsReadOnly => false;

    public void Add(T item)
    {
        if (Count == buffer.Length)
            IncreaseCapacity();
        buffer[Count++] = item;
    }
    private static T[] CreateArray(int length) => GC.AllocateUninitializedArray<T>(System.Math.Max(32, length));

    private void IncreaseCapacity()
    {
        T[] array = GC.AllocateUninitializedArray<T>(Capacity * 2);
        Array.Copy(this.buffer, array, Count);
        this.buffer = array;
    }

    private void IncreaseCapacity(int freeIndex)
    {
        T[] array = GC.AllocateUninitializedArray<T>(Capacity * 2);
        Array.Copy(this.buffer, array, freeIndex);
        Array.Copy(this.buffer, freeIndex, array, freeIndex + 1, Count - freeIndex);
        this.buffer = array;
    }
    private void DecreaseCapacity(int index)
    {
        if (Capacity < 64)
        {
            Array.Copy(this.buffer, index + 1, buffer, index, Count - index - 1);
            return;
        }
        T[] array = CreateArray(Capacity / 2);
        Array.Copy(this.buffer, 0, array, 0, index);
        Array.Copy(this.buffer, index + 1, array, index, Count - index - 1);
        this.buffer = array;

    }

    public void Clear() => Count = 0;
    public bool Contains(T item) => array.Contains(item);
    public void CopyTo(T[] array, int arrayIndex) => array.CopyTo(array, arrayIndex);

    private class ArrayEnumerator : IEnumerator<T>
    {
        private RefList<T> source;
        private int currentIndex = -1;
        public ArrayEnumerator(RefList<T> source) => this.source = source;

        public T Current => source[currentIndex];

        object IEnumerator.Current => source[currentIndex]!;

        public void Dispose() => source = null!;
        public bool MoveNext() => ++currentIndex < source.Count;
        public void Reset() => currentIndex = -1;
    }

    public IEnumerator<T> GetEnumerator() => new ArrayEnumerator(this);
    public int IndexOf(T item) => array.IndexOf(item);

    public void Insert(int index, T item)
    {
        if (Count == buffer.Length)
        {
            IncreaseCapacity(index);
            buffer[index] = item;
        }
        else
        {
            Array.Copy(buffer, index, buffer, index + 1, Count - index);
            buffer[index] = item;
        }
    }


    public bool Remove(T item)
    {
        int index = IndexOf(item);
        if (index == -1)
            return false;
        RemoveAt(index);
        return true;
    }
    public void RemoveAt(int index)
    {
        if (Count < buffer.Length / 2)
            DecreaseCapacity(index);
        else if (index < Count - 1)
            Array.Copy(buffer, index + 1, buffer, index, Count - index - 1);
        Count--;

    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
