using System.Globalization;

namespace Backend;

/// <summary>Result of loading city.txt.</summary>
public record CityData(Graph<string> Graph, int Streets, int OneWayStreets);

/// <summary>Loads and validates the city map file.</summary>
public static class CityFile
{
    /// <summary>
    /// Reads one street per line (from,to,distance,direction). A TwoWay street adds two edges,
    /// a OneWay street adds one. Throws InvalidDataException with the line number on bad data.
    /// </summary>
    public static CityData Load(string path)
    {
        var graph = new Graph<string>(directed: true);
        var seenStreets = new HashSet<string>();
        int streets = 0, oneWay = 0, lineNumber = 0;

        foreach (string rawLine in File.ReadLines(path))
        {
            lineNumber++;
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            string[] fields = line.Split(',').Select(f => f.Trim()).ToArray();
            if (fields.Length != 4 || fields.Any(f => f.Length == 0))
                throw Error(path, lineNumber, "expected 4 fields: from,to,distance_in_meters,direction.");

            string from = fields[0], to = fields[1];
            if (!int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out int distance) || distance <= 0)
                throw Error(path, lineNumber, $"distance '{fields[2]}' is not a positive number.");

            bool isOneWay;
            if (fields[3].Equals("OneWay", StringComparison.OrdinalIgnoreCase)) isOneWay = true;
            else if (fields[3].Equals("TwoWay", StringComparison.OrdinalIgnoreCase)) isOneWay = false;
            else throw Error(path, lineNumber, $"direction '{fields[3]}' must be TwoWay or OneWay.");

            // A,B and B,A are the same street.
            string key = string.CompareOrdinal(from, to) <= 0 ? $"{from}|{to}" : $"{to}|{from}";
            if (!seenStreets.Add(key))
                throw Error(path, lineNumber, $"the street {from}-{to} appears more than once.");

            graph.AddEdge(from, to, distance);
            if (!isOneWay) graph.AddEdge(to, from, distance);
            else oneWay++;
            streets++;
        }

        return new CityData(graph, streets, oneWay);
    }

    private static InvalidDataException Error(string path, int line, string message) =>
        new($"{Path.GetFileName(path)}, line {line}: {message}");
}