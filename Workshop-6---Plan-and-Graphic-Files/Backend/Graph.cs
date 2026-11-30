namespace Backend;

/// <summary>Weighted graph stored as an adjacency list. </summary>
public class Graph <T> where T : notnull
{
    private readonly Dictionary<T, List<Edge<T>>> _adjecency = new();
    private readonly bool _diected;

    public Graph(bool directed)
    {
        _diected = directed;
    }

    public IEnumerable<T> Vertices => _adjecency.Keys;
    public int VertexCount => _adjecency.Count;

    public bool HasVertex(T vertex) => _adjecency.ContainsKey(vertex);

    public void AddVertex(T vertex)
    {
        if (!_adjecency.ContainsKey(vertex))
            _adjecency[vertex] = new List<Edge<T>>();
    }

    public void AddEdge(T from, T to, double weight)
    {
        AddVertex(from);
        AddVertex(to);
        _adjecency[from].Add(new Edge<T>(to, weight));
    }

    public IReadOnlyList<Edge<T>> Neighbors(T vertex) => _adjecency[vertex];
}
