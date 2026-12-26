using System.Collections.Concurrent;
using System.Diagnostics;

namespace HumanActivityRecognition.Net;

/// <summary>
/// Prints what the program is doing, how long it takes and roughly how long it will still take.
/// Thread-safe, all output is written line by line, so it can also be redirected to a file.
/// </summary>
public sealed class Progress : IDisposable
{
    private sealed class Setup(int no, string name, int traces)
    {
        public readonly int No = no;
        public readonly string Name = name;
        public readonly int Traces = traces;
        public readonly Stopwatch Time = Stopwatch.StartNew();
        public int Done;
        public int Skipped;
    }

    private static readonly object consoleLock = new();
    private readonly string title;
    private readonly int setupCount;
    private readonly int total;
    private readonly Stopwatch time = Stopwatch.StartNew();
    private readonly ConcurrentDictionary<int, Setup> running = [];
    private readonly Timer timer;
    private int started, finished, computed, skipped;

    /// <param name="title">Name of the current step.</param>
    /// <param name="setupCount">Number of sensor setups.</param>
    /// <param name="tracesPerSetup">Number of traces that have to be decoded per setup.</param>
    /// <param name="interval">Time between two status lines, 30s by default.</param>
    public Progress(string title, int setupCount, int tracesPerSetup, TimeSpan? interval = null)
    {
        this.title = title;
        this.setupCount = setupCount;
        total = setupCount * tracesPerSetup;
        Log($"=== {title}: {setupCount} setups x {tracesPerSetup} traces ===");
        TimeSpan period = interval ?? TimeSpan.FromSeconds(30);
        timer = new Timer(_ => PrintStatus(), null, period, period);
    }

    public static void Log(string message)
    {
        lock (consoleLock)
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
    }

    public static string Format(TimeSpan time) => time.TotalHours >= 1
        ? $"{(int)time.TotalHours}h {time.Minutes:00}m"
        : time.TotalMinutes >= 1 ? $"{time.Minutes}m {time.Seconds:00}s" : $"{time.TotalSeconds:0}s";

    /// <summary>Starts a sensor setup and returns its number, which is needed for the other methods.</summary>
    public int StartSetup(string name, int traces)
    {
        int no = Interlocked.Increment(ref started);
        running[no] = new Setup(no, name, traces);
        Log($"Setup {no}/{setupCount} started: {name}");
        return no;
    }

    /// <param name="wasSkipped">true if an existing result was reused.</param>
    public void TraceDone(int setup, bool wasSkipped)
    {
        if (running.TryGetValue(setup, out Setup? s))
        {
            _ = Interlocked.Increment(ref s.Done);
            if (wasSkipped) _ = Interlocked.Increment(ref s.Skipped);
        }
        _ = wasSkipped ? Interlocked.Increment(ref skipped) : Interlocked.Increment(ref computed);
    }

    public void FinishSetup(int setup)
    {
        if (!running.TryRemove(setup, out Setup? s)) return;
        int done = Interlocked.Increment(ref finished);
        string reused = s.Skipped > 0 ? $", {s.Skipped} of {s.Traces} traces reused from an earlier run" : string.Empty;
        Log($"Setup {s.No}/{setupCount} finished in {Format(s.Time.Elapsed)}{reused} ({done}/{setupCount} setups finished)");
    }

    /// <summary>For setups where all results already exist.</summary>
    public void SkipSetup(string name, int traces)
    {
        int no = Interlocked.Increment(ref started);
        _ = Interlocked.Add(ref skipped, traces);
        _ = Interlocked.Increment(ref finished);
        Log($"Setup {no}/{setupCount} skipped, results already exist: {name}");
    }

    private void PrintStatus()
    {
        int computed = Volatile.Read(ref this.computed);
        int done = computed + Volatile.Read(ref skipped);
        double percent = total == 0 ? 100 : 100.0 * done / total;
        // reused traces take almost no time, so only the computed ones are used for the estimate
        string left = computed == 0 ? "remaining time not known yet" : $"about {Format(time.Elapsed / computed * Math.Max(0, total - done))} left";
        string current = string.Join(", ", running.Values.OrderBy(s => s.No).Select(s => $"#{s.No} ({Volatile.Read(ref s.Done)}/{s.Traces})"));
        Log($"{title}: {done}/{total} traces ({percent:0.0}%), running for {Format(time.Elapsed)}, {left}. Active setups: {current}");
    }

    public void Dispose()
    {
        timer.Dispose();
        Log($"=== {title} finished in {Format(time.Elapsed)}: {computed} traces decoded, {skipped} reused ===");
    }
}
