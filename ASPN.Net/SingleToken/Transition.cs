
namespace ASPN.Net.SingleToken;

public enum TransitionType
{
    TimedTransition,
    ImmediateTransition,
}

public record struct TransitionId(int Id) : IComparable<TransitionId>
{
    public int CompareTo(TransitionId other) => Id.CompareTo(other.Id);

    public static bool operator <(TransitionId left, TransitionId right) => left.CompareTo(right) < 0;
    public static bool operator >(TransitionId left, TransitionId right) => left.CompareTo(right) > 0;
    public static bool operator <=(TransitionId left, TransitionId right) => left.CompareTo(right) <= 0;
    public static bool operator >=(TransitionId left, TransitionId right) => left.CompareTo(right) >= 0;
}

public abstract class Transition(string Id, TransitionType Type) : IEquatable<Transition?>
{
    public TransitionType Type { get; } = Type;
    public string Id { get; } = Id;

    public override bool Equals(object? obj) => Equals(obj as Transition);
    public virtual bool Equals(Transition? other) => other is not null && Type == other.Type && Id == other.Id;
    public override int GetHashCode() => HashCode.Combine(Type, Id);

    public static bool operator ==(Transition? left, Transition? right) => EqualityComparer<Transition>.Default.Equals(left, right);
    public static bool operator !=(Transition? left, Transition? right) => !(left == right);
}
