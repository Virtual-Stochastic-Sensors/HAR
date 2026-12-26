using ASPN.Net.SingleToken;
using HumanActivityRecognition.Net.Distances;
using System.Collections.Concurrent;
using System.IO.Compression;
using TProxel = ASPN.Net.SingleToken.ManagedProxels.ProxelParent<double>;
//using TProxel = ASPN.Net.SingleToken.ProxelParent<double>;
namespace HumanActivityRecognition.Net;
public class Experiments
{
    public Experiments(FileManager dataDirectory) => DataDirectory = dataDirectory;
    public Experiments(FileManager dataDirectory, double delta) : this(dataDirectory) => Delta = delta;

    public double Delta { get; set; } = 60;

    public FileManager DataDirectory { get; set; }

    /// <summary>Optional progress output for the current step.</summary>
    public Progress? Progress { get; set; }

    private const int MAX_PROXEL = 1000;

    /// <summary>Part of the model hash of the decoded paths. Increase it when a code change leads to different decoded paths.</summary>
    private const int DECODER_VERSION = 1;

    /// <summary>timed_n.csv used to decode the real traces.</summary>
    private const int TIMED_REAL = 1;
    /// <summary>timed_n.csv used to decode the simulated traces.</summary>
    private const int TIMED_SIMULATED = 4;

    private readonly ConcurrentDictionary<string, Lazy<string>> traceHashes = [];
    private readonly ConcurrentDictionary<int, Lazy<string>> modelHashes = [];

    private string GetTraceHash(FileInfo traceFile)
        => traceHashes.GetOrAdd(traceFile.FullName, _ => new(() => ContentHash.Compute(traceFile))).Value;

    /// <summary>Hash of everything that influences the decoding, except the trace and the ignored sensors.</summary>
    private string GetModelHash(int timed) => modelHashes.GetOrAdd(timed, _ => new(() => ContentHash.Compute(
        [DataDirectory.ModelSymbolFile, DataDirectory.ModelTimedTransitionFile(timed), DataDirectory.ModelImmediateTransitionFile],
        FormattableString.Invariant($"delta={Delta};maxProxel={MAX_PROXEL};decoder={DECODER_VERSION}")))).Value;

    private DecodedPathFile ReadDecodedReal(string[] ignoredSensors) => new(DataDirectory.GetDecodedRealFile(ignoredSensors), GetModelHash(TIMED_REAL), Delta);
    private DecodedPathFile ReadDecodedSimulated(string[] ignoredSensors) => new(DataDirectory.GetDecodedSimulatedFile(ignoredSensors), GetModelHash(TIMED_SIMULATED), Delta);

    /// <summary>
    /// Returns the decoded paths of a trace for all <paramref name="traceLengths"/> (0: whole trace).
    /// They are read from <paramref name="decoded"/> if possible, otherwise the trace is decoded and saved there.
    /// </summary>
    /// <param name="deleteOldResults">Called before new paths are saved, so results of older paths are never mixed with them.</param>
    private ASPN.Net.SingleToken.Path[] GetDecodedPaths(DecodedPathFile decoded, FileInfo traceFile, int[] traceLengths, bool skipExisting, Lazy<ASPN.Net.SingleToken.ASPN> model, string[] ignoredSensors, Action deleteOldResults, out bool wasDecoded)
    {
        string name = DataDirectory.GetTraceName(traceFile);
        string hash = GetTraceHash(traceFile);
        wasDecoded = !skipExisting || !traceLengths.All(length => decoded.Contains(name, hash, length));
        if (!wasDecoded)
            return traceLengths.Select(length => decoded.GetPath(name, hash, length)!).ToArray();

        ASPN.Net.SingleToken.Trace trace = HARModelParser.ReadTrace(traceFile.FullName, ignoredSensors);
        ASPN.Net.SingleToken.Path[] paths = RunModel(model.Value, trace, traceLengths is [0] ? [] : traceLengths);
        for (int i = 0; i < paths.Length; i++)
            decoded.Set(name, hash, traceLengths[i], paths[i]);
        deleteOldResults();
        decoded.Save();
        return paths;
    }

