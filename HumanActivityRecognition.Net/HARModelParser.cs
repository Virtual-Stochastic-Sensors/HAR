using ASPN.Net.Math;
using ASPN.Net.SingleToken;
using MathNet.Numerics.Distributions;
using System.Globalization;
using System.IO.Compression;
using Path = ASPN.Net.SingleToken.Path;

namespace HumanActivityRecognition.Net;
internal class HARModelParser
{

    public static Dictionary<string, ASPN.Net.SingleToken.ASPN> Create3StateASPNS(string distFile, string outputFile, string? ignoredSensor = null)
    {
        string[,] distTable = ASCIITable.ReadCsv(distFile, ',');
        string[,] outputTable = ASCIITable.ReadCsv(outputFile, ',');

        Dictionary<string, ASPN.Net.SingleToken.ASPN> models = [];

        for (int i = 1; i < distTable.GetLength(0); i++)
            if (!models.ContainsKey(distTable[i, 0]))
                models.Add(distTable[i, 0], Create3StateASPN(distTable[i, 0], distTable, outputTable, ignoredSensor));

        return models;
    }

    public static ASPN.Net.SingleToken.ASPN Create3StateASPN(string activity, string[,] distTable, string[,] outputTable, string? ingoredSensor = null)
    {
        ASPNCreator creator = new();
        PlaceId activityId = creator.AddPlace(activity); // make sure id 0 is activity
        PlaceId no_activity = creator.AddPlace("no activity"); // vanishing state
        for (int i = 1; i < distTable.GetLength(0); i++)
            if (distTable[i, 0] == activity)
            {
                PlaceId place = creator.AddPlace(distTable[i, 1]);

                TransitionId trans = creator.AddTransition(Create3StateTransition(distTable, i));
                creator.AddOutgoingEdge(place, trans);

                if (distTable[i, 0] == distTable[i, 1]) // activity base
                    creator.SetIncomingEdge(trans, no_activity);
                else
                {
                    creator.SetIncomingEdge(trans, activityId);
                    TransitionId imid = creator.AddTransition(new ImmediateTransition("to_" + distTable[i, 1], 1.0));
                    creator.SetIncomingEdge(imid, place);
                    creator.AddOutgoingEdge(no_activity, imid);
                }
            }
        for (int i = 1; i < outputTable.GetLength(0); i++)
            if (outputTable[i, 0] == activity)
                for (int j = 2; j < outputTable.GetLength(1); j++)
                    if (outputTable[0, j] != ingoredSensor && !string.IsNullOrWhiteSpace(outputTable[0, j]))
                    {
                        OutputSymbolId outId = creator.AddOutputSymbol(outputTable[0, j]);
                        PlaceId placeId = creator.AddPlace(outputTable[i, 1]);
                        creator.AddOutput(outId, placeId, double.Parse(outputTable[i, j], CultureInfo.InvariantCulture));
                    }
        return creator.Build();
    }

    private static Transition Create3StateTransition(string[,] distTable, int i)
    {
        const int minAgeIndex = 3;
        const int maxAgeIndex = 4;
        const int locIndex = 5;
        const int scaleIndex = 6;
        const int shapeIndex = 7;

        double loc = double.Parse(distTable[i, locIndex], CultureInfo.InvariantCulture);
        double minAge = double.Parse(distTable[i, minAgeIndex], CultureInfo.InvariantCulture);
        double maxAge = string.IsNullOrWhiteSpace(distTable[i, maxAgeIndex]) ? double.PositiveInfinity : double.Parse(distTable[i, maxAgeIndex], CultureInfo.InvariantCulture);
        double scale = string.IsNullOrWhiteSpace(distTable[i, scaleIndex]) ? double.PositiveInfinity : double.Parse(distTable[i, scaleIndex], CultureInfo.InvariantCulture);
        double shape = string.IsNullOrWhiteSpace(distTable[i, shapeIndex]) ? double.PositiveInfinity : double.Parse(distTable[i, shapeIndex], CultureInfo.InvariantCulture);

        return distTable[i, 2] switch
        {
            "expon" => new TimedTransitionMathNet<ShiftedDistribution<Exponential>>(distTable[i, 1], new ShiftedDistribution<Exponential>(new Exponential(1 / scale), loc, minAge, maxAge)),
            "triang" => new TimedTransitionMathNet<ShiftedDistribution<Triangular>>(distTable[i, 1], new ShiftedDistribution<Triangular>(new Triangular(loc, loc + scale, loc + (shape * scale)), 0, minAge, maxAge)),
            "uniform" => new TimedTransitionMathNet<ShiftedDistribution<ContinuousUniform>>(distTable[i, 1], new ShiftedDistribution<ContinuousUniform>(new ContinuousUniform(loc, loc + scale), 0, minAge, maxAge)),
            "weibull_min" => new TimedTransitionMathNet<ShiftedDistribution<Weibull>>(distTable[i, 1], new ShiftedDistribution<Weibull>(new Weibull(shape, scale), loc, minAge, maxAge)),
            "norm" => new TimedTransitionMathNet<ShiftedDistribution<Normal>>(distTable[i, 1], new ShiftedDistribution<Normal>(new Normal(loc, scale), 0, minAge, maxAge)),
            "t" => new TimedTransitionMathNet<ShiftedDistribution<StudentT>>(distTable[i, 1], new ShiftedDistribution<StudentT>(new StudentT(loc, scale, shape), 0, minAge, maxAge)),
            _ => throw new Exception("unknown dist"),
        };
    }

