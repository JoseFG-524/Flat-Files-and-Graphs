//using RutaDomiciliario.Core;

internal class PasoRuta
{
    private int paso;
    private string nodo;
    private string accion;
    private int metrosTramoAnterior;
    private double kilometrosAcumulados;

    public PasoRuta(int Paso, string Nodo, string Accion, int MetrosTramoAnterior, double KilometrosAcumulados)
    {
        paso = Paso;
        nodo = Nodo;
        accion = Accion;
        metrosTramoAnterior = MetrosTramoAnterior;
        kilometrosAcumulados = KilometrosAcumulados;
    }
}