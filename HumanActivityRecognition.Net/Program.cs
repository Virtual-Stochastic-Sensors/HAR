#define FinalResults
using ASPN.Net.SingleToken;
using HumanActivityRecognition.Net.Distances;
using MathNet.Numerics.Statistics;
using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;


namespace HumanActivityRecognition.Net;
internal partial class Program
{
    private static int Main(string[] args)
    {
        // the result files use the german number format, independent of the system settings
        CultureInfo.CurrentCulture = CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("de-DE");

        //string outFile = @"D:\Programme\HumanActivityRecognition\HumanActivityRecognition\shared_files\casas_aruba_2010\set_01\training\symbol_output_probs_60s.csv";
        //string distFile = @"D:\Programme\HumanActivityRecognition\HumanActivityRecognition\shared_files\casas_aruba_2010\set_01\training\theoretical_dists.csv";
        //string pathFile = @"D:\Programme\HumanActivityRecognition\HumanActivityRecognition\shared_files\casas_aruba_2010\set_01\test\trace_01.csv";

        //string emissionFile = @"D:\Programme\ASPN\HumanActivityRecognition.Net\Data\Model\output_place_60s.csv";
        //string timedFile = @"D:\Programme\ASPN\HumanActivityRecognition.Net\Data\Model\timed.csv";
        //string immediateFile = @"D:\Programme\ASPN\HumanActivityRecognition.Net\Data\Model\immediate.csv";

        if (args.Length < 1 || !Directory.Exists(args[0]))
        {
            Console.Error.WriteLine("Usage: HumanActivityRecognition.Net <path to Data directory> [distance measure...]");
            Console.Error.WriteLine($"Distance measures: {string.Join(", ", Distance.All)} (default: all)");
            return 1;
        }
        Distance[] distances;
        try
        {
            distances = args.Length > 1 ? args.Skip(1).Select(Distance.Parse).Distinct().ToArray() : [.. Distance.All];
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
        FileManager files = new(args[0]);

        //ASPN.Net.SingleToken.Trace trace = HARModelParser.ReadTrace(pathFile, TimeSpan.FromMinutes(1));
        //var path = HARModelParser.ReadPath(pathFile, TimeSpan.FromMinutes(1));
        //var testModels = HARModelParser.Create3StateASPNS(distFile, outFile, ignoredSensor: null);
        //var decoding = RunFialhoMüllerModels(testModels, trace);

        //var results = GetAccuracy(path, decoding);
        string[] sensors = Enumerable.Range(1, 31).Select<int, string>(i => $"M{i:000}").ToArray();
        string[] largeSensors = ["M007", "M019", "M020", "M024", "M027"];
        string[] smallSensors = sensors.Except(largeSensors).ToArray();
        string[] goodSensors = ["M003", "M007", "M008", "M010", "M012", "M015", "M017", "M018", "M019", "M020", "M022", "M023", "M024", "M031"]; // above average
        string[] goodF1 = ["M003", "M005", "M007", "M008", "M010", "M015", "M018", "M019", "M020", "M022", "M023", "M024", "M027", "M031"]; // above average

        string[] top10MacroF1Sim = ["M005", "M009", "M004", "M003", "M030", "M001", "M012", "M014", "M031", "M026"]; // 10 best sensors based on simulation results using f1 macro avg score (wo none and enter/leave)
        string[] bottom10MacroF1Sim = ["M008", "M016", "M007", "M011", "M022", "M020", "M010", "M015", "M024", "M025"]; // 10 worst sensors based on simulation results using f1 macro avg score (wo none and enter/leave)
        string[] top10WeightedF1Sim = ["M030", "M031", "M018", "M027", "M002", "M001", "M019", "M026", "M012", "M013"]; // 10 best sensors based on simulation results using f1 weighted avg score (wo none and enter/leave)
        string[] bottom10WeightedF1Sim = ["M021", "M025", "M008", "M028", "M023", "M022", "M017", "M011", "M024", "M010"]; // 10 worst sensors based on simulation results using f1 weigthed avg score (wo none and enter/leave)

        string[] top10AllSim = ["M009", "M026", "M012", "M014", "M001", "M013", "M004", "M019", "M006", "M018"]; // top 10 sensors sim wo n l e, see results.xlsx
        string[] bottom10AllSim = ["M023", "M028", "M017", "M021", "M024", "M010", "M022", "M025", "M011", "M008"]; // bottom 10 sensors sim wo n l e, see results.xlsx


        string[] top10AllReal = ["M009", "M014", "M030", "M026", "M001", "M004", "M013", "M006", "M005", "M002"]; // top 10 sensors real wo n l e, see results.xlsx
        string[] bottom10AllReal = ["M011", "M017", "M007", "M023", "M015", "M020", "M022", "M010", "M024", "M008"]; // bottom 10 sensors real wo n l e, see results.xlsx

        string[] top10HammingSim = ["M013", "M019", "M012", "M018", "M002", "M026", "M001", "M015", "M027", "M007"]; // top 10 sensors, quality_wo_none_enter_leave in Hamming/heatMap_sim.csv
        string[] bottom10HammingSim = ["M017", "M023", "M024", "M022", "M010", "M028", "M021", "M008", "M011", "M025"]; // bottom 10 sensors, quality_wo_none_enter_leave in Hamming/heatMap_sim.csv
        string[] top10HammingReal = ["M009", "M013", "M030", "M001", "M006", "M026", "M002", "M014", "M029", "M004"]; // top 10 sensors, quality_wo_none_enter_leave in Hamming/heatMap_real.csv
        string[] bottom10HammingReal = ["M018", "M019", "M015", "M007", "M022", "M008", "M023", "M020", "M024", "M010"]; // bottom 10 sensors, quality_wo_none_enter_leave in Hamming/heatMap_real.csv

        string[] top10EqualWeightsSim = ["M014", "M009", "M006", "M026", "M012", "M001", "M004", "M003", "M018", "M029"]; // top 10 sensors, quality_wo_none_enter_leave in EqualWeights/heatMap_sim.csv
        string[] bottom10EqualWeightsSim = ["M017", "M028", "M016", "M023", "M025", "M022", "M011", "M024", "M010", "M008"]; // bottom 10 sensors, quality_wo_none_enter_leave in EqualWeights/heatMap_sim.csv
        string[] top10EqualWeightsReal = ["M004", "M014", "M026", "M009", "M005", "M030", "M001", "M006", "M027", "M029"]; // top 10 sensors, quality_wo_none_enter_leave in EqualWeights/heatMap_real.csv
        string[] bottom10EqualWeightsReal = ["M023", "M017", "M007", "M020", "M011", "M015", "M010", "M022", "M024", "M008"]; // bottom 10 sensors, quality_wo_none_enter_leave in EqualWeights/heatMap_real.csv

        string[][] sensorToIgnore = Enumerable.Empty<string[]>()
#if !FinalResults
            .Append(sensors)                                        // ignore all
            .Append(largeSensors)                                   // ignore large room sensors
            .Append([])                                             // ignore nothing
            .Concat(Experiments.RandomizeExperiments(0x08a27a20))   // randomize experiments, seed: random.org
            .Append(smallSensors)                                   // ignore smalle sensors
            .Append(goodSensors)                                    // good sensors
            .Append(sensors.Except(goodSensors).ToArray())          // bad  sensors
            .Append(goodF1)                                         // good sensors (f1 weighted)
            .Append(sensors.Except(goodF1).ToArray())               // bad  sensors (f1 weighted)
            .Append(top10WeightedF1Sim)
            .Append(bottom10WeightedF1Sim)
            .Append(top10MacroF1Sim)
            .Append(bottom10MacroF1Sim)
            .Append(sensors.Except(top10WeightedF1Sim).ToArray())
            .Append(sensors.Except(bottom10WeightedF1Sim).ToArray())
            .Append(sensors.Except(top10MacroF1Sim).ToArray())
            .Append(sensors.Except(bottom10MacroF1Sim).ToArray())
#else
            // Results, see results.xlsx
            .Append(top10AllSim)
            .Append(bottom10AllSim)
            .Append(top10AllReal)
            .Append(bottom10AllReal)
            .Append(sensors.Except(top10AllSim).ToArray())
            .Append(sensors.Except(bottom10AllSim).ToArray())
            .Append(sensors.Except(top10AllReal).ToArray())
            .Append(sensors.Except(bottom10AllReal).ToArray())
            // best/worst sensors of each distance measure
            .Append(top10HammingSim)
            .Append(sensors.Except(top10HammingSim).ToArray())
            .Append(bottom10HammingSim)
            .Append(sensors.Except(bottom10HammingSim).ToArray())
            .Append(top10HammingReal)
            .Append(sensors.Except(top10HammingReal).ToArray())
            .Append(bottom10HammingReal)
            .Append(sensors.Except(bottom10HammingReal).ToArray())
            .Append(top10EqualWeightsSim)
            .Append(sensors.Except(top10EqualWeightsSim).ToArray())
            .Append(bottom10EqualWeightsSim)
            .Append(sensors.Except(bottom10EqualWeightsSim).ToArray())
            .Append(top10EqualWeightsReal)
            .Append(sensors.Except(top10EqualWeightsReal).ToArray())
            .Append(bottom10EqualWeightsReal)
            .Append(sensors.Except(bottom10EqualWeightsReal).ToArray())
            .DistinctBy(ignored => string.Join(',', ignored.Order())) // some of the lists contain the same sensors
#endif
            .ToArray();
        int[] traceLength = [1000, 2500, 5000, 7500, 10000, 15000, 20000];
        //SimulateModel(files, 1000, TimeSpan.FromDays(7).TotalSeconds);
        Experiments experiments = new(files);
        // leave one core free, but never pass 0 (throws on single-core machines)
        ParallelOptions parallelOptions = new() { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) };




        System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
#if FinalResults
        const string mode = "final results (best/worst sensors)";
#else
        const string mode = "all experiments";
#endif
        Progress.Log($"Mode: {mode}, {sensorToIgnore.Length} sensor setups, up to {parallelOptions.MaxDegreeOfParallelism} in parallel");
        Progress.Log("Finished traces are saved, the program can be stopped and started again at any time.");

        using (experiments.Progress = new("Step 1/5, decoding real traces", sensorToIgnore.Length, files.RealTraceFiles.Count()))
            _ = Parallel.ForEach(StrippedPartitioner(sensorToIgnore), parallelOptions, sensors => experiments.RunModelReal(true, sensors));

        // existing traces are kept, only missing ones are simulated; delete Data/Experiments/Simulated to get new ones
        Progress.Log("Step 2/5, simulating traces");
        experiments.SimulateModel(100, 20000);

        using (experiments.Progress = new("Step 3/5, decoding simulated traces", sensorToIgnore.Length, files.SimulatedTraceFiles.Count()))
            _ = Parallel.ForEach(StrippedPartitioner(sensorToIgnore), parallelOptions, sensors => experiments.RunModelSimulated(traceLength, true, sensors));

        Progress.Log($"Step 4/5, reading all results and writing the tables to {files.ExperimentsOutputPath.FullName}");

        (string ExprimentName, string sensors, Results[])[] results = experiments.ReadAllExperiments(sensorToIgnore).ToArray();
#if !FinalResults
        SaveResults(results, files, "analysis.csv");
        SaveResults(results.Select(tupel => (tupel.ExprimentName, tupel.sensors, tupel.Item3.Select(res => res.RemoveNone("(none)")).ToArray())).ToArray(), files, "analysis_wo_none.csv");
        SaveResults(results.Select(tupel => (tupel.ExprimentName, tupel.sensors, tupel.Item3.Select(res => res.RemoveLabels("(none)", "enter_home", "leave_home")).ToArray())).ToArray(), files, "analysis_wo_none_enter_leave.csv");

        SaveHeatMapResults(results, files, "heatMap.csv");
        SaveHeatMapResults(results.Select(tupel => (tupel.ExprimentName, tupel.sensors, tupel.Item3.Select(res => res.RemoveNone("(none)")).ToArray())).ToArray(), files, "heatMap_wo_none.csv");
        SaveHeatMapResults(results.Select(tupel => (tupel.ExprimentName, tupel.sensors, tupel.Item3.Select(res => res.RemoveLabels("(none)", "enter_home", "leave_home")).ToArray())).ToArray(), files, "heatMap_wo_none_enter_leave.csv");

        SaveHeatMapResults(results, files, "heatMap_real.csv", HeatMapType.Real);
        SaveHeatMapResults(results.Select(tupel => (tupel.ExprimentName, tupel.sensors, tupel.Item3.Select(res => res.RemoveNone("(none)")).ToArray())).ToArray(), files, "heatMap_wo_none_real.csv", HeatMapType.Real);
        SaveHeatMapResults(results.Select(tupel => (tupel.ExprimentName, tupel.sensors, tupel.Item3.Select(res => res.RemoveLabels("(none)", "enter_home", "leave_home")).ToArray())).ToArray(), files, "heatMap_wo_none_enter_leave_real.csv", HeatMapType.Real);

        SaveHeatMapResults(results, files, "heatMap_sim.csv", HeatMapType.BestSimulation);
        SaveHeatMapResults(results.Select(tupel => (tupel.ExprimentName, tupel.sensors, tupel.Item3.Select(res => res.RemoveNone("(none)")).ToArray())).ToArray(), files, "heatMap_wo_none_sim.csv", HeatMapType.BestSimulation);
        SaveHeatMapResults(results.Select(tupel => (tupel.ExprimentName, tupel.sensors, tupel.Item3.Select(res => res.RemoveLabels("(none)", "enter_home", "leave_home")).ToArray())).ToArray(), files, "heatMap_wo_none_enter_leave_sim.csv", HeatMapType.BestSimulation);
#else
        SaveResults(results.Select(tupel => (tupel.ExprimentName, tupel.sensors, tupel.Item3.Select(res => res.RemoveLabels("(none)", "enter_home", "leave_home")).ToArray())).ToArray(), files, "analysis_wo_none_enter_leave_final.csv");
#endif

        Progress.Log($"Step 5/5, distance measures: {string.Join(", ", distances.Select(distance => distance.Name))}");
        foreach (IGrouping<Distance, DistanceResult> group in experiments.RunDistances(distances, traceLength, sensorToIgnore, parallelOptions).GroupBy(result => result.Distance))
            SaveDistanceResults(files.GetDistanceOutputPath(group.Key), [.. group]);

        Progress.Log($"Done, total time {Progress.Format(time.Elapsed)}");

        return 0;
    }

