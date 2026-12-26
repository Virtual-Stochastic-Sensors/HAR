using MathNet.Numerics.Distributions;
using MathNet.Numerics.Statistics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HumanActivityRecognition.Net;
public static class StatisticalAnalysis
{
    /// <summary>Confidence level of the reported intervals (99%, see Data/ReadMe.md).</summary>
    public const double CONFIDENCE_LEVEL = 0.99;
    /// <summary>Significance level alpha = 1 - confidence level.</summary>
    public const double ALPHA = 1 - CONFIDENCE_LEVEL;

    public static (double minCI, double maxCI) ConfidenceIntervalTwoTailed(double alpha, params double[] values)
    {
        return ConfidenceIntervalTwoTailed((IEnumerable<double>)values, alpha);
    }
    public static (double minCI, double maxCI) ConfidenceIntervalTwoTailed(this double[] values, double alpha)
    {
        return ConfidenceIntervalTwoTailed((IEnumerable<double>)values, alpha);
    }

    public static (double minCI, double maxCI) ConfidenceIntervalTwoTailed(this IEnumerable<double> values, double alpha)
    {
        if (values is not ICollection<double> collection)
            collection = values.ToList();

        int count = collection.Count;
        (double mean, double sigma) = collection.MeanStandardDeviation();
        sigma /= Math.Sqrt(count); // standard error of mean(values)
        double ciW_2 = StudentT.InvCDF(0, 1, count - 1, 1 - (alpha / 2));
        return (mean - (sigma * ciW_2), mean + (sigma * ciW_2));
    }



    public static double ConfidenceIntervalWidth(double alpha, bool twoTailed = true, params double[] values)
    {
        return ConfidenceIntervalWidth((IEnumerable<double>)values, alpha, twoTailed);
    }

    public static double ConfidenceIntervalWidth(this double[] values, double alpha, bool twoTailed = true)
    {
        return ConfidenceIntervalWidth((IEnumerable<double>)values, alpha, twoTailed);
    }

    public static double ConfidenceIntervalWidth(this IEnumerable<double> values, double alpha, bool twoTailed)
    {
        if (values is not ICollection<double> collection)
            collection = values.ToList();

        int count = collection.Count;

        double sigma = collection.StandardDeviation();
        sigma /= Math.Sqrt(count); // standard error of mean(values)
        return twoTailed
            ? 2 * sigma * StudentT.InvCDF(0, 1, count - 1, 1 - (alpha / 2))
            : sigma * StudentT.InvCDF(0, 1, count - 1, 1 - alpha);
    }

    public static Results GetAccuracy(ASPN.Net.SingleToken.Path path, Dictionary<string, List<double>> decoding)
    {
        Results results = new();
        int count = decoding.First().Value.Count;
        string lastActivity = "(none)";
        for (int i = 0; i < count; i++)
        {
            lastActivity = path.Mode(i, i + 1) ?? lastActivity;
            if (string.IsNullOrWhiteSpace(lastActivity)) lastActivity = "(none)";
            string predictedAcitvity = decoding.MaxBy(kv => kv.Value[i]).Key;
            results.Add(lastActivity, predictedAcitvity);
        }
        return results;
    }

    public static Results GetResults(ASPN.Net.SingleToken.Path path, ASPN.Net.SingleToken.Path decodedPath)
        => GetResults(GetActualActivities(path, decodedPath), GetDecodedActivities(decodedPath));

    public static Results GetResults(string[] actual, string[] decoded)
    {
        Results results = new();
        for (int i = 0; i < actual.Length; i++)
            results.Add(actual[i], decoded[i]);
        return results;
    }

    /// <summary>The activity of the real path in every time slice of <paramref name="decodedPath"/>.</summary>
    public static string[] GetActualActivities(ASPN.Net.SingleToken.Path path, ASPN.Net.SingleToken.Path decodedPath)
    {
        double[] times = [.. decodedPath.Keys];
        string[] activities = new string[times.Length];
        string lastActivity = "(none)";
        for (int i = 0; i < times.Length; i++)
        {
            lastActivity = path.Mode(times[i], (i < times.Length - 1) ? times[i + 1] : double.MaxValue) ?? lastActivity;
            if (string.IsNullOrWhiteSpace(lastActivity)) lastActivity = "(none)";
            activities[i] = lastActivity;
        }
        return activities;
    }

    /// <summary>The decoded activity in every time slice, transitions between two activities count as "(none)".</summary>
    public static string[] GetDecodedActivities(ASPN.Net.SingleToken.Path decodedPath)
        => decodedPath.Values.Select(place => place.Name.Contains("->") ? "(none)" : place.Name).ToArray();

    /// <summary>Mean macro-average F1-score with confidence interval for every experiment and sensor setup.</summary>
    public static string[,] GetResultSummery((string ExperimentName, string SensorString, Results[] Results)[] experiments, CultureInfo? culture = default)
        => GetSummary(experiments.Select(exp => (exp.ExperimentName, exp.SensorString, exp.Results.Select(r => r.FScore(Results.AverageType.MarcoAverage)).ToArray())), culture);

    /// <summary>Mean with confidence interval for every experiment (rows) and sensor setup (columns).</summary>
    public static string[,] GetSummary(IEnumerable<(string ExperimentName, string SensorString, double[] Values)> experiments, CultureInfo? culture = default)
    {
        Dictionary<string, Dictionary<string, double[]>> exps = [];
        List<string> sensorStrings = [];

        foreach ((string ExperimentName, string SensorString, double[] Values) exp in experiments)
        {
            if (!exps.TryGetValue(exp.ExperimentName, out Dictionary<string, double[]>? innerDic))
                exps[exp.ExperimentName] = innerDic = [];
            innerDic.Add(exp.SensorString, exp.Values);
            if (!sensorStrings.Contains(exp.SensorString)) sensorStrings.Add(exp.SensorString);
        }
        sensorStrings.Sort((s1, s2) => GetSensorCount(s1).CompareTo(GetSensorCount(s2)));
        string[,] table = new string[exps.Count + 1, 1 + sensorStrings.Count + 1 + sensorStrings.Count];
        ref byte reference = ref MemoryMarshal.GetArrayDataReference(table);
        Span<string> span = MemoryMarshal.CreateSpan(ref Unsafe.As<byte, string>(ref reference), table.Length);
        span.Fill(string.Empty);
        table[0, 0] = "Experiment";
        //table[0, 1] = "F1-Score";
        for (int i = 0; i < sensorStrings.Count; i++) table[0, i + 1] = $"\"{sensorStrings[i]}\"";
        int row = 1;
        foreach (KeyValuePair<string, Dictionary<string, double[]>> exp in exps.OrderBy(exp => exp.Key))
        {
            table[row, 0] = exp.Key;
            foreach (KeyValuePair<string, double[]> kv in exp.Value)
            {
                (double ciMin, double ciMax) = kv.Value.ConfidenceIntervalTwoTailed(ALPHA);
                double mean = (ciMin + ciMax) / 2;
                table[row, sensorStrings.IndexOf(kv.Key) + 1] = mean.ToString(culture);
                table[row, sensorStrings.IndexOf(kv.Key) + 2 + sensorStrings.Count] = $"+/-{((ciMax - ciMin) / 2).ToString(culture)}";
            }
            row++;
        }
        return table;
    }



    private static int GetSensorCount(string key)
    {
        const int all = 31;
        if (key == "+all") return all;
        if (key == "-all") return 0;
        int c = key.Count(ch => ch == ',') + 1;
        return key.StartsWith('+') ? c : all - c;
    }
}
