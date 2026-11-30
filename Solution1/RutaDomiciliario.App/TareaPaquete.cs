internal class TareaPaquete
{
    public TareaPaquete(string id, string recogida, string entrega)
    {
        Id = id;
        Recogida = recogida;
        Entrega = entrega;
    }

    public string Id { get; }
    public string Recogida { get; }
    public string Entrega { get; }
}