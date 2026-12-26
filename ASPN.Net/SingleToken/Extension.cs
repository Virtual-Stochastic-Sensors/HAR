using System.Numerics;

namespace ASPN.Net.SingleToken;
internal static class Extension
{
    public static T Sum<T>(this IEnumerable<T> source) where T : IFloatingPoint<T>
    {
        T sum = T.Zero;
        foreach (T num in source)
            sum += num;
        return sum;
    }

    public static TFloat Sum<T, TFloat>(this IEnumerable<T> source, Func<T, TFloat> selector) where TFloat : IFloatingPoint<TFloat>
    {
        TFloat sum = TFloat.Zero;
        foreach (T elem in source)
            sum += selector(elem);
        return sum;
    }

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