    private static void SaveDistanceResults(DirectoryInfo dir, DistanceResult[] results)
    {
#if FinalResults
        const string suffix = "_final";
#else
        const string suffix = "";
#endif
        for (int i = 0; i < DistanceResult.Variants.Length; i++)
        {
            int variant = i;
            string[,] summary = StatisticalAnalysis.GetSummary(results.Select(result => (result.Experiment, result.Sensors, result.Quality(variant))));
            File.WriteAllText(System.IO.Path.Combine(dir.FullName, $"analysis{DistanceResult.Variants[i].Suffix}{suffix}.csv"), ASCIITable.ToCSV(summary));
        }
#if !FinalResults
        SaveDistanceHeatMap(dir, results, "heatMap.csv", HeatMapType.DiffRealBest);
        SaveDistanceHeatMap(dir, results, "heatMap_real.csv", HeatMapType.Real);
        SaveDistanceHeatMap(dir, results, "heatMap_sim.csv", HeatMapType.BestSimulation);
#endif
    }

    private static void SaveDistanceHeatMap(DirectoryInfo dir, DistanceResult[] results, string fileName, HeatMapType type)
    {
        string[] setups = results.Select(result => result.Sensors).Distinct().ToArray();
        string[] experiments = results.Select(result => result.Experiment).Distinct().ToArray();
        int real = type == HeatMapType.BestSimulation ? -1 : Array.IndexOf(experiments, "Real");
        int simulated = type == HeatMapType.Real ? -1 : Array.IndexOf(experiments, GetMaxTraceLength(experiments));

        using StreamWriter file = new(System.IO.Path.Combine(dir.FullName, fileName));
        file.WriteLine(";" + string.Join(';', Enumerable.Range(1, 31).Select(i => $"M{i:000}")));
        for (int variant = 0; variant < DistanceResult.Variants.Length; variant++)
        {
            DataTable means = new(new double[experiments.Length, setups.Length], setups, experiments);
            foreach (DistanceResult result in results)
                means[means.FindRow(result.Experiment), means.FindColumn(result.Sensors)] = result.Quality(variant).Mean();
            file.WriteLine($"quality{DistanceResult.Variants[variant].Suffix};{string.Join(';', means.GetSensorsHeatMap(simulated, real))}");
        }
    }

