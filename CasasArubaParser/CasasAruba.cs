using System;
using System.ComponentModel.Design;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Text.RegularExpressions;

namespace CasasArubaParser;

class CasasAruba
{
    SensorData[] sensorData;
    ActivityData[] activityData;
    string[] sensors;
    string[] activities;

    public int SensorCount => sensors.Length;
    public string GetSensorName(int sensorIndex) => sensors[sensorIndex];

    public static CasasAruba Parse(Stream stream)
    {
        using StreamReader sr = new (stream);
        List<SensorCSVData> sensorData = new();
        List<ActivityCSVData> activityData = new();
        while (!sr.EndOfStream)
        {
            string? line = sr.ReadLine();
            if (string.IsNullOrEmpty(line)) continue;
            (SensorCSVData? sensor, ActivityCSVData? activity) = ParseLine(line);
            if (sensor.HasValue) sensorData.Add(sensor.Value);
            if(activity.HasValue) activityData.Add(activity.Value);

        }

        return new CasasAruba(ToSensorData(sensorData), ToActivityData( activityData));
    }

    private static SensorData[] ToSensorData(IEnumerable<SensorCSVData> sensorData)
    {
        List<SensorData> ret = new List<SensorData>();
        foreach(var data in sensorData) 
        {
            if (data.State)
            {
                int index = ret.FindLastIndex((s) => s.Sensor == data.Sensor);
                if (index >= 0 && ret[index].End == DateTime.MinValue)
                {
                    if (ret[index].Begin + TimeSpan.FromSeconds(5) < data.Time)
                    {
                        ret[index] = new SensorData(ret[index].Begin, ret[index].Begin + TimeSpan.FromSeconds(5), ret[index].Sensor); // missing Off signal                
                        ret.Add(new SensorData(data.Time, DateTime.MinValue, data.Sensor));
                    }
                }
                else
                    ret.Add(new SensorData(data.Time, DateTime.MinValue, data.Sensor));

            }
            else
            {
                int index = ret.FindLastIndex((s) => s.Sensor == data.Sensor);

                Debug.Assert(index >= 0);
                if (ret[index].End != DateTime.MinValue)
                {
                    if (ret[index].End + TimeSpan.FromSeconds(5) < data.Time) // new one within timestamp to ignore?
                        ret.Add(new SensorData(data.Time - TimeSpan.FromSeconds(5), data.Time, data.Sensor)); // missing on signal
                    
                }
                else
                    ret[index] = new SensorData(ret[index].Begin, data.Time, ret[index].Sensor);
            }
        }

        ret.Sort((SensorData left, SensorData right) => left.Begin.CompareTo(right.Begin));

        return ret.ToArray();
    }

    public ActivityData[] Activities { get => activityData; set => activityData = value; }

    public ActivityData[] GetActivities(TimeSpan ignoreBetween)
    {
        List<ActivityData> ret = new(activityData.Length*2);

        ret.Add(activityData[0]);
        for(int i = 1; i < activityData.Length; i++) 
        {
            var last = ret.Last();
            var @new = activityData[i];
            if ((@new.Begin - last.End) >= ignoreBetween)
            {
                ret.Add(new ActivityData() { Activity = $"{last.Activity} -> {@new.Activity}", Begin=last.End, End = @new.Begin});
                ret.Add(@new);
            }
            else
            {
                last.End = new DateTime((last.End.Ticks + @new.Begin.Ticks)/2);
                if (last.Activity == @new.Activity)
                {
                    last.End = @new.End;
                    ret[ret.Count - 1] = last;
                }
                else
                {
                    ret[ret.Count - 1] = last;
                    @new.Begin = last.End;
                    ret.Add(@new);
                }
            }
        }
        return ret.ToArray();
    }



    private Dictionary<string, List<SensorData>> Split()
    {
        Dictionary<string, List<SensorData>> data = new Dictionary<string, List<SensorData>>();
        foreach (var sens in sensors) data.Add(sens, new List<SensorData>());
        foreach (var sens in sensorData)
        {
            data[sens.Sensor].Add(sens);
        }
        return data;        
    }

    private void AnalyzeTimeSlices(string activity,DateTime start,DateTime end,TimeSpan timeSlice,Dictionary<string,int> sensorIndices, Dictionary<string, List<SensorData>> seperatedSensorData, Dictionary<string, (int ActiveCount, int InActiveCount)[]> result)
    {
        DateTime current = start;
        long counter = 0;
        while (current < end)
        {
            current = start + counter++ * timeSlice;
            DateTime currentEnd = start + counter * timeSlice;
            currentEnd = currentEnd < end ? currentEnd : end;
            foreach (var sensor in sensors)
            {
                int index = seperatedSensorData[sensor].FindLowerBound(sd => sd.End >= current);

                var active = IsActive(seperatedSensorData[sensor], currentEnd, index);

                if (!result.ContainsKey(activity))
                    result.Add(activity, new (int, int)[sensors.Length]);
                if (active)
                    result[activity][sensorIndices[sensor]].ActiveCount++;
                else
                    result[activity][sensorIndices[sensor]].InActiveCount++;
            }
        }
    }


