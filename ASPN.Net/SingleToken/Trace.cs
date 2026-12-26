using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace ASPN.Net.SingleToken;

public class Trace : IDictionary<double, TraceData>, IDictionary, IReadOnlyDictionary<double, TraceData>, IEquatable<Trace?>
{
    private SortedList<double, TraceData> trace = [];

    public void Shrink()
    {
        SortedList<double, TraceData> list = [];


        Dictionary<OutputSymbol, SensorState> sensorState = [];

        foreach (KeyValuePair<double, TraceData> kv in trace)
        {
            if (!sensorState.TryGetValue(kv.Value.Symbol, out SensorState lastState))
            {
                lastState = SensorState.Unknown;
            }

            if (lastState != kv.Value.SensorState || kv.Value.SensorState == SensorState.Trigger)
            {
                list.Add(kv.Key, kv.Value);
                sensorState[kv.Value.Symbol] = kv.Value.SensorState;
            }
        }
        trace = list;
    }

    public TraceData this[double key] { get => ((IDictionary<double, TraceData>)trace)[key]; set => ((IDictionary<double, TraceData>)trace)[key] = value; }
    object? IDictionary.this[object key] { get => ((IDictionary)trace)[key]; set => ((IDictionary)trace)[key] = value; }

    public ICollection<double> Keys => ((IDictionary<double, TraceData>)trace).Keys;

    public ICollection<TraceData> Values => ((IDictionary<double, TraceData>)trace).Values;

    public int Count => ((ICollection<KeyValuePair<double, TraceData>>)trace).Count;

    public bool IsReadOnly => ((ICollection<KeyValuePair<double, TraceData>>)trace).IsReadOnly;

    bool IDictionary.IsFixedSize => ((IDictionary)trace).IsFixedSize;

    bool ICollection.IsSynchronized => ((ICollection)trace).IsSynchronized;

    object ICollection.SyncRoot => ((ICollection)trace).SyncRoot;

    ICollection IDictionary.Keys => ((IDictionary)trace).Keys;

    IEnumerable<double> IReadOnlyDictionary<double, TraceData>.Keys => ((IReadOnlyDictionary<double, TraceData>)trace).Keys;

    ICollection IDictionary.Values => ((IDictionary)trace).Values;

    IEnumerable<TraceData> IReadOnlyDictionary<double, TraceData>.Values => ((IReadOnlyDictionary<double, TraceData>)trace).Values;

    public void Add(double key, TraceData value)
    {
        ((IDictionary<double, TraceData>)trace).Add(key, value);
    }

    public void Add(KeyValuePair<double, TraceData> item)
    {
        ((ICollection<KeyValuePair<double, TraceData>>)trace).Add(item);
    }

    void IDictionary.Add(object key, object? value)
    {
        ((IDictionary)trace).Add(key, value);
    }

    public void Clear()
    {
        ((ICollection<KeyValuePair<double, TraceData>>)trace).Clear();
    }

    public bool Contains(KeyValuePair<double, TraceData> item)
    {
        return ((ICollection<KeyValuePair<double, TraceData>>)trace).Contains(item);
    }

    bool IDictionary.Contains(object key)
    {
        return ((IDictionary)trace).Contains(key);
    }

    public bool ContainsKey(double key)
    {
        return ((IDictionary<double, TraceData>)trace).ContainsKey(key);
    }

    public void CopyTo(KeyValuePair<double, TraceData>[] array, int arrayIndex)
    {
        ((ICollection<KeyValuePair<double, TraceData>>)trace).CopyTo(array, arrayIndex);
    }

    public void CopyTo(Array array, int index)
    {
        ((ICollection)trace).CopyTo(array, index);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as Trace);
    }

    public bool Equals(Trace? other)
    {
        return other is not null &&
               EqualityComparer<SortedList<double, TraceData>>.Default.Equals(trace, other.trace);
    }

    public IEnumerator<KeyValuePair<double, TraceData>> GetEnumerator()
    {
        return ((IEnumerable<KeyValuePair<double, TraceData>>)trace).GetEnumerator();
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(trace);
    }

    public bool Remove(double key)
    {
        return ((IDictionary<double, TraceData>)trace).Remove(key);
    }

    public bool Remove(KeyValuePair<double, TraceData> item)
    {
        return ((ICollection<KeyValuePair<double, TraceData>>)trace).Remove(item);
    }

    void IDictionary.Remove(object key)
    {
        ((IDictionary)trace).Remove(key);
    }

    public override string ToString()
    {
        StringBuilder sb = new();
        _ = sb.Append("{ ");
        _ = sb.AppendJoin(", ", trace.Select(kv => $"{kv.Key}: {kv.Value}"));
        _ = sb.Append(" }");
        return sb.ToString();
    }

    public bool TryGetValue(double key, [MaybeNullWhen(false)] out TraceData value)
    {
        return ((IDictionary<double, TraceData>)trace).TryGetValue(key, out value);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable)trace).GetEnumerator();
    }

    IDictionaryEnumerator IDictionary.GetEnumerator()
    {
        return ((IDictionary)trace).GetEnumerator();
    }

    public static bool operator ==(Trace? left, Trace? right)
    {
        return EqualityComparer<Trace>.Default.Equals(left, right);
    }

    public static bool operator !=(Trace? left, Trace? right)
    {
        return !(left == right);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="from"></param>
    /// <param name="to"></param>
    /// <returns></returns>
    public IEnumerable<(double Time, TraceData TraceData)> Slice(double from, double to)
    {
        int lower = trace.LowerBound(from);
        int upper = trace.UpperBound(to);
        return trace.Keys.Skip(lower).Take(upper - lower).Zip(trace.Values.Skip(lower).Take(upper - lower));
    }
}

