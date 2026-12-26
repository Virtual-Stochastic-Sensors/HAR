namespace HumanActivityRecognition.Net.Distances;

/// <summary>
/// Weighted Hamming distance in which every activity of the real path has the same influence, regardless of its duration.
/// A wrong time slice counts 1 / (time slices of its real activity), and the sum is divided by the number of activities.
/// The distance is already in [0;1]. The reconstruction quality is equal to the macro-average recall.
/// </summary>
public sealed class EqualWeightsDistance : Distance
{
    public override string Name => "EqualWeights";

    public override double NormalizationFactor(IReadOnlyList<string> actual) => 1;

    protected override double CalculateCore(IReadOnlyList<string> actual, IReadOnlyList<string> decoded)
    {
        if (actual.Count == 0) return 0;

        Dictionary<string, (int Total, int Wrong)> activities = new(Comparer);
        for (int i = 0; i < actual.Count; i++)
        {
            (int total, int wrong) = activities.GetValueOrDefault(actual[i]);
            activities[actual[i]] = (total + 1, Comparer.Equals(actual[i], decoded[i]) ? wrong : wrong + 1);
        }
        return activities.Values.Sum(activity => (double)activity.Wrong / activity.Total) / activities.Count;
    }
}
