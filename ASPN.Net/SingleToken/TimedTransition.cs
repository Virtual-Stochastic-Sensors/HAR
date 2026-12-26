
namespace ASPN.Net.SingleToken;

public abstract class TimedTransition(string Id) : Transition(Id, TransitionType.TimedTransition), IEquatable<TimedTransition?>
{
    public abstract double Sample();
    public abstract double CDF(double tau);
    public abstract double PDF(double tau);
    public virtual double HRF(double tau)
    {
        return PDF(tau) / (1 - CDF(tau));
    }

    public virtual double FiringProbability(double tau, double delta)
    {
        return (CDF(tau + delta) - CDF(tau)) / (1 - CDF(tau));
    }

    public override bool Equals(object? obj) => Equals(obj as TimedTransition);
    public bool Equals(TimedTransition? other) => other is not null && base.Equals(other) && Type == other.Type && Id == other.Id;
    public override int GetHashCode() => HashCode.Combine(base.GetHashCode(), Type, Id);

    public static bool operator ==(TimedTransition? left, TimedTransition? right) => EqualityComparer<TimedTransition>.Default.Equals(left, right);
    public static bool operator !=(TimedTransition? left, TimedTransition? right) => !(left == right);
}
