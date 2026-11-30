using System.Globalization;
using System.Text;

namespace Backend;

/// <summary>Builds the step-by-step route text.</summary>
public static class RoutePrinter
{
    /// <summary>Groups consecutive stops at the same place and prints deliveries before pickups.</summary>
    public static string Build(RoutePlanner planner, List<Stop> route, string start, int locations, int streets, int oneWayStreets, int packageCount)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Posición inicial: {start}");
        sb.AppendLine($"Paquetes: {packageCount} Ubicaciones: {locations} Calles: {streets} ({oneWayStreets} de un solo sentido)");
        sb.AppendLine();

        string current = start;
        int step = 0;
        int index = 0;

        while (index < route.Count)
        {
            string place = route[index].Location;
            var group = new List<Stop>();
            while (index < route.Count && route[index].Location == place)
            {
                group.Add(route[index]);
                index++;
            }

            string actions = Describe(group);
            step++;
            if (place == current)
            {
                sb.AppendLine($"{step}. En {place}: {actions}.");
            }
            else
            {
                List<string> path = planner.PathBetween(current, place);
                double meters = planner.Distance(current, place);
                sb.AppendLine($"{step}. Ir de {current} a {place} ({meters:0} m): {actions}.");
                sb.AppendLine($"   Camino: {string.Join(" -> ", path)}");
                current = place;
            }
        }

        sb.AppendLine();
        sb.AppendLine("Todos los paquetes fueron recogidos y entregados.");
        sb.AppendLine($"Recorrido total: {(planner.TotalDistance(route) / 1000.0).ToString("F2", CultureInfo.InvariantCulture)} km");
        return sb.ToString();
    }

    private static string Describe(List<Stop> group)
    {
        var parts = new List<string>();
        var deliveries = group.Where(s => s.Kind == StopKind.Delivery).Select(s => s.PackageId).ToList();
        var pickups = group.Where(s => s.Kind == StopKind.Pickup).Select(s => s.PackageId).ToList();
        if (deliveries.Count > 0) parts.Add($"entregar {Packages(deliveries)}");
        if (pickups.Count > 0) parts.Add($"recoger {Packages(pickups)}");
        return string.Join(" y ", parts);
    }

    private static string Packages(List<int> ids)
    {
        if (ids.Count == 1) return $"paquete {ids[0]}";
        string head = string.Join(", ", ids.Take(ids.Count - 1));
        return $"paquetes {head} y {ids[^1]}";
    }
}