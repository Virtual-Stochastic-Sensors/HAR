using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace ASPN.Net.SingleToken;

public interface IProxel<TSelf, TProbability> : IEquatable<TSelf> where TProbability : IFloatingPoint<TProbability>
{
    double Time { get; set; }
    TProbability Probability { get; set; }
    ExtendedState State { get; set; }

    TSelf CreateChild(double delta, double probMul, ExtendedState state);

    TSelf CreateChild(double probMul, ExtendedState state);
    public TSelf CreateChild(double delta, double probMul, PlaceId id, double tau) => CreateChild(delta, probMul, new ExtendedState(id, tau));

    void Free();
}

public class ProxelParent<TProbability> : IProxel<ProxelParent<TProbability>, TProbability>, IEquatable<ProxelParent<TProbability>> where TProbability : IFloatingPoint<TProbability>
{
    public ProxelParent(ProxelParent<TProbability>? parent, double time, TProbability probabiliy, ExtendedState state)
    {
        Parent = parent;
        Time = time;
        Probability = probabiliy;
        State = state;
    }

    public ProxelParent(double time, TProbability probabiliy, ExtendedState state)
    {
        Time = time;
        Probability = probabiliy;
        State = state;
    }


    public ProxelParent<TProbability>? Parent { get; set; }
    public double Time { get; set; }
    public TProbability Probability { get; set; }
    public ExtendedState State { get; set; }

    public PlaceId PlaceId => State.PlaceId;
    public double Tau => State.Tau;

    public override bool Equals(object? obj)
    {
        return Equals(obj as ProxelParent<TProbability>);
    }

    public bool Equals(ProxelParent<TProbability>? other)
    {
        return other is not null &&
               Time == other.Time &&
               EqualityComparer<TProbability>.Default.Equals(Probability, other.Probability) &&
               State.Equals(other.State);
    }

    public bool Equals(IProxel<ProxelParent<TProbability>, TProbability>? other)
    {
        return other is ProxelParent<TProbability> _other && Equals(_other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Time, Probability, State);
    }

    public ProxelParent<TProbability> CreateChild(double delta, double probMul, ExtendedState state)
    {
        return new ProxelParent<TProbability>(this, Time + delta, Probability * TProbability.CreateSaturating(probMul), state);
    }

    public ProxelParent<TProbability> CreateChild(double probMul, ExtendedState state)
    {
        return new ProxelParent<TProbability>(this.Parent, Time, Probability * TProbability.CreateSaturating(probMul), state);
    }

    public static bool operator ==(ProxelParent<TProbability>? left, ProxelParent<TProbability>? right)
    {
        return EqualityComparer<ProxelParent<TProbability>>.Default.Equals(left, right);
    }

    public static bool operator !=(ProxelParent<TProbability>? left, ProxelParent<TProbability>? right)
    {
        return !(left == right);
    }

    public Path GetPath(ASPN network)
    {
        Dictionary<double, Place> path = [];
        ProxelParent<TProbability>? proxel = this;
        while (proxel != null)
        {
            path.Add(proxel.Time, network[proxel.PlaceId]);
            proxel = proxel.Parent;
        }


        return new Path(path);
    }

    public override string ToString() => $"Id: {State.PlaceId.Id}/ Tau: {State.Tau}s ({Probability:P1})";
    void IProxel<ProxelParent<TProbability>, TProbability>.Free() { }
}

public class ProxelStateComparer<TProxel, TProbability> : IEqualityComparer<TProxel> where TProbability : IFloatingPoint<TProbability> where TProxel : IProxel<TProxel, TProbability>
{
    public bool Equals(TProxel? x, TProxel? y) => x?.Time == y?.Time && x?.State == y?.State;
    public int GetHashCode([DisallowNull] TProxel obj) => HashCode.Combine(obj.Time, obj.State);
}

public struct Proxel<TProbability> : IProxel<Proxel<TProbability>, TProbability>, IEquatable<Proxel<TProbability>> where TProbability : IFloatingPoint<TProbability>
{
    public Proxel(double time, TProbability probabiliy, ExtendedState state)
    {
        Time = time;
        Probability = probabiliy;
        State = state;
    }

    public double Time { get; set; }
    public TProbability Probability { get; set; }
    public ExtendedState State { get; set; }

    public readonly PlaceId PlaceId => State.PlaceId;
    public readonly double Tau => State.Tau;

    public readonly override bool Equals(object? obj)
    {
        return obj is Proxel<TProbability> p && Equals(p);
    }

    public readonly bool Equals(Proxel<TProbability>? other)
    {
        return other is not null &&
               Time == other.Value.Time &&
               EqualityComparer<TProbability>.Default.Equals(Probability, other.Value.Probability) &&
               State.Equals(other.Value.State);
    }
    public readonly Proxel<TProbability> CreateChild(double delta, double probMul, ExtendedState state)
    {
        return new Proxel<TProbability>(Time + delta, Probability * TProbability.CreateSaturating(probMul), state);
    }

    public readonly Proxel<TProbability> CreateChild(double probMul, ExtendedState state)
    {
        return new Proxel<TProbability>(Time, Probability * TProbability.CreateSaturating(probMul), state);
    }

    public readonly override string ToString() => $"Id: {State.PlaceId.Id}/ Tau: {State.Tau}s ({Probability:P1})";
    public readonly bool Equals(Proxel<TProbability> other) => Time == other.Time && EqualityComparer<TProbability>.Default.Equals(Probability, other.Probability) && State.Equals(other.State);
    public readonly override int GetHashCode() => HashCode.Combine(Time, Probability, State);
    readonly void IProxel<Proxel<TProbability>, TProbability>.Free() { }

    public static bool operator ==(Proxel<TProbability> left, Proxel<TProbability> right) => left.Equals(right);
    public static bool operator !=(Proxel<TProbability> left, Proxel<TProbability> right) => !(left == right);

}
