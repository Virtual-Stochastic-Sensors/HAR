namespace CasasArubaParser;

struct SensorCSVData : IEquatable<SensorCSVData>
{
    public DateTime Time;
    public string Sensor;
    public bool State;

    public override bool Equals(object? obj)
    {
        return obj is SensorCSVData data && Equals(data);
    }

    public bool Equals(SensorCSVData other)
    {
        return Time == other.Time &&
               Sensor == other.Sensor &&
               State == other.State;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Time, Sensor, State);
    }

    public static bool operator ==(SensorCSVData left, SensorCSVData right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(SensorCSVData left, SensorCSVData right)
    {
        return !(left == right);
    }

    public override string ToString() => $"{Time} {Sensor} {(State?"ON":"OFF")}";
}

struct SensorData : IEquatable<SensorData>
{
    public SensorData(DateTime begin, DateTime end, string sensor)
    {
        Begin = begin;
        End = end;
        Sensor = sensor;
    }

    public DateTime Begin { get; set; }
    public DateTime End { get; set; }
    public string Sensor { get; set; }

    public override bool Equals(object? obj)
    {
        return obj is SensorData data && Equals(data);
    }

    public bool Equals(SensorData other)
    {
        return Begin == other.Begin &&
               End == other.End &&
               Sensor == other.Sensor;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Begin, End, Sensor);
    }

    public static bool operator ==(SensorData left, SensorData right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(SensorData left, SensorData right)
    {
        return !(left == right);
    }

    public TimeSpan Duration => End - Begin;

    public override string ToString() => $"{Sensor} {Begin} -> {End}";
}

