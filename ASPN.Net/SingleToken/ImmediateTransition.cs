
namespace ASPN.Net.SingleToken;

public class ImmediateTransition(string Id, double Probability) : Transition(Id, TransitionType.ImmediateTransition), IEquatable<ImmediateTransition?>
{
    public double Probability { get; } = Probability;

    public override bool Equals(object? obj) => Equals(obj as ImmediateTransition);
    public bool Equals(ImmediateTransition? other) => other is not null && base.Equals(other) && Type == other.Type && Id == other.Id && Probability == other.Probability;
    public override int GetHashCode() => HashCode.Combine(base.GetHashCode(), Type, Id, Probability);

    public override string ToString()
    {
        return $"Immediate({Probability})";
    }
    public override bool Equals(Transition? other) => Equals(other as ImmediateTransition);
    public static bool operator ==(ImmediateTransition? left, ImmediateTransition? right) => EqualityComparer<ImmediateTransition>.Default.Equals(left, right);
    public static bool operator !=(ImmediateTransition? left, ImmediateTransition? right) => !(left == right);
}
