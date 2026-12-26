using System.Collections;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace ASPN.Net.SingleToken;

public class Path : IDictionary<double, Place>, IDictionary, IReadOnlyDictionary<double, Place>, IEquatable<Path?>
{
    public Path() { }
    public Path(IDictionary<double, Place> path) { this.path = new SortedList<double, Place>(path); }

    private SortedList<double, Place> path = [];

    public ICollection<double> Keys => ((IDictionary<double, Place>)path).Keys;

    public ICollection<Place> Values => ((IDictionary<double, Place>)path).Values;

    public int Count => ((ICollection<KeyValuePair<double, Place>>)path).Count;

    public bool IsReadOnly => ((ICollection<KeyValuePair<double, Place>>)path).IsReadOnly;

    bool IDictionary.IsFixedSize => ((IDictionary)path).IsFixedSize;

    ICollection IDictionary.Keys => ((IDictionary)path).Keys;

    ICollection IDictionary.Values => ((IDictionary)path).Values;

    public bool IsSynchronized => ((ICollection)path).IsSynchronized;

    public object SyncRoot => ((ICollection)path).SyncRoot;

    IEnumerable<double> IReadOnlyDictionary<double, Place>.Keys => ((IReadOnlyDictionary<double, Place>)path).Keys;

    IEnumerable<Place> IReadOnlyDictionary<double, Place>.Values => ((IReadOnlyDictionary<double, Place>)path).Values;

    object? IDictionary.this[object key] { get => ((IDictionary)path)[key]; set => ((IDictionary)path)[key] = value; }
    public Place this[double key]
    {
        get
        {
            int index = path.UpperBound(key) - 1;
            return index < 0 ? new Place() : path.Values[index];
        }
        set
        {
            if (path.ContainsKey(key))
                path[key] = value;
            else path.Add(key, value);
        }
    }

    public double TotalTime(Place place)
    {
        double sum = 0;
        int beginIndex = path.IndexOfValue(place);
        if (beginIndex < 0) return 0;
        double begin = path.GetKeyAtIndex(beginIndex);

        for (int i = beginIndex + 1; i < path.Count; i++)
        {
            if (path.GetValueAtIndex(i) != place)
            {
                sum += path.GetKeyAtIndex(i) - begin;
                for (; i < path.Count && path.GetValueAtIndex(i) != place; i++)
                    ;
                if (i < path.Count)
                    begin = path.GetKeyAtIndex(i);
            }
        }
        return sum;
    }

    public double TotalTime(string place) => TotalTime(new Place(place));

    public override string ToString()
    {
        StringBuilder sb = new();
        _ = sb.Append("{ ");
        _ = sb.AppendJoin(", ", path.Select(kv => $"{kv.Key}: {kv.Value}"));
        _ = sb.Append(" }");
        return sb.ToString();
    }

    public void Shrink()
    {
        if (path.Count <= 1)
        {
            return;
        }

        SortedList<double, Place> list = new()
        {
            { path.GetKeyAtIndex(0), path[0] }
        };
        foreach (KeyValuePair<double, Place> kv in path)
            if (list.Last().Value != kv.Value)
                list.Add(kv.Key, kv.Value);

        path = list;
    }

    public void Add(double key, Place value)
    {
        ((IDictionary<double, Place>)path).Add(key, value);
    }

    public bool ContainsKey(double key)
    {
        return ((IDictionary<double, Place>)path).ContainsKey(key);
    }

    public bool Remove(double key)
    {
        return ((IDictionary<double, Place>)path).Remove(key);
    }

    public bool TryGetValue(double key, [MaybeNullWhen(false)] out Place value)
    {
        return ((IDictionary<double, Place>)path).TryGetValue(key, out value);
    }

    public void Add(KeyValuePair<double, Place> item)
    {
        ((ICollection<KeyValuePair<double, Place>>)path).Add(item);
    }

    public void Clear()
    {
        ((ICollection<KeyValuePair<double, Place>>)path).Clear();
    }

    public bool Contains(KeyValuePair<double, Place> item)
    {
        return ((ICollection<KeyValuePair<double, Place>>)path).Contains(item);
    }

    public void CopyTo(KeyValuePair<double, Place>[] array, int arrayIndex)
    {
        ((ICollection<KeyValuePair<double, Place>>)path).CopyTo(array, arrayIndex);
    }

    public bool Remove(KeyValuePair<double, Place> item)
    {
        return ((ICollection<KeyValuePair<double, Place>>)path).Remove(item);
    }

    public IEnumerator<KeyValuePair<double, Place>> GetEnumerator()
    {
        return ((IEnumerable<KeyValuePair<double, Place>>)path).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable)path).GetEnumerator();
    }

    void IDictionary.Add(object key, object? value)
    {
        ((IDictionary)path).Add(key, value);
    }

    bool IDictionary.Contains(object key)
    {
        return ((IDictionary)path).Contains(key);
    }

    IDictionaryEnumerator IDictionary.GetEnumerator()
    {
        return ((IDictionary)path).GetEnumerator();
    }

    void IDictionary.Remove(object key)
    {
        ((IDictionary)path).Remove(key);
    }

    public void CopyTo(Array array, int index)
    {
        ((ICollection)path).CopyTo(array, index);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as Path);
    }

    public bool Equals(Path? other)
    {
        return other is not null &&
               EqualityComparer<SortedList<double, Place>>.Default.Equals(path, other.path);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(path);
    }

    public static bool operator ==(Path? left, Path? right)
    {
        return EqualityComparer<Path>.Default.Equals(left, right);
    }

    public static bool operator !=(Path? left, Path? right)
    {
        return !(left == right);
    }

    public IEnumerable<(double Time, Place Place)> Slice(double from, double to)
    {
        int lower = path.LowerBound(from);
        int upper = path.UpperBound(to);
        return path.Keys.Skip(lower).Take(upper - lower).Zip(path.Values.Skip(lower).Take(upper - lower));
    }

    public string? Mode(double from, double to)
    {
        Dictionary<string, double> data = [];
        double last = from;
        string? lastActivity = null;
        foreach ((double Time, Place Place) kv in Slice(from, to))
        {
            if (!string.IsNullOrWhiteSpace(lastActivity))
            {
                double val = data.GetValueOrDefault(lastActivity, 0);
                val += kv.Time - last;
                data[lastActivity] = val;
            }
            lastActivity = kv.Place.Name;
            last = kv.Time;
        }
        if (!string.IsNullOrWhiteSpace(lastActivity))
        {
            double val = data.GetValueOrDefault(lastActivity, 0);
            val += to - last;
            data[lastActivity] = val;
        }
        return !data.Any() ? null : data.MaxBy(kv => kv.Value).Key;
    }
}
