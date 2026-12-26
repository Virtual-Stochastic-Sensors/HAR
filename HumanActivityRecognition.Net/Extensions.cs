namespace HumanActivityRecognition.Net;
internal static class Extensions
{

    public static int LowerBound<TKey, TValue>(this SortedList<TKey, TValue> list, TKey key) where TKey : IComparable<TKey> => LowerBound(list, key, Comparer<TKey>.Default);

    public static int LowerBound<TKey, TValue>(this SortedList<TKey, TValue> list, TKey key, Comparer<TKey> comparer) where TKey : notnull
    {
        int l = 0, r = list.Count;
        while (l < r)
        {
            int m = l + ((r - l) >> 1);
            if (comparer.Compare(list.Keys[m], key) < 0)
                l = m + 1;
            else
                r = m;
        }
        return l;
    }

    public static int UpperBound<TKey, TValue>(this SortedList<TKey, TValue> list, TKey key) where TKey : IComparable<TKey> => UpperBound(list, key, Comparer<TKey>.Default);

    public static int UpperBound<TKey, TValue>(this SortedList<TKey, TValue> list, TKey key, Comparer<TKey> comparer) where TKey : notnull
    {
        int l = 0, r = list.Count;
        while (l < r)
        {
            int m = l + ((r - l) >> 1);
            if (comparer.Compare(list.Keys[m], key) <= 0)
                l = m + 1;
            else
                r = m;
        }
        return l;
    }
}