    private static DataTable CreateDataTables((string ExprimentName, string sensors, Results[])[] results, HeatMapType type)
    {
        int width = results.DistinctBy(sel => sel.sensors, StringComparer.OrdinalIgnoreCase).Count();
        int height = results.DistinctBy(sel => sel.ExprimentName, StringComparer.OrdinalIgnoreCase).Count();
        DataTable f1 = new(width, height);
        DataTable pr = new(width, height);
        DataTable rc = new(width, height);

        DataTable f1Macro = new(width, height);
        DataTable prMacro = new(width, height);
        DataTable rcMacro = new(width, height);
        int i = 0;
        foreach (string? sensors in results.DistinctBy(sel => sel.sensors, StringComparer.OrdinalIgnoreCase).Select(sel => sel.sensors))
        {
            f1.Headers[i] = sensors;
            pr.Headers[i] = sensors;
            rc.Headers[i] = sensors;
            f1Macro.Headers[i] = sensors;
            prMacro.Headers[i] = sensors;
            rcMacro.Headers[i] = sensors;
            i++;
        }
        i = 0;
        foreach (string? exp in results.DistinctBy(sel => sel.ExprimentName, StringComparer.OrdinalIgnoreCase).Select(sel => sel.ExprimentName))
        {
            f1.Categories[i] = exp;
            pr.Categories[i] = exp;
            rc.Categories[i] = exp;
            f1Macro.Categories[i] = exp;
            prMacro.Categories[i] = exp;
            rcMacro.Categories[i] = exp;
            i++;
        }


        foreach ((string ExprimentName, string sensors, Results[]) tupel in results)
        {
            int y = f1.FindRow(tupel.ExprimentName, StringComparer.OrdinalIgnoreCase);
            int x = f1.FindColumn(tupel.sensors, StringComparer.OrdinalIgnoreCase);

            f1[y, x] = tupel.Item3.Select(res => res.FScore(Results.AverageType.WeightedAverage)).Mean();
            pr[y, x] = tupel.Item3.Select(res => res.Precision(Results.AverageType.WeightedAverage)).Mean();
            rc[y, x] = tupel.Item3.Select(res => res.Recall(Results.AverageType.WeightedAverage)).Mean();

            f1Macro[y, x] = tupel.Item3.Select(res => res.FScore(Results.AverageType.MarcoAverage)).Mean();
            prMacro[y, x] = tupel.Item3.Select(res => res.Precision(Results.AverageType.MarcoAverage)).Mean();
            rcMacro[y, x] = tupel.Item3.Select(res => res.Recall(Results.AverageType.MarcoAverage)).Mean();
        }


        int real = f1.FindRow("Real", StringComparer.OrdinalIgnoreCase);
        int maxTrace = f1.FindRow(GetMaxTraceLength(f1.Categories)!);
        if (type == HeatMapType.BestSimulation) real = -1;
        else if (type == HeatMapType.Real) maxTrace = -1;

        DataTable ret = new(31, 6);
        Span<double> span = AsSpan<double>(ret.Data);
        Enumerable.Range(1, 31).Select(i => $"M{i:000}").ToList().CopyTo(ret.Headers);
        f1.GetSensorsHeatMap(maxTrace, real).CopyTo(span[..]);
        pr.GetSensorsHeatMap(maxTrace, real).CopyTo(span[(1 * 31)..]);
        rc.GetSensorsHeatMap(maxTrace, real).CopyTo(span[(2 * 31)..]);

        f1Macro.GetSensorsHeatMap(maxTrace, real).CopyTo(span[(3 * 31)..]);
        prMacro.GetSensorsHeatMap(maxTrace, real).CopyTo(span[(4 * 31)..]);
        rcMacro.GetSensorsHeatMap(maxTrace, real).CopyTo(span[(5 * 31)..]);

        return ret;
    }
    public static Span<T> AsSpan<T>(Array array)
    {
        return MemoryMarshal.CreateSpan(ref Unsafe.As<byte, T>(ref MemoryMarshal.GetArrayDataReference(array)), array.Length);
    }

