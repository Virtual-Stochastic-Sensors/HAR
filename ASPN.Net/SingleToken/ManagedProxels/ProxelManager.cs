using ASPN.Net.Collections;

namespace ASPN.Net.SingleToken.ManagedProxels;
public class ProxelManager<TProxelData> where TProxelData : struct, IEquatable<TProxelData>
{
    private readonly Queue<int> unusedProxelIds = new();

    private readonly RefList<TProxelData> proxelArray = [];

    public ref TProxelData this[int id] => ref proxelArray[id];

    public void Clear()
    {
        unusedProxelIds.Clear();
        proxelArray.Clear();
    }

    public int Create()
    {
        if (unusedProxelIds.TryDequeue(out int id))
            return id;

        proxelArray.Add(new());
        return proxelArray.Count - 1;
    }

    public int Create(TProxelData proxelData)
    {
        if (unusedProxelIds.TryDequeue(out int id))
        {
            proxelArray[id] = proxelData;
            return id;
        }
        proxelArray.Add(proxelData);
        return proxelArray.Count - 1;

    }

    public void Free(int id)
    {
        unusedProxelIds.Enqueue(id);
    }
}
