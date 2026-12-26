using ASPN.Net.SingleToken;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using Path = ASPN.Net.SingleToken.Path;

namespace HumanActivityRecognition.Net;

/// <summary>
/// The decoded paths of one sensor setup. One file contains the paths of all traces and trace lengths, see Data/ReadMe.md for the format.
/// A path is only found again if the trace and the model are still the same as when it was decoded.
/// </summary>
public sealed class DecodedPathFile
{
    private const string HEADER = "trace;trace_sha256;model_sha256;trace_length;time_slices;path";
    private const char PLACE_SEPARATOR = '|';

    private sealed record Row(string TraceHash, string ModelHash, int TimeSlices, string Path);

    private readonly FileInfo file;
    private readonly string modelHash;
    private readonly double delta;
    private readonly SortedDictionary<(string Trace, int Length), Row> rows = new(Comparer<(string Trace, int Length)>.Create((a, b) =>
    {
        int trace = string.CompareOrdinal(a.Trace, b.Trace);
        return trace != 0 ? trace : a.Length.CompareTo(b.Length);
    }));

    /// <param name="modelHash">Hash of the model used for decoding, paths of other models are ignored.</param>
    /// <param name="delta">Duration of a time slice in seconds.</param>
    public DecodedPathFile(FileInfo file, string modelHash, double delta)
    {
        this.file = file;
        this.modelHash = modelHash;
        this.delta = delta;
        if (!file.Exists) return;

        using GZipStream stream = new(file.OpenRead(), CompressionMode.Decompress);
        using StreamReader reader = new(stream);
        if (reader.ReadLine() != HEADER)
            throw new InvalidDataException($"Unknown format: {file.FullName}");
        while (reader.ReadLine() is string line)
        {
            string[] columns = line.Split(';');
            if (columns.Length != 6)
                throw new InvalidDataException($"Invalid line in {file.FullName}");
            int length = columns[3].Length == 0 ? 0 : int.Parse(columns[3], CultureInfo.InvariantCulture);
            rows[(columns[0], length)] = new(columns[1], columns[2], int.Parse(columns[4], CultureInfo.InvariantCulture), columns[5]);
        }
    }

    /// <param name="traceLength">Decoded number of steps, 0 for the whole trace.</param>
    public bool Contains(string trace, string traceHash, int traceLength) => Find(trace, traceHash, traceLength) is not null;

    /// <summary>Returns the decoded path with one entry per time slice, or null if it has not been decoded yet.</summary>
    /// <inheritdoc cref="Contains"/>
    public Path? GetPath(string trace, string traceHash, int traceLength)
        => Find(trace, traceHash, traceLength) is Row row ? Parse(row) : null;

    /// <inheritdoc cref="Contains"/>
    public void Set(string trace, string traceHash, int traceLength, Path path)
        => rows[(trace, traceLength)] = new(traceHash, modelHash, path.Count, Format(path));

    /// <summary>Replaces the file in one step, so stopping the program never leaves an incomplete file.</summary>
    public void Save()
    {
        file.Directory!.Create();
        string tmpFile = file.FullName + ".tmp";
        using (GZipStream stream = new(new FileStream(tmpFile, FileMode.Create), CompressionLevel.Optimal))
        using (StreamWriter writer = new(stream) { NewLine = "\n" })
        {
            writer.WriteLine(HEADER);
            foreach (((string trace, int length), Row row) in rows)
                writer.WriteLine(FormattableString.Invariant($"{trace};{row.TraceHash};{row.ModelHash};{(length == 0 ? string.Empty : length)};{row.TimeSlices};{row.Path}"));
        }
        File.Move(tmpFile, file.FullName, overwrite: true);
    }

    private Row? Find(string trace, string traceHash, int traceLength)
        => rows.TryGetValue((trace, traceLength), out Row? row) && row.TraceHash == traceHash && row.ModelHash == modelHash ? row : null;

    /// <summary>Only the time slices in which the place changes are written: "0=Sleeping|112=Bed_to_Toilet|...".</summary>
    private static string Format(Path path)
    {
        StringBuilder sb = new();
        string? last = null;
        int slice = 0;
        foreach (KeyValuePair<double, Place> kv in path)
        {
            if (kv.Value.Name != last)
            {
                if (slice > 0) _ = sb.Append(PLACE_SEPARATOR);
                _ = sb.Append(CultureInfo.InvariantCulture, $"{slice}={kv.Value.Name}");
                last = kv.Value.Name;
            }
            slice++;
        }
        return sb.ToString();
    }

    private Path Parse(Row row)
    {
        string[] changes = row.Path.Split(PLACE_SEPARATOR, StringSplitOptions.RemoveEmptyEntries);
        Path path = [];
        for (int i = 0; i < changes.Length; i++)
        {
            int slice = StartSlice(changes[i]);
            int end = i + 1 < changes.Length ? StartSlice(changes[i + 1]) : row.TimeSlices;
            Place place = new(changes[i][(changes[i].IndexOf('=') + 1)..]);
            for (; slice < end; slice++)
                path.Add(slice * delta, place);
        }
        return path;
    }

    private static int StartSlice(string change) => int.Parse(change.AsSpan(0, change.IndexOf('=')), NumberStyles.None, CultureInfo.InvariantCulture);
}