    private static void DeleteResults(DirectoryInfo setupDir, DirectoryInfo traceDir, string traceSuffix)
    {
        // results.csv marks the whole setup as finished, confusion_n.csv a single trace
        if (setupDir.Exists) File.Delete(System.IO.Path.Combine(setupDir.FullName, "results.csv"));
        if (traceDir.Exists) File.Delete(System.IO.Path.Combine(traceDir.FullName, $"confusion{traceSuffix}.csv"));
    }

    private static ProxelMethod<TProxel, double> InitialModelSetup(ASPN.Net.SingleToken.ASPN model)
    {
        ProxelMethod<TProxel, double> proxelMethod = new(model)
        {
            MaxProxel = MAX_PROXEL
        };
        if (typeof(TProxel) == typeof(ASPN.Net.SingleToken.ManagedProxels.ProxelParent<double>))
            proxelMethod.ProxelQueue.Enqueue((TProxel)((object)new ASPN.Net.SingleToken.ManagedProxels.ProxelParent<double>(new(), 0, 1.0, new ExtendedState(model.GetPlaceId("Sleeping"), 0)))!);
        else if (typeof(TProxel) == typeof(ASPN.Net.SingleToken.ProxelParent<double>))
            proxelMethod.ProxelQueue.Enqueue((TProxel)(object)new ASPN.Net.SingleToken.ProxelParent<double>(0, 1.0, new ExtendedState(model.GetPlaceId("Sleeping"), 0)));
        return proxelMethod;
    }


    public void RunModelReal(bool skipExisting = true, params string[] ignoredSensors)
    {
        if (DataDirectory is null) throw new InvalidOperationException("DataDirectory is null");
        string setupName = FileManager.GetSensorFolderName(ignoredSensors);
        FileInfo[] traceFiles = DataDirectory.RealTraceFiles.ToArray();
        DirectoryInfo experimentDir = DataDirectory.GetExperimentRealOutputPath(ignoredSensors);

        DecodedPathFile decoded = ReadDecodedReal(ignoredSensors);
        bool IsDecoded(FileInfo traceFile) => decoded.Contains(DataDirectory.GetTraceName(traceFile), GetTraceHash(traceFile), 0);

        if (skipExisting && traceFiles.All(IsDecoded) && File.Exists(System.IO.Path.Combine(experimentDir.FullName, $"results.csv"))) // skip whole run if results already exists
        {
            Progress?.SkipSetup(setupName, traceFiles.Length);
            return;
        }

        int setup = Progress?.StartSetup(setupName, traceFiles.Length) ?? 0;

        // The model only depends on the ignored sensors, so it is built once (and only if a trace actually needs decoding).
        Lazy<ASPN.Net.SingleToken.ASPN> model = new(() => HARModelParser.CreateASPN(DataDirectory.ModelSymbolFile.FullName, DataDirectory.ModelTimedTransitionFile(TIMED_REAL).FullName, DataDirectory.ModelImmediateTransitionFile.FullName, ignoredSensors));
        Results totalResults = new();
        foreach (FileInfo traceFile in traceFiles)
        {
            string setName = traceFile.Directory!.Name;
            int traceNo = DataDirectory.GetTraceNumber(traceFile);
            if (skipExisting && IsDecoded(traceFile) && File.Exists(System.IO.Path.Combine(experimentDir.FullName, setName, $"confusion_{traceNo:0000}.csv")))
            {
                try
                {
                    totalResults.Add(Results.ReadConfusionMatrix(System.IO.Path.Combine(experimentDir.FullName, setName, $"confusion_{traceNo:0000}.csv"), System.Globalization.CultureInfo.CurrentCulture));
                    Progress?.TraceDone(setup, wasSkipped: true);
                    continue;
                }
                catch (Exception ex)
                {
                    WriteError(ex);
                }
            }

            DirectoryInfo experiemtSetDir = DataDirectory.GetExperimentRealOutputPath(setName, ignoredSensors);
            ASPN.Net.SingleToken.Path decoding = GetDecodedPaths(decoded, traceFile, [0], skipExisting, model, ignoredSensors,
                () => DeleteResults(experimentDir, experiemtSetDir, $"_{traceNo:0000}"), out bool wasDecoded)[0];
            ASPN.Net.SingleToken.Path path = HARModelParser.ReadPath(traceFile.FullName);
            Results results = StatisticalAnalysis.GetResults(path, decoding);

            WriteResults(results, experiemtSetDir, $"_{traceNo:0000}");

            totalResults.Add(results);
            Progress?.TraceDone(setup, wasSkipped: !wasDecoded);
        }


        WriteResults(totalResults, experimentDir, string.Empty);
        Progress?.FinishSetup(setup);
    }

