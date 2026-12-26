using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace ASPN.Net.SingleToken;

public class ASPN
{
    public static readonly string NO_SYMBOL_STR = ASPNCreator.NO_SYMBOL_STR;
    public static readonly OutputSymbol NO_SYMBOL = ASPNCreator.NO_SYMBOL;

    private readonly Transition[] transitions;
    private readonly Place[] places;
    private readonly OutputSymbol[] outputs;
    private readonly OutputProbabilityMatrix outputProbabilityMatrix;
    private readonly Dictionary<string, PlaceId> placeMap = [];
    private readonly Dictionary<string, OutputSymbolId> outputMap = [];
    private readonly Dictionary<string, TransitionId> transitionMap = [];
    private readonly ILookup<PlaceId, TransitionId> OutgoingEdges;
    private readonly IReadOnlyDictionary<TransitionId, PlaceId> IncomingEdge;

    public ASPN(Transition[] transitions, Place[] places, OutputSymbol[] outputs, OutputProbabilityMatrix outputProbabilityMatrix, ILookup<PlaceId, TransitionId> outgoingEdges, IReadOnlyDictionary<TransitionId, PlaceId> incomingEdge)
    {
        this.transitions = transitions;
        this.places = places;
        this.outputs = outputs;
        this.outputProbabilityMatrix = outputProbabilityMatrix;
        OutgoingEdges = outgoingEdges;
        IncomingEdge = incomingEdge;

        for (int i = 0; i < places.Length; i++)
            placeMap.Add(places[i].Name, new(i));
        for (int i = 0; i < transitions.Length; i++)
            transitionMap.Add(transitions[i].Id, new(i));
        for (int i = 0; i < outputs.Length; i++)
            outputMap.Add(outputs[i].Symbol, new(i));

        Debug.Assert(outputProbabilityMatrix.CountPlaces == places.Length);
        Debug.Assert(outputProbabilityMatrix.CountSymbols == outputs.Length);
        Debug.Assert(outputProbabilityMatrix.CountTransitions == transitions.Length);
    }

    public Transition this[TransitionId index] => transitions[index.Id];
    public Place this[PlaceId index] => places[index.Id];
    public OutputSymbol this[OutputSymbolId index] => outputs[index.Id];

    public PlaceId GetPlaceId(string name)
    {
        return placeMap[name];
    }

    public Place GetPlace(string name)
    {
        return this[placeMap[name]];
    }

    public TransitionId GetTransitionId(string name)
    {
        return transitionMap[name];
    }

    public Transition GetTransition(string name)
    {
        return this[transitionMap[name]];
    }

    public OutputSymbolId GetSymbolId(string name)
    {
        return outputMap[name];
    }

    public OutputSymbol GetSymbol(string name)
    {
        return this[outputMap[name]];
    }

    public double this[PlaceId pId, OutputSymbolId oId] => outputProbabilityMatrix[pId, oId];
    public double this[TransitionId tId, OutputSymbolId oId] => outputProbabilityMatrix[tId, oId];
    public double this[Place place, OutputSymbol symbol] => outputProbabilityMatrix[GetPlaceId(place.Name), GetSymbolId(symbol.Symbol)];
    public double this[Transition transition, OutputSymbol symbol] => outputProbabilityMatrix[GetTransitionId(transition.Id), GetSymbolId(symbol.Symbol)];

    public IEnumerable<TransitionId> GetOutgoingEdgeIds(PlaceId placeId)
    {
        return OutgoingEdges[placeId];
    }

    public IEnumerable<TransitionId> GetOutgoingEdgeIds(Place place)
    {
        return OutgoingEdges[GetPlaceId(place.Name)];
    }

    public IEnumerable<Transition> GetOutgoingEdges(Place place)
    {
        return OutgoingEdges[GetPlaceId(place.Name)].Select(id => this[id]);
    }

    public IEnumerable<Transition> GetOutgoingEdges(PlaceId id)
    {
        return OutgoingEdges[id].Select(id => this[id]);
    }

    public int CountTransitions => transitions.Length;
    public int CountSymbols => outputs.Length;
    public int CountPlaces => places.Length;

    public PlaceId GetIncomingPlaceIds(TransitionId ids)
    {
        return IncomingEdge[ids];
    }

    public PlaceId GetIncomingPlaceIds(Transition transition)
    {
        return IncomingEdge[GetTransitionId(transition.Id)];
    }