    public Dictionary<string, (int ActiveCount, int InActiveCount)[]> AnalyzeEmissionProbability(TimeSpan timeSlice)
    {
        Dictionary<string, (int ActiveCount, int InActiveCount)[]> dic = new();
        for (int i = 0; i < activities.Length; i++)
            dic.Add(activities[i],new (int, int)[sensors.Length]);
        Dictionary<string, int> sensorIndices = new();
        for (int i = 0; i < sensors.Length; ++i) sensorIndices.Add(sensors[i], i);

        var sensorData = Split();
       

        for (int i = 0; i < this.activityData.Length; i++)
        {

            AnalyzeTimeSlices(activityData[i].Activity, activityData[i].Begin, activityData[i].End, timeSlice, sensorIndices, sensorData, dic);
            
            if (i + 1 >= activityData.Length)
                break;
            if (activityData[i].End < activityData[i + 1].Begin)
                AnalyzeTimeSlices($"{activityData[i].Activity} -> {activityData[i + 1].Activity}"
                    , activityData[i].End, activityData[i + 1].Begin, timeSlice, sensorIndices, sensorData, dic);

            
        }

        return dic;
    }

    private bool IsActive(List<SensorData> sensorData, DateTime currentEnd, int index)
    {
        if(index == -1) return false;
        bool isActive = false;
        while (index < sensorData.Count && sensorData[index].Begin < currentEnd) 
        {
            isActive |= sensorData[index].End < currentEnd;
            index++;
        }
        return isActive;
    }

    private static ActivityData[] ToActivityData(IEnumerable<ActivityCSVData> sensorData)
    {
        List<ActivityData> ret = new ();
        foreach (var data in sensorData)
        {
            if (data.Begin)
                ret.Add(new ActivityData(data.Time, DateTime.MinValue, data.Activity));
            else
            {
                int index = ret.FindLastIndex((s) => s.Activity == data.Activity);

                Debug.Assert(index >= 0);
                Debug.Assert(ret[index].End == DateTime.MinValue);
                ret[index] = new ActivityData(ret[index].Begin, data.Time, ret[index].Activity);
            }
        }
        ret.Sort((left, right) => left.Begin.CompareTo(right.Begin));
        return ret.ToArray();
    }


    private static Regex LineRegex = new Regex(@"(?<Date>[\d\-]+ [\d:\.]+)\s+(?<sensor>[^\s]+)\s+(?<sensorState>[^\s]+)(\s+(?<activity>[^\s]+)\s+(?<begin>\w+))?", RegexOptions.Singleline | RegexOptions.CultureInvariant | RegexOptions.Compiled | RegexOptions.ExplicitCapture);

    public CasasAruba(SensorData[] sensorData, ActivityData[] activityData)
    {
        this.sensorData = sensorData ?? throw new ArgumentNullException(nameof(sensorData));
        this.activityData = activityData ?? throw new ArgumentNullException(nameof(activityData));

        HashSet<string> sensors = new HashSet<string>();
        foreach (var data in sensorData)
            sensors.Add(data.Sensor);
        this.sensors = sensors.ToArray();
        Array.Sort(this.sensors);

        HashSet<string> activities = new HashSet<string>();
        foreach (var data in activityData)
            activities.Add(data.Activity);
        this.activities = activities.ToArray();
        Array.Sort(this.activities);

    }

    private static (SensorCSVData? sensor, ActivityCSVData? activity) ParseLine(string line)
    {
        var match = LineRegex.Match(line);
        if (!match.Success) throw new ArgumentException();
        ActivityCSVData? activity = null;
        SensorCSVData? sensor = null;
        DateTime time = DateTime.Parse( match.Groups["Date"].Value);
        if(match.Groups["sensor"].Value.StartsWith("M"))
        {
            sensor = new SensorCSVData()
            {
                Time = time,
                Sensor = match.Groups["sensor"].Value,
                State = match.Groups["sensorState"].Value == "ON",
            };
            if (match.Groups["sensorState"].Value is not ("ON" or "OFF"))
                throw new ArgumentException();           
        }
        if (match.Groups["activity"].Success)
        {
            activity = new ActivityCSVData()
            {
                Time = time,
                Activity = match.Groups["activity"].Value,
                Begin = match.Groups["begin"].Value == "begin",
            };
            if (match.Groups["begin"].Value is not ("begin" or "end"))
                throw new ArgumentException();
        }

        return (sensor, activity);

    }


    
}