    /// <summary>
    /// Decodes <paramref name="trace"/> in steps of <see cref="Delta"/>.
    /// For every entry of <paramref name="traceLengths"/> (ascending, in steps) the most likely path after exactly that many steps is returned.
    /// If the trace ends before a requested length, the decoding of the whole trace is returned for that length.
    /// With an empty <paramref name="traceLengths"/> a single decoding of the whole trace is returned.
    /// </summary>
    private ASPN.Net.SingleToken.Path[] RunModel(ASPN.Net.SingleToken.ASPN model, ASPN.Net.SingleToken.Trace trace, int[] traceLengths)
    {
        ProxelMethod<TProxel, double> proxelMethod = InitialModelSetup(model);

        // The trace is sorted by time, so a single cursor replaces a binary-searched slice per step.
        KeyValuePair<double, TraceData>[] events = [.. trace];
        double end = events.Length == 0 ? 0 : events[^1].Key;
        int maxSteps = traceLengths.Length == 0 ? int.MaxValue : traceLengths[^1];

        Dictionary<OutputSymbol, bool> dic = [];
        ASPN.Net.SingleToken.Path[] paths = new ASPN.Net.SingleToken.Path[Math.Max(1, traceLengths.Length)];
        int counter = 0;
        int next = 0;

        for (int step = 0; step < maxSteps && step * Delta < end; step++)
        {
            double windowEnd = (step + 1) * Delta;
            bool lastWindow = windowEnd >= end;
            // window [step * Delta, windowEnd); the last window also takes an event lying exactly on its end
            for (; next < events.Length && (lastWindow || events[next].Key < windowEnd); next++)
                dic[events[next].Value.Symbol] = events[next].Value.SensorState is SensorState.On or SensorState.Trigger;
            _ = proxelMethod.NextLevel(Delta, dic, null);
            foreach (OutputSymbol key in dic.Keys)
                dic[key] = false;
            if (counter < traceLengths.Length && step + 1 == traceLengths[counter])
                paths[counter++] = MostLikelyPath(proxelMethod, model);
        }

        if (counter < paths.Length)
        {
            ASPN.Net.SingleToken.Path final = MostLikelyPath(proxelMethod, model);
            while (counter < paths.Length)
                paths[counter++] = final;
        }
        return paths;
    }

    private static ASPN.Net.SingleToken.Path MostLikelyPath(ProxelMethod<TProxel, double> proxelMethod, ASPN.Net.SingleToken.ASPN model)
        => proxelMethod.ProxelQueue.MaxBy(p => p.Probability)!.GetPath(model);

    private static void WriteError(Exception ex)
    {
        ConsoleColor oldColor = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(ex.Message);
        Console.ForegroundColor = oldColor;
    }

    public static void WriteResults(Results results, DirectoryInfo dir, string suffix)
    {
        Results resultsWONone = results.RemoveNone("(none)");
        dir.Create();
        File.WriteAllText(System.IO.Path.Combine(dir.FullName, $"confusion_wo_none{suffix}.csv"), ASCIITable.ToCSV(resultsWONone.GetConfusionTable(), System.Globalization.CultureInfo.CurrentCulture));
        File.WriteAllText(System.IO.Path.Combine(dir.FullName, $"results{suffix}.csv"), ASCIITable.ToCSV(results.GetResultTable(null, null), System.Globalization.CultureInfo.CurrentCulture));
        File.WriteAllText(System.IO.Path.Combine(dir.FullName, $"results_wo_none{suffix}.csv"), ASCIITable.ToCSV(resultsWONone.GetResultTable(null, null), System.Globalization.CultureInfo.CurrentCulture));

        // A trace counts as finished once its confusion matrix exists, so it is written last and in one step.
        string confusionFile = System.IO.Path.Combine(dir.FullName, $"confusion{suffix}.csv");
        string tmpFile = System.IO.Path.Combine(dir.FullName, $"unfinished{suffix}.tmp");
        File.WriteAllText(tmpFile, ASCIITable.ToCSV(results.GetConfusionTable(), System.Globalization.CultureInfo.CurrentCulture));
        File.Move(tmpFile, confusionFile, overwrite: true);
    }