    public (Path Path, Trace Trace) Simulate(PlaceId start, double maxTime, double delta)
    {
        double currentTime = 0;
        PlaceId current = start;
        Path p = new()
        {
            { currentTime, this[current] }
        };
        Trace t = [];
        current = HandleImmediateTransitions(current);
        while (currentTime < maxTime)
        {
            IEnumerable<Transition> activeTransitions = GetOutgoingEdges(current);
            double minTime = double.PositiveInfinity;
            TimedTransition min = null!;
            foreach (TimedTransition trans in activeTransitions)
            {
                double time = trans.Sample();
                if (time < minTime)
                {
                    minTime = time;
                    min = trans;
                }
            }
            HandlePlaceOutput(t, current, currentTime, System.Math.Min(currentTime + minTime, maxTime), delta);
            currentTime += minTime;
            if (currentTime >= maxTime)
                break;

            OutputSymbol symbol = SampleOutput(min);
            if (symbol != NO_SYMBOL)
                t.Add(currentTime, new(symbol, SensorState.Trigger));
            current = HandleImmediateTransitions(GetIncomingPlaceIds(min));
            p.Add(currentTime, this[current]);


        }
        return (p, t);
    }

    private void HandlePlaceOutput(Trace t, PlaceId start, double currentTime, double endTime, double delta)
    {
        while (currentTime < endTime)
        {
            foreach (OutputSymbol symbol in outputs)
                if (Random.Shared.NextDouble() < this[places[start.Id], symbol])
                {
                    // just trigger
                    double frameEnd = System.Math.Min(currentTime + delta, endTime);
                    double time = (Random.Shared.NextDouble() * (frameEnd - currentTime)) + currentTime;
                    t.Add(time, new(symbol, SensorState.Trigger));
                    /*
                    double frameEnd = System.Math.Min(currentTime + delta, endTime);
                    double begin = (currentTime * 0.9 + 0.1 * frameEnd)+ (Random.Shared.NextDouble()-0.5)*0.1*(frameEnd-currentTime);
                    double end = (currentTime * 0.1 + 0.9 * frameEnd) + (Random.Shared.NextDouble() - 0.5) * 0.1 * (frameEnd - currentTime);
                    t.Add(begin, new TraceData(symbol, SensorState.On));
                    t.Add(end, new TraceData(symbol, SensorState.Off));*/
                }
            currentTime += delta;
        }
    }

    private PlaceId HandleImmediateTransitions(PlaceId current)
    {
        while (GetOutgoingEdges(current).Any(t => t.Type == TransitionType.ImmediateTransition))
        {
            double d = GetOutgoingEdges(current).OfType<ImmediateTransition>().Sum(prob => prob.Probability);
            double random = Random.Shared.NextDouble() * d;
            foreach (ImmediateTransition trans in GetOutgoingEdges(current).OfType<ImmediateTransition>())
            {
                random -= trans.Probability;
                if (random < 0)
                {
                    current = GetIncomingPlaceIds(trans);
                    break;
                }
            }
        }
        return current;
    }

    private OutputSymbol SampleOutput(TimedTransition trans)
    {
        double rand = Random.Shared.NextDouble();
        OutputSymbol output = NO_SYMBOL;

        for (int i = 0; i < CountSymbols; i++)
        {
            rand -= this[trans, outputs[i]];
            if (rand <= 0)
            {
                output = outputs[i];
                break;
            }
        }
        return output;
    }

    public string ToGraphViz()
    {
        StringBuilder sb = new();
        _ = sb.AppendLine("digraph {");

        for (int i = 0; i < places.Length; i++)
            _ = sb.AppendLine($"\"place_{Escape(places[i].Name)}\" [label=\"{Escape(places[i].Name)}\"];");

        for (int i = 0; i < transitions.Length; i++)
        {
            string trans;
            if (transitions[i] is TimedTransition timed)
            {
                trans = $"ttransition_{Escape(timed.Id)}";
                _ = sb.AppendLine($"\"{trans}\" [label=\"\",width=0.1,height=0.5,fixedsize=shape,shape=box];");
            }
            else if (transitions[i] is ImmediateTransition immediate)
            {
                trans = $"itransition_{Escape(immediate.Id)}";
                _ = sb.AppendLine($"\"{trans}\" [label=\"\",width=0.02,height=0.5,fixedsize=shape,shape=box,style=filled, color=black,xlabel={immediate.Probability.ToString(CultureInfo.InvariantCulture)}];");
            }
            else throw new NotSupportedException();
            string place = this[GetIncomingPlaceIds(transitions[i])].Name;
            _ = sb.AppendLine($"\"{trans}\" -> \"place_{Escape(place)}\"");
        }

        for (int i = 0; i < places.Length; i++)
        {
            string place = $"place_{Escape(places[i].Name)}";
            foreach (TransitionId transition in GetOutgoingEdgeIds(places[i]))
            {
                string trans = this[transition] is TimedTransition timed
                    ? $"ttransition_{Escape(timed.Id)}"
                    : this[transition] is ImmediateTransition immediate
                    ? $"itransition_{Escape(immediate.Id)}"
                    : throw new NotImplementedException();
                _ = sb.AppendLine($"\"{place}\" -> \"{trans}\";");
            }
        }
        _ = sb.Append('}');
        return sb.ToString();
    }

    private string Escape(string name)
    {
        StringBuilder sb = new();
        for (int i = 0; i < name.Length; i++)
        {
            _ = name[i] == '"' ? sb.Append(@"\""") : sb.Append(name[i]);
        }
        return sb.ToString();
    }
}
