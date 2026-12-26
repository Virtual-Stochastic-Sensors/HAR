namespace HumanActivityRecognition.Net.Distances;

/// <summary>
/// Distance between the real path and the decoded path, used for the type-3 reconstruction quality:
/// 1 - E[distance] / normalization factor.
/// A path is given as the list of its activities, one per time slice. Activity names are not case-sensitive.
/// To add a new measure, derive from this class and add it to <see cref="All"/>.
/// </summary>
public abstract class Distance
{
    /// <summary>All available measures.</summary>
    public static IReadOnlyList<Distance> All { get; } = [new Hamming(), new EqualWeightsDistance()];

    protected static StringComparer Comparer => StringComparer.OrdinalIgnoreCase;

    /// <summary>Name used to select the measure and as folder name for its results.</summary>
    public abstract string Name { get; }

    /// <summary>Distance between the two paths, not normalized.</summary>
    public double Calculate(IReadOnlyList<string> actual, IReadOnlyList<string> decoded)
    {
        return actual.Count != decoded.Count
            ? throw new ArgumentException("Both paths must have the same number of time slices.", nameof(decoded))
            : CalculateCore(actual, decoded);
    }

    /// <summary>The largest possible distance to the path <paramref name="actual"/>.</summary>
    public abstract double NormalizationFactor(IReadOnlyList<string> actual);

    /// <summary>Type-3 reconstruction quality of a single trace, in [0;1]. NaN if the path is empty.</summary>
    public double ReconstructionQuality(IReadOnlyList<string> actual, IReadOnlyList<string> decoded)
        => actual.Count == 0 && decoded.Count == 0 ? double.NaN : 1 - (Calculate(actual, decoded) / NormalizationFactor(actual));

    protected abstract double CalculateCore(IReadOnlyList<string> actual, IReadOnlyList<string> decoded);

    /// <summary>Finds a measure by its name.</summary>
    public static Distance Parse(string name)
        => All.FirstOrDefault(distance => Comparer.Equals(distance.Name, name))
        ?? throw new ArgumentException($"Unknown distance measure '{name}'. Available: {string.Join(", ", All.Select(distance => distance.Name))}", nameof(name));

    public override string ToString() => Name;
}
