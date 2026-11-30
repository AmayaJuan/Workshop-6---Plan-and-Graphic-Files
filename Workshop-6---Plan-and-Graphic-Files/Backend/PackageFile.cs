using System.Globalization;

namespace Backend;

/// <summary>Loads and validates packages.txt, grouping the tasks by package.</summary>
public static class PackageFile
{
    /// <summary>
    /// Reads one task per line (location,action,package) and returns one Package per id.
    /// Throws InvalidDataException with the line number on bad data.
    /// </summary>
    public static List<Package> Load(string path, Graph<string> city)
    {
        var pickups = new Dictionary<int, string>();
        var deliveries = new Dictionary<int, string>();
        int lineNumber = 0;

        foreach (string rawLine in File.ReadLines(path))
        {
            lineNumber++;
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            string[] fields = line.Split(',').Select(f => f.Trim()).ToArray();
            if (fields.Length != 3 || fields.Any(f => f.Length == 0))
                throw Error(path, lineNumber, "expected 3 fields: location,action,package.");

            string location = fields[0];
            if (!city.HasVertex(location))
                throw Error(path, lineNumber, $"location '{location}' does not exist in the map.");

            if (!int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out int id) || id <= 0)
                throw Error(path, lineNumber, $"package '{fields[2]}' is not an integer greater than 0.");

            Dictionary<int, string> target;
            string actionName;
            if (fields[1].Equals("Pickup", StringComparison.OrdinalIgnoreCase)) { target = pickups; actionName = "pickup"; }
            else if (fields[1].Equals("Delivery", StringComparison.OrdinalIgnoreCase)) { target = deliveries; actionName = "delivery"; }
            else throw Error(path, lineNumber, $"action '{fields[1]}' must be Pickup or Delivery.");

            if (!target.TryAdd(id, location))
                throw Error(path, lineNumber, $"package {id} has more than one {actionName}.");
        }

        foreach (int id in pickups.Keys.Except(deliveries.Keys))
            throw new InvalidDataException($"{Path.GetFileName(path)}: package {id} has no delivery.");
        foreach (int id in deliveries.Keys.Except(pickups.Keys))
            throw new InvalidDataException($"{Path.GetFileName(path)}: package {id} has no pickup.");

        return pickups.Keys.OrderBy(id => id)
            .Select(id => new Package(id, pickups[id], deliveries[id]))
            .ToList();
    }

    private static InvalidDataException Error(string path, int line, string message) =>
        new($"{Path.GetFileName(path)}, line {line}: {message}");
}