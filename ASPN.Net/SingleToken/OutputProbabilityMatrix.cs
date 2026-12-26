namespace ASPN.Net.SingleToken;

public class OutputProbabilityMatrix
{
    private readonly double[,] matrix;

    public OutputProbabilityMatrix(int places, int transitions, int symbols)
    {
        matrix = new double[symbols, places + transitions];
        CountPlaces = places;
    }

    public double this[PlaceId place, OutputSymbolId symbol]
    {
        get => matrix[symbol.Id, place.Id];
        set => matrix[symbol.Id, place.Id] = value;
    }

    public double this[TransitionId transition, OutputSymbolId symbol]
    {
        get => matrix[symbol.Id, transition.Id + CountPlaces];
        set => matrix[symbol.Id, transition.Id + CountPlaces] = value;
    }

    public int CountPlaces { get; }
    public int CountTransitions => matrix.GetLength(1) - CountPlaces;
    public int CountSymbols => matrix.GetLength(0);


}
