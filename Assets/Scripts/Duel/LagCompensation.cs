using System.Collections.Generic;

// Historial de posiciones de un jugador, con el tiempo de red (PhotonNetwork.Time) en que se movio. //
// Lo usa SOLO el Master para "rebobinar": cuando llega un disparo, mira donde estaba el blanco //
// en el momento en que el tirador lo VIO en su pantalla, no donde esta ahora. //
//
//  Ejemplo con 150 ms de ping:
//   t = 10.00  B se esconde (manda el aviso)
//   t = 10.02  A todavia ve a B afuera (el aviso tarda en llegarle) y dispara
//   Sin rebobinar: el Master ve a B escondido -> "fallaste" aunque en la pantalla de A le pego.
//   Rebobinando ~ping/2: el Master mira t = 9.95 -> B estaba afuera -> cuenta el impacto.
//  El rebobinado esta limitado (DuelConfig.MaxRewind) para que alguien con muchisimo lag
//  no pueda pegarle a quien ya se cubrio hace rato.
public class LocationHistory
{
    public const int HiddenIndex = 5;

    private struct Sample
    {
        public double Time;
        public int Index;
    }

    private readonly List<Sample> _samples = new List<Sample>();
    private const int MaxSamples = 64;

    public int CurrentIndex => _samples.Count > 0 ? _samples[_samples.Count - 1].Index : 2;

    public void Reset(int startIndex, double time)
    {
        _samples.Clear();
        _samples.Add(new Sample { Time = time, Index = startIndex });
    }

    public void Record(int index, double time)
    {
        // Los mensajes pueden llegar desordenados: insertar en orden //
            int i = _samples.Count;
            while (i > 0 && _samples[i - 1].Time > time) i--;
            _samples.Insert(i, new Sample { Time = time, Index = index });
            if (_samples.Count > MaxSamples) _samples.RemoveAt(0);
    }

    // Posicion vigente en el instante "time" //
    public int IndexAt(double time)
    {
        if (_samples.Count == 0) return 2;
        int result = _samples[0].Index;
        for (int i = 0; i < _samples.Count; i++)
        {
            if (_samples[i].Time > time) break;
            result = _samples[i].Index;
        }
        return result;
    }

    // Estuvo expuesto (no escondido) en algun momento de la ventana [from, to]? //
    public bool WasExposedBetween(double from, double to)
    {
        if (IndexAt(from) != HiddenIndex) return true;
        for (int i = 0; i < _samples.Count; i++)
        {
            if (_samples[i].Time < from) continue;
            if (_samples[i].Time > to) break;
            if (_samples[i].Index != HiddenIndex) return true;
        }
        return false;
    }

    // La pantalla del rival es un espejo: mi posicion 0 (abajo izquierda) es su 4 (abajo derecha) //
    public static int Mirror(int index) => (index >= 0 && index <= 4) ? 4 - index : index;
}
