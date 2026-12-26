namespace HumanActivityRecognition.Net.Distances;

/// <summary>The values of one distance measure for all traces of an experiment ("Real", "Trace01000", ...) and sensor setup.</summary>
public sealed class DistanceResult
{
    /// <summary>
    /// The path is also evaluated without the time slices in which these activities really happened,
    /// in the same way as in analysis_wo_none.csv and analysis_wo_none_enter_leave.csv.
    /// </summary>
    public static readonly (string Suffix, string[] IgnoredActivities)[] Variants =
    [
        ("", []),
        ("_wo_none", ["(none)"]),
        ("_wo_none_enter_leave", ["(none)", "enter_home", "leave_home"])
    ];

    public Distance Distance { get; }
    public string Experiment { get; }
    public string Sensors { get; }

    private readonly (string Trace, Value[] Values)[] traces;
    private readonly record struct Value(int TimeSlices, double Distance, double NormalizationFactor, double Quality);

    public DistanceResult(Distance distance, string experiment, string sensors, IEnumerable<(string Trace, string[] Actual, string[] Decoded)> paths)
    {
        Distance = distance;
        Experiment = experiment;
        Sensors = sensors;
        traces = paths.Select(path => (path.Trace, Variants.Select(variant => Evaluate(path.Actual, path.Decoded, variant.IgnoredActivities)).ToArray())).ToArray();
    }

    /// <summary>Type-3 reconstruction quality of every trace.</summary>
    /// <param name="variant">Index in <see cref="Variants"/>.</param>
    public double[] Quality(int variant) => traces.Select(trace => trace.Values[variant].Quality).ToArray();

    private Value Evaluate(string[] actual, string[] decoded, string[] ignoredActivities)
    {
        if (ignoredActivities.Length > 0)
        {
            int[] slices = Enumerable.Range(0, actual.Length).Where(i => !ignoredActivities.Contains(actual[i], StringComparer.OrdinalIgnoreCase)).ToArray();
            (actual, decoded) = (Array.ConvertAll(slices, i => actual[i]), Array.ConvertAll(slices, i => decoded[i]));
        }
        return new(actual.Length, Distance.Calculate(actual, decoded), Distance.NormalizationFactor(actual), Distance.ReconstructionQuality(actual, decoded));
    }

    /// <summary>Writes one line per trace.</summary>
    public void Write(FileInfo file)
    {
        string[] columns = ["trace", .. Variants.SelectMany(variant => new[] { "time_slices", "distance", "normalization", "quality" }.Select(name => name + variant.Suffix))];
        object[,] table = new object[traces.Length + 1, columns.Length];
        for (int x = 0; x < columns.Length; x++) table[0, x] = columns[x];
        for (int y = 0; y < traces.Length; y++)
        {
            object[] row = [traces[y].Trace, .. traces[y].Values.SelectMany(value => new object[] { value.TimeSlices, value.Distance, value.NormalizationFactor, value.Quality })];
            for (int x = 0; x < columns.Length; x++) table[y + 1, x] = row[x];
        }
        file.Directory!.Create();
        File.WriteAllText(file.FullName, ASCIITable.ToCSV(table));
    }
}