    /// <summary>Simulates the traces 1 to <paramref name="count"/>. Traces that already exist are kept.</summary>
    public void SimulateModel(int count, double maxTimeStep)
    {
        FileManager files = DataDirectory!;
        ASPN.Net.SingleToken.ASPN model = HARModelParser.CreateASPN(files.ModelSymbolFile.FullName, files.ModelTimedTransitionFile(1).FullName, files.ModelImmediateTransitionFile.FullName);
        double delta = Delta;
        PlaceId id = model.GetPlaceId("Sleeping");
        DirectoryInfo outputPath = files.SimulatedTraceFilePath;
        outputPath.Create();
        System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
        Progress.Log($"=== Simulating traces: {count} traces x {maxTimeStep} time steps ===");
        int simulatedCount = 0;
        for (int i = 1; i <= count; i++)
        {
            FileInfo traceFile = new(System.IO.Path.Combine(outputPath.FullName, $"trace_{i:0000}.csv.gz"));
            if (traceFile.Exists) continue;

            (ASPN.Net.SingleToken.Path Path, ASPN.Net.SingleToken.Trace Trace) simulated = model.Simulate(id, maxTimeStep * delta, delta);

            // write to a temporary file first, so stopping the program never leaves an incomplete trace
            string tmpFile = System.IO.Path.Combine(outputPath.FullName, "unfinished.tmp");
            using (GZipStream file = new(new FileStream(tmpFile, FileMode.Create), CompressionMode.Compress))
                HARModelParser.WriteTrace(file, simulated.Path, simulated.Trace);
            File.Move(tmpFile, traceFile.FullName);

            simulatedCount++;
            if (i % 10 == 0 || i == count)
                Progress.Log($"Simulated trace {i}/{count}, running for {Progress.Format(time.Elapsed)}");
        }
        Progress.Log($"=== Simulating traces finished in {Progress.Format(time.Elapsed)}: {simulatedCount} new, {count - simulatedCount} already existed ===");
    }