    private static string? GetMaxTraceLength(string[] categories)
    {
        return categories.MaxBy(cat =>
        {
            Match match = TraceNoRegex().Match(cat);
            return !match.Success ? int.MinValue : int.Parse(match.Groups["no"].Value);
        });
    }
    public enum HeatMapType { DiffRealBest, BestSimulation, Real }
    private static void SaveHeatMapResults((string ExprimentName, string sensors, Results[])[] results, FileManager files, string fileName, HeatMapType type = HeatMapType.DiffRealBest)
    {
        DataTable data = CreateDataTables(results, type);
        DirectoryInfo resultDir = files.ExperimentsOutputPath;
        string analysis = System.IO.Path.Combine(resultDir.FullName, fileName);
        using StreamWriter file = new(analysis);
        file.Write(";"); file.WriteLine(string.Join(';', data.Headers));
        file.Write("F1-Score;"); file.WriteLine(JoinRow(';', data.Data, 0));
        file.Write("Precision;"); file.WriteLine(JoinRow(';', data.Data, 1));
        file.Write("Recall;"); file.WriteLine(JoinRow(';', data.Data, 2));

        file.Write("F1-Score-Macro;"); file.WriteLine(JoinRow(';', data.Data, 3));
        file.Write("Precision-Macro;"); file.WriteLine(JoinRow(';', data.Data, 4));
        file.Write("Recall-Macro;"); file.WriteLine(JoinRow(';', data.Data, 5));

    }

