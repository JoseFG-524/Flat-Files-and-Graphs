namespace RutaDomiciliario.Core;

public sealed class PlanificadorDomiciliario
{
    private readonly GrafoDirigido _grafo;

    public PlanificadorDomiciliario(GrafoDirigido grafo)
    {
        _grafo = grafo ?? throw new ArgumentNullException(nameof(grafo));
    }

    public ResultadoRuta CalcularRuta(string nodoInicial, IReadOnlyList<TareaPaquete> tareas)
    {
        string inicio = nodoInicial.Trim();
        if (!_grafo.ContieneNodo(inicio))
            throw new InvalidOperationException($"La posición inicial '{inicio}' no existe en el mapa.");

        foreach (var tarea in tareas)
        {
            if (!_grafo.ContieneNodo(tarea.Recogida))
                throw new InvalidOperationException($"El punto de recogida '{tarea.Recogida}' del paquete {tarea.Id} no existe en el mapa.");

            if (!_grafo.ContieneNodo(tarea.Entrega))
                throw new InvalidOperationException($"El punto de entrega '{tarea.Entrega}' del paquete {tarea.Id} no existe en el mapa.");
        }

        if (tareas.Count == 0)
            return new ResultadoRuta([], 0);

        var cache = new Dictionary<(string, string), (int Dist, List<string> Camino)>();

        (int Dist, List<string> Camino) ObtenerCamino(string a, string b)
        {
            if (cache.TryGetValue((a, b), out var cached))
                return cached;

            var res = _grafo.RutaMasCorta(a, b);
            cache[(a, b)] = res;
            return res;
        }

        var porRecoger = new HashSet<int>();
        var cargados = new List<TareaPaquete>();
        for (int i = 0; i < tareas.Count; i++)
            porRecoger.Add(i);

        var pasos = new List<PasoRuta>();
        string nodoActual = inicio;
        int metrosAcumulados = 0;
        int numeroPaso = 1;

        pasos.Add(new PasoRuta(
            Paso: numeroPaso++,
            Nodo: nodoActual,
            Accion: "Inicio del domiciliario",
            MetrosTramoAnterior: 0,
            KilometrosAcumulados: 0.0
        ));

        while (porRecoger.Count > 0 || cargados.Count > 0)
        {
            string? mejorDestino = null;
            int mejorDistancia = int.MaxValue;
            string mejorAccion = string.Empty;
            int indiceRecogidaElegida = -1;
            int indiceEntregaElegida = -1;

            foreach (int idx in porRecoger)
            {
                string destino = tareas[idx].Recogida;
                int dist = ObtenerCamino(nodoActual, destino).Dist;
                if (dist < mejorDistancia)
                {
                    mejorDistancia = dist;
                    mejorDestino = destino;
                    mejorAccion = $"Recoger paquete {tareas[idx].Id}";
                    indiceRecogidaElegida = idx;
                    indiceEntregaElegida = -1;
                }
            }

            for (int i = 0; i < cargados.Count; i++)
            {
                string destino = cargados[i].Entrega;
                int dist = ObtenerCamino(nodoActual, destino).Dist;
                if (dist < mejorDistancia)
                {
                    mejorDistancia = dist;
                    mejorDestino = destino;
                    mejorAccion = $"Entregar paquete {cargados[i].Id}";
                    indiceEntregaElegida = i;
                    indiceRecogidaElegida = -1;
                }
            }

            if (mejorDestino is null || mejorDistancia == int.MaxValue)
                throw new InvalidOperationException("No es posible completar todas las tareas por calles desconectadas.");

            var tramo = ObtenerCamino(nodoActual, mejorDestino);
            metrosAcumulados += tramo.Dist;
            nodoActual = mejorDestino;

            if (indiceRecogidaElegida >= 0)
            {
                var tarea = tareas[indiceRecogidaElegida];
                porRecoger.Remove(indiceRecogidaElegida);
                cargados.Add(tarea);
            }
            else if (indiceEntregaElegida >= 0)
            {
                cargados.RemoveAt(indiceEntregaElegida);
            }

            string detalleTramo = tramo.Camino.Count > 1
                ? $" [{string.Join(" -> ", tramo.Camino)}]"
                : string.Empty;

            pasos.Add(new PasoRuta(
                Paso: numeroPaso++,
                Nodo: nodoActual,
                Accion: $"{mejorAccion}{detalleTramo}",
                MetrosTramoAnterior: tramo.Dist,
                KilometrosAcumulados: metrosAcumulados / 1000.0
            ));
        }

        return new ResultadoRuta(pasos, metrosAcumulados);
    }
}