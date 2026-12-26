using System.Buffers;
using System.Numerics;

namespace ASPN.Net.SingleToken;
public class ProxelMethod<TProxel, TProbability> where TProbability : IFloatingPoint<TProbability> where TProxel : IProxel<TProxel, TProbability>
{
    private readonly ArrayPool<TProxel> arrayPool = ArrayPool<TProxel>.Create();
    public int MaxProxel { get; set; } = 100000;

    /// <summary>
    /// Mergefunction, do not forget to free the unused.
    /// </summary>
    public Func<TProxel, TProxel, TProxel> MergeFunction { get; set; } = MergeFunctions.SelectMostLikely;

    public static class MergeFunctions
    {
        public static TProxel SelectMostLikely(TProxel p1, TProxel p2)
        {
            if (p1.Probability < p2.Probability)
            {
                p1.Free();
                return p2;
            }
            else
            {
                p2.Free();
                return p1;
            }
        }

        public static TProxel SumProb(TProxel p1, TProxel p2)
        {
            p1.Probability += p2.Probability;
            p2.Free();
            return p1;
        }
    }
    //public Func<TProxel, TProxel,>
    public ProxelMethod(ASPN network) : this(network, new ProxelStateComparer<TProxel, TProbability>())
    {

    }

    public ProxelMethod(ASPN network, IEqualityComparer<TProxel>? comparer)
    {
        Network = network;
        Storage = new(comparer);
    }

    public ASPN Network { get; }

    public HashSet<TProxel> Storage { get; }

    public Queue<TProxel> ProxelQueue { get; } = new();

    public bool NextLevel(double stepsize, Dictionary<OutputSymbol, bool> sensorStatesPlaces, OutputSymbol? sensorTransition)
    {
        if (ProxelQueue.Count == 0)
            if (Storage.Count != 0)
            {
                FinishLevel();
                return NextLevel(stepsize, sensorStatesPlaces, sensorTransition);
            }
            else return false;

        while (ProxelQueue.Count != 0)
            Next(stepsize, sensorStatesPlaces, sensorTransition);
        FinishLevel();
        return true;
    }

    // Forward-Algorithmus
    private void Next(double stepsize, Dictionary<OutputSymbol, bool> sensorStates, OutputSymbol? sensorTransition)
    {
        TProxel[] children = arrayPool.Rent(Network.CountTransitions + 1);
        TProxel currentProxel = ProxelQueue.Dequeue();

        double sum = 1;
        // skip first symbol, (no symbol)
        for (int i = 1; i < Network.CountSymbols; i++)
        {
            OutputSymbolId symbolId = new(i);
            double p = Network[currentProxel.State.PlaceId, symbolId];
            sum *= sensorStates.TryGetValue(Network[symbolId], out bool active) && active ? p : 1 - p;
        }
        currentProxel.Probability *= TProbability.CreateTruncating(sum);
        if (currentProxel.Probability <= TProbability.CreateTruncating(0))
            return;// Skip if probability is 0
        int count = HandleTimedTransition(currentProxel, stepsize, sensorTransition, children);
        for (int i = 0; i < count; i++)
            Store(children[i]);
        arrayPool.Return(children);
    }

    private void Store(TProxel proxel)
    {
        if (!Storage.TryGetValue(proxel, out TProxel? stored))
            _ = Storage.Add(proxel);
        else
        {
            _ = Storage.Remove(stored);
            _ = Storage.Add(MergeFunction(proxel, stored));
        }
    }

    private int HandleTimedTransition(TProxel currentProxel, double stepsize, OutputSymbol? sensorTransition, TProxel[] children)
    {
        int count = 0;
        double sumFiring = 0;
        foreach (TimedTransition timedTransition in Network.GetOutgoingEdges(currentProxel.State.PlaceId))
        {
            double probFiring = timedTransition.FiringProbability(currentProxel.State.Tau, stepsize);
            double probSignal = Network[timedTransition, sensorTransition.GetValueOrDefault(ASPN.NO_SYMBOL)];
            sumFiring += probFiring;
            if (probSignal * probFiring > 0)  // skip if probability is 0;
            {
                PlaceId destState = Network.GetIncomingPlaceIds(timedTransition);
                children[count++] = currentProxel.CreateChild(stepsize, probSignal * probFiring, new ExtendedState(destState, 0));
                ApplyImmediateTransitions(ref children, ref count);
            }
        }
        if (sumFiring < 1)
        {
            double stayProb = 1 - sumFiring;
            sumFiring = 1;
            if (sensorTransition == null)
                children[count++] = currentProxel.CreateChild(stepsize, stayProb, new ExtendedState(currentProxel.State.PlaceId, currentProxel.State.Tau + stepsize));
        }
        if (sumFiring > 1)
        {
            TProbability div = TProbability.CreateSaturating(sumFiring);
            for (int i = 0; i < count; i++)
                children[count].Probability = children[count].Probability / div;
        }
        return count;
    }

    private void ApplyImmediateTransitions(ref TProxel[] children, ref int count)
    {
        IEnumerable<ImmediateTransition> trans = Network.GetOutgoingEdges(children[count - 1].State.PlaceId).OfType<ImmediateTransition>();
        double sum = trans.Sum(t => t.Probability);
        if (sum == 0) return;
        int currentIndex = count - 1;
        TProxel currentChild = children[currentIndex];
        foreach (ImmediateTransition transition in Network.GetOutgoingEdges(children[currentIndex].State.PlaceId).OfType<ImmediateTransition>())
        {
            if (currentIndex == children.Length)
            {
                TProxel[] newArray = arrayPool.Rent(currentIndex * 2);
                children.CopyTo(newArray, 0);
                arrayPool.Return(children);
                children = newArray;
            }
            PlaceId destPlace = Network.GetIncomingPlaceIds(transition);
            children[currentIndex++] = currentChild.CreateChild(transition.Probability / sum, new ExtendedState(destPlace, 0));
            ApplyImmediateTransitions(ref children, ref currentIndex);
        }
        if (currentIndex >= count)
            currentChild.Free();
        count = currentIndex;
    }

    private void FinishLevel()
    {
        TProxel[] array = arrayPool.Rent(Storage.Count);
        int length = Storage.Count;
        int idxUnretained = System.Math.Min(length, MaxProxel);
        Storage.CopyTo(array);
        Storage.Clear();

        Array.Sort(array, 0, length, Comparer<TProxel>.Create((p1, p2) => -p1.Probability.CompareTo(p2.Probability)));

        TProbability sum = array.Take(idxUnretained).Sum(p => p.Probability);
        _ = ProxelQueue.EnsureCapacity(idxUnretained);
        foreach (TProxel? prox in array.Take(idxUnretained))
        {
            prox.Probability /= sum;
            ProxelQueue.Enqueue(prox);
        }
        foreach (TProxel? prox in array.AsSpan(idxUnretained, length - idxUnretained))
            prox.Free();
        arrayPool.Return(array);
    }
}
