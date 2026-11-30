namespace RutaDomiciliario.Core;

public sealed record Arista(string Destino, int Metros);

public sealed record TareaPaquete(string Id, string Recogida, string Entrega);

public sealed record PasoRuta(
    int Paso,
    string Nodo,
    string Accion,
    int MetrosTramoAnterior,
    double KilometrosAcumulados
);

public sealed record ResultadoRuta(
    List<PasoRuta> Pasos,
    int TotalMetros
)
{
    public double TotalKilometros => TotalMetros / 1000.0;
}

public sealed class GrafoDirigido
{
    private readonly Dictionary<string, List<Arista>> _adyacencia = new(StringComparer.Ordinal);

    public IEnumerable<string> Nodos => _adyacencia.Keys;

    public bool ContieneNodo(string nodo) =>
        !string.IsNullOrWhiteSpace(nodo) && _adyacencia.ContainsKey(nodo.Trim());

    public void AgregarCalle(string origen, string destino, int metros, int sentido)
    {
        if (string.IsNullOrWhiteSpace(origen) || string.IsNullOrWhiteSpace(destino))
            throw new ArgumentException("Origen y destino no pueden estar vacíos.");

        if (metros <= 0)
            throw new ArgumentOutOfRangeException(nameof(metros), "La distancia debe ser mayor que cero.");

        string o = origen.Trim();
        string d = destino.Trim();

        AgregarAristaUnidireccional(o, d, metros);

        if (sentido == 2)
        {
            AgregarAristaUnidireccional(d, o, metros);
        }
        else if (sentido != 1)
        {
            throw new ArgumentException($"Sentido inválido '{sentido}'. Use 1 (un sentido) o 2 (doble sentido).");
        }
    }

    private void AgregarAristaUnidireccional(string origen, string destino, int metros)
    {
        if (!_adyacencia.TryGetValue(origen, out var lista))
        {
            lista = new List<Arista>();
            _adyacencia[origen] = lista;
        }

        lista.Add(new Arista(destino, metros));
        _adyacencia.TryAdd(destino, new List<Arista>());
    }

    public (int Distancia, List<string> Camino) RutaMasCorta(string inicio, string fin)
    {
        string o = inicio.Trim();
        string d = fin.Trim();

        if (o == d)
            return (0, [o]);

        if (!_adyacencia.ContainsKey(o) || !_adyacencia.ContainsKey(d))
            throw new InvalidOperationException($"Nodo inexistente: {o} -> {d}");

        var distancias = new Dictionary<string, int>(StringComparer.Ordinal);
        var anterior = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var nodo in _adyacencia.Keys)
            distancias[nodo] = int.MaxValue;

        distancias[o] = 0;
        var cola = new PriorityQueue<string, int>();
        cola.Enqueue(o, 0);

        while (cola.TryDequeue(out var actual, out var distActual))
        {
            if (distActual > distancias[actual])
                continue;

            if (actual == d)
                break;

            foreach (var arista in _adyacencia[actual])
            {
                if (distancias[actual] == int.MaxValue) continue;
                int nuevaDist = distancias[actual] + arista.Metros;

                if (nuevaDist < distancias[arista.Destino])
                {
                    distancias[arista.Destino] = nuevaDist;
                    anterior[arista.Destino] = actual;
                    cola.Enqueue(arista.Destino, nuevaDist);
                }
            }
        }

        if (distancias[d] == int.MaxValue)
            throw new InvalidOperationException($"No existe ruta dirigida entre {o} y {d}.");

        var camino = new List<string>();
        for (string? curr = d; curr is not null; curr = anterior.TryGetValue(curr, out var prev) ? prev : null)
        {
            camino.Add(curr);
        }
        camino.Reverse();

        return (distancias[d], camino);
    }
}