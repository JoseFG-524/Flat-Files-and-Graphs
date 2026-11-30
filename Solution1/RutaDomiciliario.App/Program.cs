using System.Globalization;
using RutaDomiciliario.Core;
//

static GrafoDirigido CargarMapa(string rutaArchivo)
{
    if (!File.Exists(rutaArchivo))
        throw new FileNotFoundException($"No se encontró el archivo de mapa '{rutaArchivo}'.", rutaArchivo);

    var grafo = new GrafoDirigido();
    int numLinea = 0;

    foreach (var lineaRaw in File.ReadLines(rutaArchivo))
    {
        numLinea++;
        var linea = lineaRaw.Trim();
        if (string.IsNullOrWhiteSpace(linea) || linea.StartsWith('#'))
            continue;

        var partes = linea.Split(',')
            .Select(p => p.Trim())
            .ToArray();

        if (partes.Length != 4 || partes.Any(string.IsNullOrWhiteSpace))
            throw new FormatException($"Línea {numLinea} inválida en '{rutaArchivo}': '{linea}'");

        string origen = partes[0];
        string destino = partes[1];

        if (!int.TryParse(partes[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int metros) || metros <= 0)
            throw new FormatException($"Línea {numLinea} en '{rutaArchivo}': distancia inválida '{partes[2]}'.");

        int sentido = partes[3].ToLowerInvariant() switch
        {
            "oneway" or "one-way" or "unidireccional" => 1,
            "twoway" or "two-way" or "bidireccional" => 2,
            _ => throw new FormatException($"Línea {numLinea} en '{rutaArchivo}': sentido inválido '{partes[3]}'.")
        };

        grafo.AgregarCalle(origen, destino, metros, sentido);
    }

    return grafo;
}

static List<TareaPaquete> CargarTareas(string rutaArchivo)
{
    if (!File.Exists(rutaArchivo))
        throw new FileNotFoundException($"No se encontró el archivo de tareas '{rutaArchivo}'.", rutaArchivo);

    var pickups = new Dictionary<string, (string Ubicacion, int Linea)>();
    var deliveries = new Dictionary<string, (string Ubicacion, int Linea)>();
    int numLinea = 0;

    foreach (var lineaRaw in File.ReadLines(rutaArchivo))
    {
        numLinea++;
        var linea = lineaRaw.Trim();
        if (string.IsNullOrWhiteSpace(linea) || linea.StartsWith('#'))
            continue;

        var partes = linea.Split(',')
            .Select(p => p.Trim())
            .ToArray();

        if (partes.Length != 3 || partes.Any(string.IsNullOrWhiteSpace))
            throw new FormatException($"Línea {numLinea} inválida en '{rutaArchivo}': '{linea}'");

        string ubicacion = partes[0];
        string accion = partes[1].ToLowerInvariant();
        string idPaquete = partes[2];

        if (!int.TryParse(idPaquete, NumberStyles.Integer, CultureInfo.InvariantCulture, out int numPaquete) || numPaquete <= 0)
            throw new FormatException($"Línea {numLinea} en '{rutaArchivo}': número de paquete inválido '{idPaquete}'.");

        if (accion == "pickup")
        {
            if (!pickups.TryAdd(idPaquete, (ubicacion, numLinea)))
                throw new FormatException($"Línea {numLinea} en '{rutaArchivo}': paquete {idPaquete} tiene más de una recogida (Pickup).");
        }
        else if (accion == "delivery")
        {
            if (!deliveries.TryAdd(idPaquete, (ubicacion, numLinea)))
                throw new FormatException($"Línea {numLinea} en '{rutaArchivo}': paquete {idPaquete} tiene más de una entrega (Delivery).");
        }
        else
        {
            throw new FormatException($"Línea {numLinea} en '{rutaArchivo}': acción inválida '{partes[1]}' (use Pickup o Delivery).");
        }
    }

    foreach (var kv in pickups)
    {
        if (!deliveries.ContainsKey(kv.Key))
            throw new FormatException($"Paquete {kv.Key} (línea {kv.Value.Linea}) no tiene entrega (Delivery).");
    }

    foreach (var kv in deliveries)
    {
        if (!pickups.ContainsKey(kv.Key))
            throw new FormatException($"Paquete {kv.Key} (línea {kv.Value.Linea}) no tiene recogida (Pickup).");
    }

    return pickups
        .OrderBy(k => int.Parse(k.Key, CultureInfo.InvariantCulture))
        .Select(k => new TareaPaquete(k.Key, k.Value.Ubicacion, deliveries[k.Key].Ubicacion))
        .ToList();
}

string rutaMapa;
string rutaTareas;
string nodoInicio;

if (args.Length >= 3)
{
    rutaMapa = args[0];
    rutaTareas = args[1];
    nodoInicio = args[2].Trim();
}
else
{
    Console.Write("Ruta del archivo de mapa (city.txt): ");
    rutaMapa = (Console.ReadLine() ?? string.Empty).Trim();

    Console.Write("Ruta del archivo de tareas (packages.txt): ");
    rutaTareas = (Console.ReadLine() ?? string.Empty).Trim();

    Console.Write("Posición inicial: ");
    nodoInicio = (Console.ReadLine() ?? string.Empty).Trim();
}

try
{
    var grafo = CargarMapa(rutaMapa);
    var tareas = CargarTareas(rutaTareas);
    var planificador = new PlanificadorDomiciliario(grafo);
    var resultado = planificador.CalcularRuta(nodoInicio, tareas);

    Console.WriteLine($"Posición inicial: {nodoInicio}");
    Console.WriteLine($"Paquetes: {tareas.Count}");
    Console.WriteLine();

    foreach (var p in resultado.Pasos)
    {
        Console.WriteLine(
            $"Paso {p.Paso,2} | Ubicación {p.Nodo,3} | +{p.MetrosTramoAnterior,5} m | " +
            $"Acumulado: {p.KilometrosAcumulados,6:F3} km | {p.Accion}"
        );
    }

    Console.WriteLine("------------------------------------------------------------");
    Console.WriteLine($"Distancia total recorrida: {resultado.TotalKilometros:F3} km ({resultado.TotalMetros} m)");
}
catch (Exception ex) when (ex is FormatException or FileNotFoundException or InvalidOperationException)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"Error: {ex.Message}");
    Console.ResetColor();
}