
using System.Diagnostics;
using System.Reflection;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace CasasArubaParser;

class Program
{





    static int Main(string[] args)
    {
        if(args.Length < 1 || !File.Exists(args[0]))
        {
            Console.WriteLine("Usage: CasasArubaParser <path to casas aruba dataset>");
            return 1;
        }
        System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.InvariantCulture;
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        var delta = TimeSpan.FromMinutes(1);
        using System.IO.Compression.GZipStream gZip = new(File.OpenRead(args[0]), System.IO.Compression.CompressionMode.Decompress, false);

        Console.WriteLine("Parse data set");
        var data = CasasAruba.Parse(gZip);
        Console.WriteLine("Generate transion activities");
        var activities = data.GetActivities(2 * delta);
        data.Activities = activities;

        Console.WriteLine("Write emission probabilities");
        WriteSensorEmissionProbabilities(data, $"output_place_{(int)delta.TotalSeconds}s.csv", delta);

        Console.WriteLine("Write activity durations");
        WriteTimedTransitionData("timed.csv", activities, 1.0);

        Console.WriteLine("Write transition counts");
        WriteImmediateTransitionProbability("immediate.csv", activities);


        return 0;
    }


    private static void WriteImmediateTransitionProbability(string path, ActivityData[] activities)
    {
        using StreamWriter sw = new StreamWriter(path);
        Dictionary<(string activity, string nextActivity), int> transitionCount = new();

        for (int i = 0; i < activities.Length - 1; i++)
        {
            int count = transitionCount.GetValueOrDefault((activities[i].Activity, activities[i + 1].Activity));
            count++;
            transitionCount[(activities[i].Activity, activities[i + 1].Activity)] = count;
        }


        sw.WriteLine("Activity;Next Activity;Probability;Count");
        foreach (var group in transitionCount.GroupBy(kv => kv.Key.activity))
        {
            if (group.Count() <= 1) continue;
            int total = group.Sum(kv => kv.Value);
            foreach (var kv in group)
            {
                sw.WriteLine($"van_{kv.Key.activity};{kv.Key.nextActivity};{(double)kv.Value / total};{kv.Value}");
            }
        }
    }


    private static void WriteTimedTransitionData(string path, ActivityData[] activities, double div = 2)
    {
        using StreamWriter sw = new StreamWriter(path);
        sw.WriteLine("Current Activity;Next Activity;Time in s");

        Random random = new Random();

        var lookup = activities.SkipLast(1).Zip(activities.Skip(1))
            .Select(pair => (pair.First.Activity, pair.Second.Activity))
            .Distinct()
            .ToLookup(pair => pair.Item1, pair => pair.Item2);


        foreach (var activity in activities.GroupBy(a => a.Activity))
        {
            var arr = activity.ToList();
            int count = (int)Math.Max(arr.Count / div, 1);
            random.Shuffle(arr);

            for (int i = 0; i < count; i++)
                if (lookup[arr[i].Activity].Count() > 1)
                    sw.WriteLine($"{arr[i].Activity};van_{arr[i].Activity};{(arr[i].End - arr[i].Begin).TotalSeconds}");
                else sw.WriteLine($"{arr[i].Activity};{lookup[arr[i].Activity].First()};{(arr[i].End - arr[i].Begin).TotalSeconds}");
        }

        //for (int i = 0; i < activities.Length - 1; i++)
        //{
        //    sw.WriteLine($"{activities[i].Activity};van_{activities[i].Activity};{(activities[i].End - activities[i].Begin).TotalSeconds}");
        //}

        //var dir = Path.Combine(Path.GetDirectoryName(path)!, "transitions");
        //Directory.CreateDirectory(dir);
        //foreach(var activity in activities.GroupBy(acti => acti.Activity) )
        //{
        //    using StreamWriter sw2 = new(Path.Combine(dir, $"{activity.Key.Replace("->","to")}.csv"));
        //    foreach(var duration in activity)
        //    {
        //        sw2.WriteLine(duration.Duration.TotalSeconds);
        //    }
        //}
    }

    private static void WriteSensorEmissionProbabilities(CasasAruba data, string path, TimeSpan delta)
    {
        var probabilities = data.AnalyzeEmissionProbability(delta);

        using System.IO.StreamWriter sw = new StreamWriter(path);
        sw.Write("Activity");
        for (int i = 0; i < data.SensorCount; i++)
            sw.Write(";" + data.GetSensorName(i));
        sw.WriteLine();
        foreach (var probability in probabilities)
        {
            sw.Write(probability.Key);
            for (int i = 0; i < probability.Value.Length; i++)
                sw.Write(";" + ((double)probability.Value[i].ActiveCount) / (probability.Value[i].ActiveCount + probability.Value[i].InActiveCount));
            sw.WriteLine();
        }
    }
}