    public static string JoinRow<T>(char seperator, T[,] array, int row)
    {
        return string.Join(seperator, Enumerable.Range(0, array.GetLength(1)).Select(col => array[row, col]));
    }

    private static Partitioner<string[]> StrippedPartitioner(string[][] sensorToIgnore)
    {
        return Partitioner.Create(sensorToIgnore, EnumerablePartitionerOptions.NoBuffering);
    }

    private static void SaveResults((string ExprimentName, string sensors, Results[])[] results, FileManager files, string filename)
    {
        string[,] csvtable = StatisticalAnalysis.GetResultSummery(results);
        DirectoryInfo resultDir = files.ExperimentsOutputPath;
        string analysis = System.IO.Path.Combine(resultDir.FullName, filename);
        File.WriteAllText(analysis, ASCIITable.ToCSV(csvtable));
    }

    public static Dictionary<string, List<double>> RunFialhoMüllerModels(Dictionary<string, ASPN.Net.SingleToken.ASPN> models, ASPN.Net.SingleToken.Trace trace)
    {
        Dictionary<string, List<double>> probs = [];
        foreach (KeyValuePair<string, ASPN.Net.SingleToken.ASPN> model in models.OrderBy(kv => kv.Key)) // ToDo: remove ordering
        {
            ProxelMethod<Proxel<double>, double> method = new(model.Value)
            {
                MaxProxel = 100
            };
            method.ProxelQueue.Enqueue(InitialProxel(model));
            double delta = 1; // minute
            Dictionary<OutputSymbol, bool> sensors = [];

            for (int i = 0; i * delta < trace.Last().Key; i++)
            {

                foreach ((double Time, TraceData TraceData) traceData in trace.Slice(i * delta, (i + 1) * delta))
                    sensors[traceData.TraceData.Symbol] = traceData.TraceData.SensorState is SensorState.On or SensorState.Trigger;
                _ = method.NextLevel(delta, sensors, null);
                foreach (OutputSymbol key in sensors.Keys)
                    sensors[key] = false;
                if (model.Key == "sleeping")
                    UpdatePath("shortBreak", "bed_to_toilet", method, probs);

                UpdatePath(model.Key, model.Key, method, probs);
            }
        }
        int count = probs.Values.First().Count;
        using StreamWriter sw = new("probs1.csv");
        sw.WriteLine(string.Join(';', probs.Keys));

        for (int i = 0; i < count; i++)
            sw.WriteLine(string.Join(';', probs.Select(kv => kv.Value[i])));
        return probs;
    }

