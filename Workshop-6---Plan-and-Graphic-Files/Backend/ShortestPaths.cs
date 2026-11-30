namespace Backend;

/// <summary>Dijkstra's algorithm over a directed weighted graph.</summary>
public static class ShortestPaths
{
    /// <summary>Returns the minimum distance and the predecessor of every vertex reachable from source.</summary>
    public static (Dictionary<string, double> Distance, Dictionary<string, string> Previous) Dijkstra(
        Graph<string> graph, string source)
    {
        var distance = new Dictionary<string, double> { [source] = 0 };
        var previous = new Dictionary<string, string>();
        var queue = new PriorityQueue<string, double>();
        queue.Enqueue(source, 0);

        while (queue.TryDequeue(out string? current, out double currentDistance))
        {
            if (currentDistance > distance[current]) continue; // stale queue entry

            foreach (Edge<string> edge in graph.Neighbors(current))
            {
                double candidate = currentDistance + edge.Weight;
                if (!distance.TryGetValue(edge.To, out double known) || candidate < known)
                {
                    distance[edge.To] = candidate;
                    previous[edge.To] = current;
                    queue.Enqueue(edge.To, candidate);
                }
            }
        }

        return (distance, previous);
    }

    /// <summary>Rebuilds the path source -> target from a predecessor dictionary.</summary>
    public static List<string> BuildPath(Dictionary<string, string> previous, string source, string target)
    {
        var path = new List<string> { target };
        string current = target;
        while (current != source)
        {
            current = previous[current];
            path.Add(current);
        }
        path.Reverse();
        return path;
    }
}