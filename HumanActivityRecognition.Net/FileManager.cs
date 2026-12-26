using HumanActivityRecognition.Net.Distances;
using System.Text.RegularExpressions;

namespace HumanActivityRecognition.Net;
public partial class FileManager(string dataDir)
{
    private const string MODEL = "Model";
    private const string EXPERIMENTS = "Experiments";
    private readonly DirectoryInfo dataDir = new(dataDir);

    public FileInfo ModelImmediateTransitionFile => new(Path.Combine(dataDir.FullName, MODEL, "immediate.csv"));
    public IEnumerable<FileInfo> ModelTimedTransitionFiles => Directory.GetFiles(Path.Combine(dataDir.FullName, MODEL), "timed*.csv").Select(p => new FileInfo(p));
    public FileInfo ModelTimedTransitionFile(int div) => new(Path.Combine(dataDir.FullName, MODEL, $"timed_{div}.csv"));
    public FileInfo ModelSymbolFile => new(Path.Combine(dataDir.FullName, MODEL, "output_place_60s.csv"));
    public DirectoryInfo ExperimentsBasePath => new(Path.Combine(dataDir.FullName, EXPERIMENTS));
    public DirectoryInfo ExperimentsOutputPath => new(Path.Combine(dataDir.FullName, EXPERIMENTS, "Results"));
    public DirectoryInfo ExperimentsOutputPathReal => new(Path.Combine(dataDir.FullName, EXPERIMENTS, "Results", "Real"));
    public DirectoryInfo ExperimentsOutputPathSimulated => new(Path.Combine(dataDir.FullName, EXPERIMENTS, "Results", "Simulated"));

    /// <summary>File with the decoded paths of all real traces for one sensor setup.</summary>
    public FileInfo GetDecodedRealFile(string[] ignoredSensors) => new(Path.Combine(dataDir.FullName, EXPERIMENTS, "Decoded", "Real", GetSensorFolderName(ignoredSensors) + ".csv.gz"));
    /// <summary>File with the decoded paths of all simulated traces and trace lengths for one sensor setup.</summary>
    public FileInfo GetDecodedSimulatedFile(string[] ignoredSensors) => new(Path.Combine(dataDir.FullName, EXPERIMENTS, "Decoded", "Simulated", GetSensorFolderName(ignoredSensors) + ".csv.gz"));

    public DirectoryInfo GetDistanceOutputPath(Distance distance) => new(Path.Combine(ExperimentsOutputPath.FullName, distance.Name));
    public FileInfo GetDistanceRealFile(Distance distance, string[] ignoredSensors) => new(Path.Combine(GetDistanceOutputPath(distance).FullName, "Real", GetSensorFolderName(ignoredSensors) + ".csv"));
    public FileInfo GetDistanceSimulatedFile(Distance distance, int traceLength, string[] ignoredSensors) => new(Path.Combine(GetDistanceOutputPath(distance).FullName, "Simulated", traceLength.ToString(), GetSensorFolderName(ignoredSensors) + ".csv"));

    public DirectoryInfo GetExperimentSimulatedOutputPath(int traceLength, string[] ignoredSensors) => new(Path.Combine(dataDir.FullName, EXPERIMENTS, "Results", "Simulated", traceLength.ToString(), GetSensorFolderName(ignoredSensors)));

    public IEnumerable<FileInfo> GetExperimentsReal() => ExperimentsOutputPathReal.EnumerateFiles("confusion_*.csv", new EnumerationOptions() { RecurseSubdirectories = true }).Where(f => IsSingleConfusionFile().IsMatch(f.Name));
    public IEnumerable<FileInfo> GetExperimentsSimulated() => ExperimentsOutputPathSimulated.EnumerateFiles("confusion_*.csv", new EnumerationOptions() { RecurseSubdirectories = true }).Where(f => IsSingleConfusionFile().IsMatch(f.Name));
    public static int GetTraceLength(FileInfo simulatedResultFile) => int.Parse(simulatedResultFile.Directory!.Parent!.Name);
    public static string GetSensors(FileInfo resultFile) => SensorRegex().Match(resultFile.Directory!.FullName).Value;


    public DirectoryInfo GetExperimentRealOutputPath(string[] ignoredSensors) => GetExperimentRealOutputPath(null, ignoredSensors);
    public DirectoryInfo GetExperimentRealOutputPath(string? setName) => GetExperimentRealOutputPath(setName, Array.Empty<string>());
    public DirectoryInfo GetExperimentRealOutputPath() => GetExperimentRealOutputPath(null, Array.Empty<string>());
    public DirectoryInfo GetExperimentRealOutputPath(string? setName, string[] ignoredSensors) => new(Path.Combine(dataDir.FullName, EXPERIMENTS, "Results", "Real", GetSensorFolderName(ignoredSensors), setName ?? string.Empty));
    public static string GetSensorFolderName(string[] ignoredSensors)
    {
        if (ignoredSensors.Length == 0)
            return "+all";
        return ignoredSensors.Length == 31
            ? "-all"
            : ignoredSensors.Length < 16
            ? "-" + string.Join(',', ignoredSensors)
            : "+" + string.Join(",", Enumerable.Range(1, 31).Select(i => $"M{i:000}").Except(ignoredSensors));
    }

    public IEnumerable<DirectoryInfo> ExperimentSets => Directory.GetDirectories(Path.Combine(dataDir.FullName, EXPERIMENTS, "Real"))
        .Select(p => new DirectoryInfo(p))
        .Where(dir => SetRegex().IsMatch(dir.Name));

    public IEnumerable<FileInfo> RealTraceFiles => ExperimentSets.SelectMany(set => set.GetFiles()).Where(f => TraceFileRegex().IsMatch(f.Name));
    public IEnumerable<FileInfo> SimulatedTraceFiles => SimulatedTraceFilePath.Exists ? SimulatedTraceFilePath.EnumerateFiles().Where(f => TraceFileRegex().IsMatch(f.Name)) : Enumerable.Empty<FileInfo>();
    public DirectoryInfo SimulatedTraceFilePath => new(Path.Combine(dataDir.FullName, EXPERIMENTS, "Simulated"));
    /// <summary>Name of the trace relative to the folder of all real or simulated traces, e.g. "set_01/trace_01.csv".</summary>
    public string GetTraceName(FileInfo file) => Path.GetRelativePath(ExperimentsBasePath.FullName, file.FullName).Replace('\\', '/').Split('/', 2)[1];
    public int GetTraceNumber(FileInfo file) => int.Parse(TraceNoRegex().Match(file.Name).Groups["No"].Value);





    [GeneratedRegex("trace_(?<No>\\d+).csv", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex TraceNoRegex();

    [System.Text.RegularExpressions.GeneratedRegex("set_\\d+", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled)]
    private static partial System.Text.RegularExpressions.Regex SetRegex();
    [System.Text.RegularExpressions.GeneratedRegex("trace_\\d+\\.csv(\\.gz)?", System.Text.RegularExpressions.RegexOptions.Compiled | System.Text.RegularExpressions.RegexOptions.IgnoreCase)]
    private static partial System.Text.RegularExpressions.Regex TraceFileRegex();

    [GeneratedRegex(@"[+-](all|(M\d{1,3},?)+)", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.NonBacktracking)]
    private static partial Regex SensorRegex();
    [GeneratedRegex(@"confusion_\d+\.csv", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.NonBacktracking)]
    private static partial Regex IsSingleConfusionFile();
}
