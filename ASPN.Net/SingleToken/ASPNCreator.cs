namespace ASPN.Net.SingleToken;

public class ASPNCreator
{
    public ASPNCreator()
    {
        _ = AddOutputSymbol("");
    }
    public static readonly OutputSymbol NO_SYMBOL = new("");
    public static readonly string NO_SYMBOL_STR = "";

    private readonly List<Transition> transitions = [];
    private readonly List<Place> places = [];
    private readonly List<OutputSymbol> outputSymbols = [];
    private readonly Dictionary<string, PlaceId> placeMap = [];
    private readonly Dictionary<PlaceId, SortedSet<TransitionId>> OutgoingEdges = [];
    private readonly Dictionary<TransitionId, PlaceId> IncomingEdge = [];
    private readonly Dictionary<string, TransitionId> transitionMap = [];
    private readonly Dictionary<string, OutputSymbolId> outputSymbolMap = [];
    private readonly Dictionary<PlaceId, Dictionary<OutputSymbolId, double>> outputPlaceProbabiltyMap = [];
    private readonly Dictionary<TransitionId, Dictionary<OutputSymbolId, double>> outputTransitionProbabilityMap = [];

    public int CountPlaces => places.Count;
    public int CountSymbols => outputSymbols.Count;
    public int CountTransitions => transitions.Count;

    public Place this[PlaceId id] => places[id.Id];
    public PlaceId this[Place place] => placeMap[place.Name];
    public OutputSymbol this[OutputSymbolId id] => outputSymbols[id.Id];
    public OutputSymbolId this[OutputSymbol symbol] => outputSymbolMap[symbol.Symbol];
    public Transition this[TransitionId id] => transitions[id.Id];
    public TransitionId this[Transition transition] => transitionMap[transition.Id];

    public PlaceId AddPlace(string name)
    {
        Place place = new(name);
        if (placeMap.TryGetValue(place.Name, out PlaceId id))
            return id;

        id = new PlaceId(places.Count);
        places.Add(place);
        OutgoingEdges.Add(id, []);
        outputPlaceProbabiltyMap.Add(id, []);
        placeMap.Add(place.Name, new PlaceId(places.Count - 1));
        return id;
    }
    public PlaceId? GetPlaceByName(string name) => placeMap.TryGetValue(name, out PlaceId id) ? id : null;
    public TransitionId AddTransition(Transition transition)
    {
        if (transitionMap.TryGetValue(transition.Id, out TransitionId id))
            return transition == transitions[id.Id] ? id : throw new ArgumentException("The name was already register for another transition");

        id = new TransitionId(transitions.Count);
        transitions.Add(transition);
        transitionMap.Add(transition.Id, id);
        outputTransitionProbabilityMap.Add(id, []);
        return id;
    }
    public TransitionId? GetTransitionByName(string name) => transitionMap.TryGetValue(name, out TransitionId id) ? id : null;
    public OutputSymbolId AddOutputSymbol(string symbol)
    {
        OutputSymbol oSymbol = new(symbol);
        if (outputSymbolMap.TryGetValue(oSymbol.Symbol, out OutputSymbolId id))
            return id;

        id = new OutputSymbolId(outputSymbols.Count);
        outputSymbolMap.Add(oSymbol.Symbol, id);
        outputSymbols.Add(oSymbol);
        return id;
    }
    public OutputSymbolId? GetSymbolByName(string name) => outputSymbolMap.TryGetValue(name, out OutputSymbolId id) ? id : null;

    public void AddOutgoingEdge(PlaceId from, TransitionId transition)
    {
        _ = OutgoingEdges[from].Add(transition);
    }
    public void SetIncomingEdge(TransitionId transition, PlaceId to)
    {
        IncomingEdge[transition] = to;
    }

    public void AddOutput(OutputSymbolId symbol, PlaceId placeId, double probability)
    {
        outputPlaceProbabiltyMap[placeId][symbol] = probability;
    }

    public void AddOutput(OutputSymbolId symbol, TransitionId placeId, double probability)
    {
        outputTransitionProbabilityMap[placeId][symbol] = probability;
    }

    public ASPN Build()
    {
        OutputProbabilityMatrix symbolProbabilityMatrix = new(places.Count, transitions.Count, outputSymbols.Count);
        foreach (KeyValuePair<PlaceId, Dictionary<OutputSymbolId, double>> placeSymbols in outputPlaceProbabiltyMap)
        {
            foreach (KeyValuePair<OutputSymbolId, double> output in placeSymbols.Value)
            {
                symbolProbabilityMatrix[placeSymbols.Key, output.Key] = output.Value;
            }
        }

        foreach (KeyValuePair<TransitionId, Dictionary<OutputSymbolId, double>> traceSymbols in outputTransitionProbabilityMap)
        {
            double sum = 0;
            foreach (KeyValuePair<OutputSymbolId, double> output in traceSymbols.Value)
            {
                sum += symbolProbabilityMatrix[traceSymbols.Key, output.Key] = output.Value;
            }
            if (sum < 1)
                symbolProbabilityMatrix[traceSymbols.Key, new OutputSymbolId(0)] = 1 - sum;
        }

        return new ASPN([.. transitions], [.. places],
            [.. outputSymbols], symbolProbabilityMatrix,
            OutgoingEdges.SelectMany(kv => kv.Value.Select(Value => (kv.Key, Value)))
            // remove time transition links that are overruled by an immediate transtion
            .Where(kv => transitions[kv.Value.Id] is ImmediateTransition || !OutgoingEdges[kv.Key].Any(id => transitions[id.Id] is ImmediateTransition))
            .ToLookup(kv => kv.Key, kv => kv.Value),
            IncomingEdge.AsReadOnly());
    }
}