    public void RunModelSimulated(int[] traceLength, bool skipExisting = true, params string[] ignoredSensors)
    {
        string setupName = FileManager.GetSensorFolderName(ignoredSensors);
        FileInfo[] traceFiles = DataDirectory.SimulatedTraceFiles.ToArray();
        List<DirectoryInfo> experimentDirs = traceLength.Select(tL => DataDirectory.GetExperimentSimulatedOutputPath(tL, ignoredSensors)).ToList();

        DecodedPathFile decoded = ReadDecodedSimulated(ignoredSensors);
        bool IsDecoded(FileInfo traceFile) => traceLength.All(length => decoded.Contains(DataDirectory.GetTraceName(traceFile), GetTraceHash(traceFile), length));

        if (skipExisting && traceFiles.All(IsDecoded) && experimentDirs.All(experimentDir => File.Exists(System.IO.Path.Combine(experimentDir.FullName, $"results.csv")))) // skip whole run if results already exists
        {
            Progress?.SkipSetup(setupName, traceFiles.Length);
            return;
        }

        if (!traceLength.SequenceEqual(traceLength.Order()))
            throw new ArgumentException("Trace lengths must be sorted ascending.", nameof(traceLength));

        Lazy<ASPN.Net.SingleToken.ASPN> model = new(() => HARModelParser.CreateASPN(DataDirectory.ModelSymbolFile.FullName, DataDirectory.ModelTimedTransitionFile(TIMED_SIMULATED).FullName, DataDirectory.ModelImmediateTransitionFile.FullName, ignoredSensors));
        Results[] totalResults = traceLength.Select(_ => new Results()).ToArray();
        int setup = Progress?.StartSetup(setupName, traceFiles.Length) ?? 0;

        foreach (FileInfo traceFile in traceFiles)
        {
            int traceNo = DataDirectory.GetTraceNumber(traceFile);
            if (skipExisting && IsDecoded(traceFile) && experimentDirs.All(experimentDir => File.Exists(System.IO.Path.Combine(experimentDir.FullName, $"confusion_{traceNo:0000}.csv"))))
                try
                {
                    // read all lengths first, so a failing file does not leave some totals counted twice after recomputation
                    Results[] existing = experimentDirs.Select(dir => Results.ReadConfusionMatrix(System.IO.Path.Combine(dir.FullName, $"confusion_{traceNo:0000}.csv"), System.Globalization.CultureInfo.CurrentCulture)).ToArray();
                    for (int i = 0; i < traceLength.Length; i++)
                        totalResults[i].Add(existing[i]);
                    Progress?.TraceDone(setup, wasSkipped: true);
                    continue;
                }
                catch (Exception ex)
                {
                    WriteError(ex);
                }

            ASPN.Net.SingleToken.Path[] decodings = GetDecodedPaths(decoded, traceFile, traceLength, skipExisting, model, ignoredSensors,
                () => experimentDirs.ForEach(dir => DeleteResults(dir, dir, $"_{traceNo:0000}")), out bool wasDecoded);
            ASPN.Net.SingleToken.Path path = HARModelParser.ReadPath(traceFile.FullName);
            List<Results> results = decodings.Select(decoding => StatisticalAnalysis.GetResults(path, decoding)).ToList();

            for (int i = 0; i < traceLength.Length; i++)
            {
                WriteResults(results[i], experimentDirs[i], $"_{traceNo:0000}");

                totalResults[i].Add(results[i]);
            }
            Progress?.TraceDone(setup, wasSkipped: !wasDecoded);
        }

        for (int i = 0; i < traceLength.Length; i++)
            WriteResults(totalResults[i], experimentDirs[i], string.Empty);
        Progress?.FinishSetup(setup);
    }



    /// <summary>
    /// Compares the saved decoded paths with the real paths. Nothing is decoded here, so all traces have to be decoded before.
    /// The values of the single traces are written to Results/{distance}/{Real,Simulated}.
    /// </summary>
    public IReadOnlyList<DistanceResult> RunDistances(IReadOnlyList<Distance> distances, int[] traceLengths, string[][] sensorsToIgnore, ParallelOptions parallelOptions)
    {
        FileInfo[] realTraces = DataDirectory.RealTraceFiles.OrderBy(DataDirectory.GetTraceName, StringComparer.Ordinal).ToArray();
        FileInfo[] simulatedTraces = DataDirectory.SimulatedTraceFiles.OrderBy(DataDirectory.GetTraceName, StringComparer.Ordinal).ToArray();

        // The real activities are the same for every sensor setup, only the number of time slices can differ.
        ConcurrentDictionary<string, Lazy<ASPN.Net.SingleToken.Path>> paths = [];
        ConcurrentDictionary<(string Trace, int TimeSlices), Lazy<string[]>> activities = [];
        string[] GetActual(FileInfo trace, ASPN.Net.SingleToken.Path decoding) => activities.GetOrAdd((trace.FullName, decoding.Count), _ => new(() =>
            StatisticalAnalysis.GetActualActivities(paths.GetOrAdd(trace.FullName, file => new(() => HARModelParser.ReadPath(file))).Value, decoding))).Value;

        IEnumerable<DistanceResult> Evaluate(string experiment, FileInfo[] traces, DecodedPathFile decoded, int traceLength, string[] ignoredSensors, Func<Distance, FileInfo> outputFile)
        {
            string setup = FileManager.GetSensorFolderName(ignoredSensors);
            List<(string Trace, string[] Actual, string[] Decoded)> pairs = [];
            foreach (FileInfo trace in traces)
            {
                string name = DataDirectory.GetTraceName(trace);
                ASPN.Net.SingleToken.Path decoding = decoded.GetPath(name, GetTraceHash(trace), traceLength)
                    ?? throw new InvalidOperationException($"{name} has not been decoded for {setup}.");
                pairs.Add((name, GetActual(trace, decoding), StatisticalAnalysis.GetDecodedActivities(decoding)));
            }
            foreach (Distance distance in distances)
            {
                DistanceResult result = new(distance, experiment, setup, pairs);
                result.Write(outputFile(distance));
                yield return result;
            }
        }

        ConcurrentBag<DistanceResult> results = [];
        _ = Parallel.ForEach(sensorsToIgnore, parallelOptions, ignoredSensors =>
        {
            foreach (DistanceResult result in Evaluate("Real", realTraces, ReadDecodedReal(ignoredSensors), 0, ignoredSensors, distance => DataDirectory.GetDistanceRealFile(distance, ignoredSensors)))
                results.Add(result);
            DecodedPathFile simulated = ReadDecodedSimulated(ignoredSensors);
            foreach (int length in traceLengths)
                foreach (DistanceResult result in Evaluate($"Trace{length:00000}", simulatedTraces, simulated, length, ignoredSensors, distance => DataDirectory.GetDistanceSimulatedFile(distance, length, ignoredSensors)))
                    results.Add(result);
        });

        // same order as the setups, the parallel loop finishes them in any order
        string[] order = sensorsToIgnore.Select(FileManager.GetSensorFolderName).ToArray();
        return results.OrderBy(result => Array.IndexOf(order, result.Sensors)).ThenBy(result => result.Experiment, StringComparer.Ordinal).ToArray();
    }