    public static ASPN.Net.SingleToken.ASPN CreateASPN(string emissionPath, string timedPath, string immediatePath, params string[] ignoredSensors)
    {
        string[,] emissionTable = ASCIITable.ReadCsv(emissionPath, ';');
        string[,] timedTable = ASCIITable.ReadCsv(timedPath, ';');
        string[,] immediateTable = ASCIITable.ReadCsv(immediatePath, ';');

        ASPNCreator creator = new();

        CreateEmissions(creator, emissionTable, CultureInfo.InvariantCulture, ignoredSensors);
        CreateImmediateTransitions(creator, immediateTable, CultureInfo.InvariantCulture);
        CreateTimedTransitions(creator, timedTable, CultureInfo.InvariantCulture);

        return creator.Build();
    }

    private static void CreateTimedTransitions(ASPNCreator creator, string[,] timedTable, CultureInfo culture)
    {
        Dictionary<(string from, string to), List<double>> map = [];
        for (int i = 1; i < timedTable.GetLength(0); i++)
        {
            string from = timedTable[i, 0];
            string to = timedTable[i, 1];
            double value = double.Parse(timedTable[i, 2], culture);
            List<double> values;
            if (!map.TryGetValue((from, to), out values!)) values = map[(from, to)] = [];
            values.Add(value);
        }

        foreach (KeyValuePair<(string from, string to), List<double>> kv in map)
        {
            string currentActivity = kv.Key.from;
            string nextActivity = kv.Key.to;
            List<double> values = kv.Value;

            string transName = currentActivity + " => " + nextActivity;
            TimedTransitionEmpirical trans = new(transName, values);
            TransitionId transId = creator.AddTransition(trans);
            PlaceId placeFrom = creator.AddPlace(currentActivity);
            PlaceId placeTo = creator.AddPlace(nextActivity);
            creator.AddOutgoingEdge(placeFrom, transId);
            creator.SetIncomingEdge(transId, placeTo);
        }
    }

    private static void CreateImmediateTransitions(ASPNCreator creator, string[,] immediateTable, CultureInfo culture)
    {
        for (int i = 1; i < immediateTable.GetLength(0); i++)
        {
            string id = immediateTable[i, 0] + " => " + immediateTable[i, 1];
            ImmediateTransition transition = new(id, double.Parse(immediateTable[i, 2], culture));
            TransitionId transId = creator.AddTransition(transition);
            PlaceId placeFrom = creator.AddPlace(immediateTable[i, 0]);
            PlaceId placeTo = creator.AddPlace(immediateTable[i, 1]);
            creator.AddOutgoingEdge(placeFrom, transId);
            creator.SetIncomingEdge(transId, placeTo);
        }
    }
    private static void CreateEmissions(ASPNCreator creator, string[,] emissionTable, CultureInfo info, params string[] ignoredSensors)
    {

        for (int i = 1; i < emissionTable.GetLength(0); i++)
        {
            PlaceId placeId = creator.AddPlace(emissionTable[i, 0]);
            // column 0 is the place, the sensors start at column 1 (M001)
            for (int j = 1; j < emissionTable.GetLength(1); j++)
                if (!string.IsNullOrWhiteSpace(emissionTable[0, j]) && !ignoredSensors.Contains(emissionTable[0, j]))
                {
                    OutputSymbolId outputId = creator.AddOutputSymbol(emissionTable[0, j]);
                    creator.AddOutput(outputId, placeId, double.Parse(emissionTable[i, j], info));
                }
        }
    }



