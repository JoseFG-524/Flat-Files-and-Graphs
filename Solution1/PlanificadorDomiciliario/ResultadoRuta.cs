//using RutaDomiciliario.Core;

public class ResultadoRuta
{
    public ResultadoRuta(object value, int v)
    {
        Value = value;
        V = v;
    }

    public object Value { get; }
    public int V { get; }
}