    public static IEnumerable<string[]> RandomizeExperiments(int seed)
    {
        Random random = new(seed);
        string[] sensors = Enumerable.Range(1, 31).Select(i => $"M{i:000}").ToArray();
        List<string[]> lists = [];
        // two runs of: 10 sets of 16 sensors, 5 sets of 10 sensors, 5 sets of 20 sensors (same random sequence as before)
        (int count, int size)[] batches = [(10, 16), (5, 10), (5, 20)];
        for (int run = 0; run < 2; run++)
            foreach ((int count, int size) in batches)
                for (int i = 0; i < count; i++)
                {
                    random.Shuffle(sensors);
                    string[] array = sensors.Take(size).Order().ToArray();
                    if (lists.Any(ar => ar.SequenceEqual(array)))
                    {
                        i--; continue;
                    }
                    lists.Add(array);
                    yield return array;
                }
    }

    // ToDo:
    // Read all Confusion matrices -> (string ExprimentName (Real,Trace00100,Trace01000,etc), string sensors, Results[])[] 

    public IEnumerable<(string ExprimentName, string sensors, Results[])> ReadAllExperiments(string[][]? sensorsToIgnore = null)
    {
        Dictionary<(string exp, string sensors), List<Results>> results = [];
        string[]? sensorStrings = sensorsToIgnore?.Select(FileManager.GetSensorFolderName).ToArray();
        foreach (FileInfo result in DataDirectory.GetExperimentsReal())
        {
            const string exp = "Real";
            string sensors = FileManager.GetSensors(result);
            if (sensorStrings != null && !sensorStrings.Contains(sensors)) continue;
            if (!results.TryGetValue((exp, sensors), out List<Results>? list))
                results[(exp, sensors)] = list = [];
            list.Add(Results.ReadConfusionMatrix(result));
        }

        foreach (FileInfo result in DataDirectory.GetExperimentsSimulated())
        {
            string exp = "Trace" + FileManager.GetTraceLength(result).ToString("00000");
            string sensors = FileManager.GetSensors(result);
            if (sensorStrings != null && !sensorStrings.Contains(sensors)) continue;
            if (!results.TryGetValue((exp, sensors), out List<Results>? list))
                results[(exp, sensors)] = list = [];
            list.Add(Results.ReadConfusionMatrix(result));
        }
        return results.Select(kv => (kv.Key.exp, kv.Key.sensors, kv.Value.ToArray()));
    }
}