    private static Proxel<double> InitialProxel(KeyValuePair<string, ASPN.Net.SingleToken.ASPN> model)
    {
        Dictionary<string, string> initialStateMap = new()
        {
            { "sleeping","sleeping"},
            { "housekeeping", "longBreak"},
            { "meal_preparation", "longBreak"},
            { "wash_dishes", "longBreak"},
            { "relax", "longBreak"},
            { "work", "dayBreak"},
            { "eating", "dayBreak"}
        };

        PlaceId index = model.Value.GetPlaceId(initialStateMap[model.Key]);
        return new(0, 1, new(index, new()));
    }

    private static void UpdatePath(string state, string name, ProxelMethod<Proxel<double>, double> method, Dictionary<string, List<double>> probs)
    {

        PlaceId placeIndex = method.Network.GetPlaceId(state);
        double sum = 0;
        foreach (Proxel<double> proxel in method.ProxelQueue)
        {
            if (proxel.PlaceId == placeIndex)
                sum += proxel.Probability;
        }
        if (!probs.TryGetValue(name, out List<double>? list))
            probs.Add(name, list = []);
        list.Add(sum);
    }

    private static void PrintPath(ASPN.Net.SingleToken.Path path, string file)
    {
        using StreamWriter sw = new(file);
        foreach (KeyValuePair<double, Place> kv in path)
        {
            sw.WriteLine(kv.Value.Name.Contains("->") ? "(none)" : kv.Value.Name);
        }
    }


    [GeneratedRegex("Trace(?<no>\\d*)", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.Singleline | RegexOptions.NonBacktracking)]
    private static partial Regex TraceNoRegex();
}