    public static Trace ReadTrace(string traceFile) => ReadTrace(traceFile, TimeSpan.FromSeconds(1));
    public static Trace ReadTrace(string traceFile, params string[] ignoredSensors) => ReadTrace(traceFile, TimeSpan.FromSeconds(1), ignoredSensors);


    public static Trace ReadTrace(string traceFile, TimeSpan timeUnit, params string[] ignoredSensors)
    {
        Trace trace = [];
        using StreamReader sr = CreateStreamReader(traceFile);
        _ = sr.ReadLine(); // skip header line
        string? line;
        DateTime startTime = DateTime.MinValue;
        double maxTime = -1;
        while (!string.IsNullOrWhiteSpace(line = sr.ReadLine()))
        {
            string[] columns = line.Split(',');
            DateTime dateTime = DateTime.Parse(columns[0], CultureInfo.InvariantCulture);
            if (startTime == DateTime.MinValue)
                //startTime = new DateTime(dateTime.Year, dateTime.Month, dateTime.Day);
                startTime = dateTime;
            if (!ignoredSensors.Contains(columns[1]))
            {
                double time = (dateTime - startTime).TotalSeconds / timeUnit.TotalSeconds;
                while (trace.ContainsKey(time))
                    time += 0.001;
                trace.Add(time, new(new(new(columns[1])), SensorState.Trigger));
            }
            else
            {
                if (trace.Count == 0)
                    trace.Add(0, new(new(), SensorState.Off));
                maxTime = (dateTime - startTime).TotalSeconds / timeUnit.TotalSeconds;
            }
        }
        if (maxTime > 0)
            if (trace.Last().Key < maxTime)
                trace.Add(maxTime, new(new(), SensorState.Off));
        return trace;
    }

    private static StreamReader CreateStreamReader(string traceFile)
    {
        bool gz = traceFile.EndsWith(".gz", StringComparison.OrdinalIgnoreCase);
        Stream stream = new FileStream(traceFile, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (gz)
            stream = new GZipStream(stream, CompressionMode.Decompress, false);
        return new(stream, leaveOpen: false);
    }

    public static Path ReadPath(string traceFile) => ReadPath(traceFile, TimeSpan.FromSeconds(1));

    public static Path ReadPath(string traceFile, TimeSpan timeUnit)
    {
        Path path = [];
        using StreamReader sr = CreateStreamReader(traceFile);
        _ = sr.ReadLine(); // skip header line
        string? line;
        DateTime startTime = DateTime.MinValue;
        while (!string.IsNullOrWhiteSpace(line = sr.ReadLine()))
        {
            string[] columns = line.Split(',');
            DateTime dateTime = DateTime.Parse(columns[0], CultureInfo.InvariantCulture);
            if (startTime == DateTime.MinValue)
                //startTime = new DateTime(dateTime.Year, dateTime.Month, dateTime.Day);
                startTime = dateTime;
            path.Add((dateTime - startTime).TotalSeconds / timeUnit.TotalSeconds, (columns.Length <= 2 || string.IsNullOrWhiteSpace(columns[2])) ? new("(none)") : new(columns[2]));
        }

        path.Shrink();
        return path;
    }

    public static void WriteTrace(Stream file, Path path, Trace trace)
    {
        using StreamWriter sw = new(file);
        sw.WriteLine("timestamp,sensor,current_activity");
        DateTime start = DateTime.Now.Date;
        foreach (KeyValuePair<double, TraceData> kv in trace)
        {
            DateTime now = start.AddSeconds(kv.Key);
            OutputSymbol symbol = kv.Value.Symbol;
            Place state = path[kv.Key];
            sw.WriteLine(FormattableString.Invariant($"{now:yyyy-MM-dd HH:mm:ss.ffffff},{symbol.Symbol},{(state.Name.Contains("->") ? string.Empty : state.Name)}"));
        }
    }
}