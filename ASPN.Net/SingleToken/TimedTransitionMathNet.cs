using MathNet.Numerics.Distributions;
using System.Reflection;

namespace ASPN.Net.SingleToken;

public static class TimedTransitionMathNet
{
    public static TimedTransition Create(string Id, IContinuousDistribution Distribution)
    {
        return (TimedTransition)Activator.CreateInstance(typeof(TimedTransitionMathNet<>).MakeGenericType(Distribution.GetType()), Id, Distribution)!;
    }
    public static TimedTransition? Create(string Id, string DistName, params object[] parameters)
    {
        Type interfaceType = typeof(IContinuousDistribution);
        Type[] parameterTypes = parameters.Select(parameters => parameters.GetType()).ToArray();
        object? dist = AppDomain.CurrentDomain.GetAssemblies()
                               .SelectMany(ass => ass.GetTypes())
                               .Where(interfaceType.IsAssignableFrom)
                               .Where(type => type.Name.Equals(DistName, StringComparison.OrdinalIgnoreCase))
                               .Select(type => type.GetConstructor(parameterTypes))
                               .Where(constructor => constructor is not null)
                               .FirstOrDefault()?.Invoke(parameters);
        return dist is null ? null : Create(Id, (IContinuousDistribution)dist);
    }
}

public class TimedTransitionMathNet<T>(string Id, T Distribution) : TimedTransition(Id), IEquatable<TimedTransitionMathNet<T>?> where T : MathNet.Numerics.Distributions.IContinuousDistribution
{

    public T Distribution { get; } = Distribution;
    public override double CDF(double tau)
    {
        return Distribution.CumulativeDistribution(tau);
    }

    public override double PDF(double tau)
    {
        return Distribution.Density(tau);
    }

    public override double Sample()
    {
        return Distribution.Sample();
    }



    public override string ToString()
    {
        return $"{Id}[{Distribution}]";
    }
    public override bool Equals(Transition? other) => Equals(other as TimedTransitionMathNet<T>);
    public override bool Equals(object? obj) => Equals(obj as TimedTransitionMathNet<T>);
    public bool Equals(TimedTransitionMathNet<T>? other) => other is not null && base.Equals(other) && EqualityComparer<T>.Default.Equals(Distribution, other.Distribution);
    public override int GetHashCode() => HashCode.Combine(base.GetHashCode(), Type, Id, Distribution);

    public static bool operator ==(TimedTransitionMathNet<T>? left, TimedTransitionMathNet<T>? right) => EqualityComparer<TimedTransitionMathNet<T>>.Default.Equals(left, right);
    public static bool operator !=(TimedTransitionMathNet<T>? left, TimedTransitionMathNet<T>? right) => !(left == right);
}
