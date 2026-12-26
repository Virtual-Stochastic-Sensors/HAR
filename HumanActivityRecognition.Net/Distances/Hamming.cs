namespace HumanActivityRecognition.Net.Distances;

/// <summary>
/// Number of time slices with a wrong activity, normalized by the path length.
/// The reconstruction quality is equal to the accuracy.
/// </summary>
public sealed class Hamming : Distance
{
    public override string Name => "Hamming";

    public override double NormalizationFactor(IReadOnlyList<string> actual) => actual.Count;

    protected override double CalculateCore(IReadOnlyList<string> actual, IReadOnlyList<string> decoded)
    {
        int wrong = 0;
        for (int i = 0; i < actual.Count; i++)
            if (!Comparer.Equals(actual[i], decoded[i]))
                wrong++;
        return wrong;
    }
}
