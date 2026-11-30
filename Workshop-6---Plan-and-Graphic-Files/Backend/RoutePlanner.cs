namespace Backend;

/// <summary>
/// Plans a short pickup-and-delivery route: Dijkstra gives exact distances between the points
/// that matter, then cheapest insertion + package relocation + random restarts order the stops.
/// </summary>
public class RoutePlanner
{
    private const int Restarts = 200;
    private const int Seed = 42;

    private readonly Graph<string> _city;
    private readonly IReadOnlyList<Package> _packages;
    private readonly string _start;
    private readonly Dictionary<string, Dictionary<string, double>> _distance = new();
    private readonly Dictionary<string, Dictionary<string, string>> _previous = new();

    /// <summary>
    /// Runs Dijkstra from the start and from every pickup/delivery point.
    /// Throws InvalidDataException if some of those points cannot be reached.
    /// </summary>
    public RoutePlanner(Graph<string> city, IReadOnlyList<Package> packages, string start)
    {
        _city = city;
        _packages = packages;
        _start = start;

        if (!city.HasVertex(start))
            throw new InvalidDataException($"The start position '{start}' does not exist in the map.");

        var points = new HashSet<string> { start };
        foreach (Package p in packages)
        {
            points.Add(p.Pickup);
            points.Add(p.Delivery);
        }

        foreach (string point in points)
        {
            var (distance, previous) = ShortestPaths.Dijkstra(city, point);
            _distance[point] = distance;
            _previous[point] = previous;
        }

        foreach (string from in points)
            foreach (string to in points)
            {
                if (!_distance[from].ContainsKey(to))
                    throw new InvalidDataException($"Location {to} cannot be reached from {from} following the street directions.");
            }
    }

    /// <summary>Returns the best route found by the heuristic.</summary>
    public List<Stop> Plan()
    {
        int n = _packages.Count;
        // Stop ids: 0..n-1 are pickups of package index i, n..2n-1 are deliveries of package index i-n.
        string[] location = new string[2 * n];
        for (int i = 0; i < n; i++)
        {
            location[i] = _packages[i].Pickup;
            location[n + i] = _packages[i].Delivery;
        }

        var random = new Random(Seed);
        int[] order = Enumerable.Range(0, n).ToArray();
        List<int>? bestRoute = null;
        double bestCost = double.MaxValue;

        for (int restart = 0; restart < Restarts; restart++)
        {
            if (restart > 0) Shuffle(order, random);

            var route = new List<int>();
            foreach (int p in order) InsertBest(route, p, n, location);

            double current = Cost(route, location);
            bool improved = true;
            while (improved)
            {
                improved = false;
                foreach (int p in order)
                {
                    route.Remove(p);
                    route.Remove(p + n);
                    InsertBest(route, p, n, location);
                    double cost = Cost(route, location);
                    if (cost < current - 1e-9)
                    {
                        current = cost;
                        improved = true;
                    }
                }
            }

            if (current < bestCost)
            {
                bestCost = current;
                bestRoute = new List<int>(route);
            }
        }

        return bestRoute!.Select(id => id < n
                ? new Stop(location[id], StopKind.Pickup, _packages[id].Id)
                : new Stop(location[id], StopKind.Delivery, _packages[id - n].Id))
            .ToList();
    }

    /// <summary>Sums the shortest distance of every leg, starting from the start position.</summary>
    public double TotalDistance(List<Stop> route)
    {
        double total = 0;
        string current = _start;
        foreach (Stop stop in route)
        {
            total += _distance[current][stop.Location];
            current = stop.Location;
        }
        return total;
    }

    /// <summary>Checks that every package is picked up once and delivered once, after its pickup.</summary>
    public bool IsValid(List<Stop> route)
    {
        var pickedUp = new HashSet<int>();
        var delivered = new HashSet<int>();

        foreach (Stop stop in route)
        {
            Package? package = _packages.Cast<Package?>().FirstOrDefault(p => p!.Value.Id == stop.PackageId);
            if (package is null) return false;

            if (stop.Kind == StopKind.Pickup)
            {
                if (stop.Location != package.Value.Pickup || !pickedUp.Add(stop.PackageId)) return false;
            }
            else
            {
                if (stop.Location != package.Value.Delivery) return false;
                if (!pickedUp.Contains(stop.PackageId) || !delivered.Add(stop.PackageId)) return false;
            }
        }

        return pickedUp.Count == _packages.Count && delivered.Count == _packages.Count;
    }

    /// <summary>Returns the shortest distance in meters between two points of interest.</summary>
    public double Distance(string from, string to) => _distance[from][to];

    /// <summary>Returns the shortest path (all locations) between two points of interest.</summary>
    public List<string> PathBetween(string from, string to)
    {
        if (from == to) return new List<string> { from };
        return ShortestPaths.BuildPath(_previous[from], from, to);
    }

    /// <summary>Cost of a route made of stop ids, starting from the start position.</summary>
    private double Cost(List<int> route, string[] location)
    {
        double total = 0;
        string current = _start;
        foreach (int id in route)
        {
            total += _distance[current][location[id]];
            current = location[id];
        }
        return total;
    }

    /// <summary>Inserts the pickup and delivery of a package where the route grows the least.</summary>
    private void InsertBest(List<int> route, int packageIndex, int n, string[] location)
    {
        int pickup = packageIndex, delivery = packageIndex + n;
        double bestCost = double.MaxValue;
        int bestI = 0, bestJ = 1;

        for (int i = 0; i <= route.Count; i++)
        {
            route.Insert(i, pickup);
            for (int j = i + 1; j <= route.Count; j++)
            {
                route.Insert(j, delivery);
                double cost = Cost(route, location);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestI = i;
                    bestJ = j;
                }
                route.RemoveAt(j);
            }
            route.RemoveAt(i);
        }

        route.Insert(bestI, pickup);
        route.Insert(bestJ, delivery);
    }

    private static void Shuffle(int[] items, Random random)
    {
        for (int i = items.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}