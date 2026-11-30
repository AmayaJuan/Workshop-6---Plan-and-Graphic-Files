using Backend;

// Reads the arguments (or asks for them), runs the planner and prints the route.
string cityPath, packagesPath, start;
if(args.Length >= 3)
    (cityPath, packagesPath, start) = (args[0], args[1], args[2]);
else
{
    cityPath = Ask("Ruta del archivo del mapa (city.txt): ");
    packagesPath = Ask("Ruta del archivo de paquete (packages.txt): ");
    start = Ask("Posición inicial: ");
}
start = start.Trim();

try
{
    CityData city = CityFile.Load(cityPath);
    List<Package> packages = PackageFile.Load(packagesPath, city.Graph);
    var planner = new RoutePlanner(city.Graph, packages, start);

    List<Stop> route = planner.Plan();
    if(!planner.IsValid(route))
    {
        Console.Error.WriteLine("Error: the route found is not valid.");
        return 1;
    }

    Console.Write(RoutePrinter.Build(planner, route, start, city.Graph.VertexCount, city.Streets, city.OneWayStreets, packages.Count));
    return 0;
}
catch (Exception ex) when (ex is InvalidDataException or IOException)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}

// Prompts the user and returns the typed line.
static string Ask(string prompt)
{
    Console.Write(prompt);
    return Console.ReadLine() ?? string.Empty;
}