namespace ASPN.Net.SingleToken;

public enum SensorState
{
    On,
    Off,
    Trigger,
    Unknown
}

public record TraceData(OutputSymbol Symbol, SensorState SensorState)
{
    public override string ToString()
    {
        return $"{Symbol.Symbol}({SensorState})";
    }
}
