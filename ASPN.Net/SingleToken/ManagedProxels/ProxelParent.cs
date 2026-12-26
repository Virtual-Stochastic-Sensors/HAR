using System.Numerics;

namespace ASPN.Net.SingleToken.ManagedProxels;
public readonly struct ProxelParent<TProbability> : IProxel<ProxelParent<TProbability>, TProbability>, IEquatable<ProxelParent<TProbability>> where TProbability : IFloatingPoint<TProbability>
{
    public struct ProxelData : IEquatable<ProxelParent<TProbability>.ProxelData>
    {
        public int ChildrenCount;
        public int ParentId;
        public double Time;
        public TProbability Probabiliy;
        public ExtendedState State;

        public override bool Equals(object? obj) => obj is ProxelParent<TProbability>.ProxelData proxel && Equals(proxel);
        public bool Equals(ProxelParent<TProbability>.ProxelData other) => ChildrenCount == other.ChildrenCount && ParentId == other.ParentId && Time == other.Time && EqualityComparer<TProbability>.Default.Equals(Probabiliy, other.Probabiliy) && State.Equals(other.State);
        public override int GetHashCode() => HashCode.Combine(ChildrenCount, ParentId, Time, Probabiliy, State);

        public static bool operator ==(ProxelParent<TProbability>.ProxelData left, ProxelParent<TProbability>.ProxelData right) => left.Equals(right);
        public static bool operator !=(ProxelParent<TProbability>.ProxelData left, ProxelParent<TProbability>.ProxelData right) => !(left == right);
    }

    public ProxelManager<ProxelData> Manager { get; }

    public int Id { get; }
    public ref int ChildrenCount => ref Manager[Id].ChildrenCount;
    public double Time { get => Manager[Id].Time; set => Manager[Id].Time = value; }
    public TProbability Probability { get => Manager[Id].Probabiliy; set => Manager[Id].Probabiliy = value; }
    public ExtendedState State { get => Manager[Id].State; set => Manager[Id].State = value; }
    public PlaceId PlaceId { get => Manager[Id].State.PlaceId; set => Manager[Id].State.PlaceId = value; }
    public double Tau { get => Manager[Id].State.Tau; set => Manager[Id].State.Tau = value; }
    public int ParentId { get => Manager[Id].ParentId; set => Manager[Id].ParentId = value; }

    public ProxelParent(ProxelManager<ProxelData> manager, double time, TProbability probability, ExtendedState state) : this(manager, -1, time, probability, state) { }
    public ProxelParent(ProxelManager<ProxelData> manager, TProbability probability, ExtendedState state) : this(manager, -1, 0, probability, state) { }
    public ProxelParent(ProxelManager<ProxelData> manager, ExtendedState state) : this(manager, -1, 0, TProbability.One, state) { }
    public ProxelParent(ProxelManager<ProxelData> manager) : this(manager, -1, 0, TProbability.One, new()) { }

    public ProxelParent(ProxelManager<ProxelData> manager, int parentId, double time, TProbability probability, ExtendedState state)
    {
        Id = manager.Create(new ProxelData() { ChildrenCount = 0, State = state, Probabiliy = probability, Time = time, ParentId = parentId });
        Manager = manager;

    }

    /// <summary>
    /// You should not use this function.
    /// </summary>
    public ProxelParent() : this(new(), new())
    {

    }


    public ProxelParent<TProbability> CreateChild(double delta, double probMul, ExtendedState state)
    {
        ChildrenCount++;
        return new ProxelParent<TProbability>(Manager, Id, Time + delta, Probability * TProbability.CreateSaturating(probMul), state);
    }
    public ProxelParent<TProbability> CreateChild(double probMul, ExtendedState state)
    {
        Manager[ParentId].ChildrenCount++;
        return new ProxelParent<TProbability>(Manager, ParentId, Time, Probability * TProbability.CreateSaturating(probMul), state);
    }
    public void Free()
    {
        if (Manager == null)
        {
            return;
        }
        Manager.Free(Id);
        int parentId = ParentId;
        while (parentId >= 0)
        {
            if (Manager[parentId].ChildrenCount <= 1)
            {
                Manager[parentId].ChildrenCount = 0;
                int tmpParentId = Manager[parentId].ParentId;
                Manager.Free(parentId);
                parentId = tmpParentId;
            }
            else
            {
                Manager[parentId].ChildrenCount--;
                break;
            }
        }
    }

    public Path GetPath(ASPN network)
    {
        Dictionary<double, Place> path = [];
        int proxelId = Id;
        while (proxelId != -1)
        {
            path.Add(Manager[proxelId].Time, network[Manager[proxelId].State.PlaceId]);
            proxelId = Manager[proxelId].ParentId;
        }
        return new Path(path);
    }


    public override bool Equals(object? obj) => obj is ProxelParent<TProbability> parent && Equals(parent);
    public bool Equals(ProxelParent<TProbability> other) => Id == other.Id;
    public override int GetHashCode() => HashCode.Combine(Id);

    public static bool operator ==(ProxelParent<TProbability> left, ProxelParent<TProbability> right) => left.Equals(right);
    public static bool operator !=(ProxelParent<TProbability> left, ProxelParent<TProbability> right) => !(left == right);

    public override string ToString() => $"Proxel-ID: {Id}/ Id: {State.PlaceId.Id}/ Tau: {State.Tau}s ({Probability:P1})";

}

